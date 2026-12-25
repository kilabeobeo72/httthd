using System.Net;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;
using static HTTTHD.Tests.Customers.ContractLifecyclePostgresTests;

namespace HTTTHD.Tests.Customers;

public sealed class ContractAddendumPostgresTests
{
    [PostgresFact]
    public Task Scheduled_processing_observes_shortened_term_and_preserves_original_payment_terms()
    {
        var clock = new ContractTestClock();
        return ApiHarness.WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var admin = await api.LoginAsync("admin");
            var reviewer = await AddRole(api, "sales2", "LEGAL");
            await Publish(api, admin, ContractChange.Addendum, ("LEGAL", reviewer));
            var legal = await api.LoginAsync("sales2");
            var id = await CreateContract(api, owner, new(2026, 12, 1), new(2027, 1, 31));
            var contractId = Guid.Parse(id);
            await api.Db.Contracts.Where(row => row.Id == contractId)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, ContractStatus.Active));
            var route = $"/api/contracts/{id}";
            var change = await api.CallAsync(HttpMethod.Post, $"{route}/addenda", owner,
                new { requestedDate = "2026-12-26", endDate = "2026-12-28", paymentTerms = "45 ngày" },
                idempotencyKey: Key());
            var round = await Submit(api, $"/api/contract-addenda/{change.Str("id")}", owner, 1);
            Assert.Equal("Approved", (await Decide(api, round, legal, "Approve")).Str("status"));
            var before = await api.CallAsync(HttpMethod.Get, route, owner);
            Assert.Equal("30 ngày", before.Str("effectivePaymentTerms"));
            clock.Now = clock.Now.AddMinutes(1);
            var applied = await api.CallAsync(HttpMethod.Get, route, owner);
            Assert.Equal("45 ngày", applied.Str("effectivePaymentTerms"));
            Assert.Equal("30 ngày", applied.Str("paymentTerms"));
            Assert.Equal("2026-12-28", applied.Str("effectiveTo"));

            var lifecycle = new ContractLifecycleService(api.Db, new(api.Db), new AuditWriter(api.Db, clock), clock);
            clock.Now = new DateTimeOffset(2026, 12, 28, 23, 59, 0, TimeSpan.FromHours(7));
            await lifecycle.AdvanceDueAsync(default);
            Assert.Equal(ContractStatus.Active, await api.Db.Contracts.AsNoTracking()
                .Where(row => row.Id == contractId).Select(row => row.Status).SingleAsync());
            clock.Now = clock.Now.AddMinutes(1);
            await lifecycle.AdvanceDueAsync(default);
            await lifecycle.AdvanceDueAsync(default);
            Assert.Equal(ContractStatus.Expired, await api.Db.Contracts.AsNoTracking()
                .Where(row => row.Id == contractId).Select(row => row.Status).SingleAsync());
            Assert.Equal(1, await api.Db.AuditRecords.CountAsync(row =>
                row.TargetId == contractId && row.Action == "CONTRACT_EXPIRED"));
            Assert.Equal(1, await api.Db.OutboxMessages.CountAsync(row =>
                row.DocumentId == contractId && row.EventType == "ContractExpired"));
        }, testClock: clock);
    }

    [PostgresFact]
    public Task Configured_review_preserves_history_and_applies_contiguous_renewal_and_services()
    {
        var clock = new ContractTestClock();
        return ApiHarness.WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var admin = await api.LoginAsync("admin");
            var sales = await api.Db.UserAccounts.Where(row => row.UserName == "sales1").Select(row => row.Id).SingleAsync();
            var reviewer = await AddRole(api, "sales2", "LEGAL");
            await AddRole(api, "sales2", "BOD");
            await Publish(api, admin, ContractChange.Addendum, ("SALES", sales), ("LEGAL", reviewer), ("BOD", reviewer));
            var legal = await api.LoginAsync("sales2");
            var id = await CreateContract(api, owner, new(2026, 12, 1), new(2026, 12, 25));
            await api.Db.Contracts.Where(row => row.Id == Guid.Parse(id))
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, ContractStatus.Active));

            var addendum = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/addenda", owner, new
            {
                requestedDate = "2026-12-25", endDate = "2027-03-31", paymentTerms = "45 ngày",
                services = new[] { new { serviceCode = "KHO", serviceName = "Kho bãi", unit = "ngày", unitPrice = 12.5m, addsService = true } }
            }, idempotencyKey: Key());
            Assert.Equal(HttpStatusCode.OK, addendum.Status);
            var route = $"/api/contract-addenda/{addendum.Str("id")}";
            Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Get, route, legal)).Status);
            var submitted = await Submit(api, route, owner, 1);
            Assert.Equal(HttpStatusCode.OK, (await api.CallAsync(HttpMethod.Get, route, legal)).Status);
            var commercial = await Decide(api, submitted, owner, "Approve");
            var reviewed = await Decide(api, commercial.Body, legal, "Approve", "Điều khoản đã được rà soát");
            var final = await Decide(api, reviewed.Body, legal, "Approve");
            Assert.Equal("Approved", final.Str("status"));
            var pending = await api.CallAsync(HttpMethod.Get, route, owner);
            Assert.Equal("2026-12-26", pending.Str("effectiveDate"));
            var history = await api.CallAsync(HttpMethod.Get, $"{route}/approval-history", legal);
            Assert.Equal("Điều khoản đã được rà soát", history.Body[0].GetProperty("steps")[1]
                .GetProperty("decision").GetProperty("reason").GetString());
            Assert.Equal("45 ngày", history.Body[0].GetProperty("documentSnapshot").GetProperty("paymentTerms").GetString());

            var terms = new EffectiveContractTermsService(api.Db);
            var contractId = Guid.Parse(id);
            var before = await terms.ReadAsync(contractId, new(2026, 12, 25), default);
            Assert.Equal("30 ngày", before.PaymentTerms);
            Assert.Empty(before.Services);
            clock.Now = clock.Now.AddMinutes(1);
            await new ContractLifecycleService(api.Db, terms, new AuditWriter(api.Db, clock), clock).AdvanceAsync(contractId, default);
            var on = await terms.ReadAsync(contractId, new(2026, 12, 26), default);
            Assert.True(on.IsEffective);
            Assert.Equal("45 ngày", on.PaymentTerms);
            Assert.Equal(new DateOnly(2027, 3, 31), on.EffectiveTo);
            var service = Assert.Single(on.Services);
            Assert.Equal(12.5m, service.UnitPrice);
            Assert.Equal(Guid.Parse(addendum.Str("id")!), service.PriceSourceId);
            Assert.Equal([new DateOnly(2026, 12, 26)],
                await terms.ChangeDatesAsync(contractId, new(2026, 12, 25), new(2026, 12, 28), default));
            Assert.Equal(ContractStatus.Active, await api.Db.Contracts.Where(row => row.Id == contractId).Select(row => row.Status).SingleAsync());
            clock.Now = new DateTimeOffset(2027, 4, 1, 0, 0, 0, TimeSpan.FromHours(7));
            api.Db.ChangeTracker.Clear();
            await new ContractLifecycleService(api.Db, terms, new AuditWriter(api.Db, clock), clock).AdvanceDueAsync(default);
            Assert.Equal(ContractStatus.Expired, await api.Db.Contracts.Where(row => row.Id == contractId).Select(row => row.Status).SingleAsync());
        }, testClock: clock);
    }

    [PostgresFact]
    public Task Competing_addenda_cannot_approve_same_field_on_same_day()
    {
        var clock = new ContractTestClock();
        return ApiHarness.WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var admin = await api.LoginAsync("admin");
            var reviewer = await AddRole(api, "sales2", "LEGAL");
            await Publish(api, admin, ContractChange.Addendum, ("LEGAL", reviewer));
            var legal = await api.LoginAsync("sales2");
            var id = await CreateContract(api, owner, new(2026, 12, 1), new(2027, 1, 31));
            await api.Db.Contracts.Where(row => row.Id == Guid.Parse(id))
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, ContractStatus.Active));
            var first = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/addenda", owner,
                new { requestedDate = "2026-12-30", paymentTerms = "45 ngày" }, idempotencyKey: Key());
            var second = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/addenda", owner,
                new { requestedDate = "2026-12-30", paymentTerms = "60 ngày" }, idempotencyKey: Key());
            var firstRound = await Submit(api, $"/api/contract-addenda/{first.Str("id")}", owner, 1);
            var secondRound = await Submit(api, $"/api/contract-addenda/{second.Str("id")}", owner, 1);
            Assert.Equal("Approved", (await Decide(api, firstRound, legal, "Approve")).Str("status"));
            var conflict = await Decide(api, secondRound, legal, "Approve");
            Assert.Equal(HttpStatusCode.Conflict, conflict.Status);
            Assert.Equal("CONTRACT_ADDENDUM_CONFLICT", conflict.Str("code"));
            Assert.Equal("Submitted", (await api.CallAsync(HttpMethod.Get, $"/api/contract-addenda/{second.Str("id")}", legal)).Str("status"));
            Assert.Equal("45 ngày", (await new EffectiveContractTermsService(api.Db)
                .ReadAsync(Guid.Parse(id), new(2026, 12, 30), default)).PaymentTerms);
        }, testClock: clock);
    }

    [Fact]
    public void Historical_terms_apply_latest_service_price_and_skip_changes_on_cancellation_day()
    {
        var contract = new Contract
        {
            StartDate = new(2026, 12, 1), EndDate = new(2026, 12, 31), Status = ContractStatus.Cancelled,
            EffectiveStartDate = new(2026, 12, 2), PaymentTerms = "30 ngày", CurrencyCode = "VND", Version = 7
        };
        var first = new ContractChange
        {
            Id = Guid.NewGuid(), EffectiveDate = new(2026, 12, 6),
            ServicesJson = WorkflowJson.Serialize(new[] { new ContractServiceChange("KHO", "Kho", "ngày", 2, true) })
        };
        var second = new ContractChange
        {
            Id = Guid.NewGuid(), EffectiveDate = new(2026, 12, 10),
            ServicesJson = WorkflowJson.Serialize(new[] { new ContractServiceChange("KHO", null, "ngày", 3, false) })
        };
        var cancellation = new ContractChange { DocumentType = ContractChange.Cancellation, EffectiveDate = new(2026, 12, 20) };
        var future = new ContractChange { Id = Guid.NewGuid(), EffectiveDate = new(2026, 12, 20), PaymentTerms = "60 ngày" };
        ContractChange[] changes = [first, second, cancellation, future];
        var beforeActivation = EffectiveContractTermsService.Resolve(contract, changes, new(2026, 12, 1));
        Assert.False(beforeActivation.IsEffective);
        var nine = EffectiveContractTermsService.Resolve(contract, changes, new(2026, 12, 9));
        Assert.True(nine.IsEffective);
        Assert.Equal(2, Assert.Single(nine.Services).UnitPrice);
        var nineteen = EffectiveContractTermsService.Resolve(contract, changes, new(2026, 12, 19));
        var service = Assert.Single(nineteen.Services);
        Assert.Equal(3, service.UnitPrice);
        Assert.Equal(first.Id, service.ServiceSourceId);
        Assert.Equal(second.Id, service.PriceSourceId);
        var cancelled = EffectiveContractTermsService.Resolve(contract, changes, new(2026, 12, 20));
        Assert.False(cancelled.IsEffective);
        Assert.Equal("30 ngày", cancelled.PaymentTerms);
        Assert.DoesNotContain(future.Id, cancelled.AppliedAddenda);
    }
}
