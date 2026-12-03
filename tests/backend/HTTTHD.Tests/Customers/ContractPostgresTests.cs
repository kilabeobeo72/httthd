using System.Text.Json;
using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Customers;

// US-03 draft contracts and the customer-suspension rules against PostgreSQL.
// Set HTTTHD_TEST_POSTGRES to run (CI sets it). Acceptance IDs: docs/requirements/us03/rules-acceptance.md.
public sealed class ContractPostgresTests
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static ContractInput Input(Guid customerId, decimal value = 1_000_000m, string currency = "VND",
        DateOnly? end = null) =>
        new(customerId, Today, end ?? Today.AddYears(1), value, currency, "Thanh toán 30 ngày", "Bảo trì 12 tháng", 4m);

    [PostgresFact]
    public async Task OwnerCreatesDraftForActiveCustomerWithCodeAndAudit() // CTR-AC-01
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var customer = await env.NewCustomerAsync(env.Owner1);

            var created = await env.Contracts().CreateAsync(env.Owner1, Input(customer, currency: "usd"));

            Assert.Equal(ContractOutcome.Success, created.Outcome);
            var item = created.Value!;
            Assert.Matches($@"^HD-{DateTime.UtcNow.Year}-000001$", item.Code);
            Assert.Equal("Draft", item.Status);
            Assert.False(item.OnHold);
            Assert.Equal(customer, item.CustomerId);
            Assert.Equal("USD", item.CurrencyCode);
            Assert.Equal(1_000_000, item.Value);
            Assert.Equal(4, item.PaymentPeriods);
            Assert.Equal(env.Owner1, item.OwnerAccountId);
            Assert.Equal(1, item.Version);

            await using var db = env.NewContext();
            var audit = await db.AuditRecords.AsNoTracking().SingleAsync(a => a.TargetId == item.Id);
            Assert.Equal("CONTRACT_CREATE", audit.Action);
            Assert.Equal("Contract", audit.TargetType);
            Assert.Null(audit.BeforeJson);
            Assert.Contains("Thanh toán 30 ngày", audit.AfterJson);
            var codes = (await env.Contracts().ListCurrenciesAsync()).Select(c => c.Code).ToArray();
            Assert.Equal(new[] { "EUR", "USD", "VND" }, codes);
        });
    }

    [PostgresFact]
    public async Task InvalidCreationsAreRejectedWithFieldErrorsAndLeaveNothingBehind() // CTR-AC-02
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var mine = await env.NewCustomerAsync(env.Owner1);
            var others = await env.NewCustomerAsync(env.Owner2, "999");
            var suspended = await env.NewCustomerAsync(env.Owner1, "888");
            await env.Customers().SuspendAsync(env.Owner1, suspended, null);

            async Task<ContractResult> Create(ContractInput input) => await env.Contracts().CreateAsync(env.Owner1, input);
            Assert.Equal("CUSTOMER_SUSPENDED", (await Create(Input(suspended))).Fields!["customerId"]);
            Assert.Equal("NOT_FOUND", (await Create(Input(others))).Fields!["customerId"]);
            Assert.Equal("NOT_FOUND", (await Create(Input(Guid.NewGuid()))).Fields!["customerId"]);
            Assert.Equal("UNSUPPORTED", (await Create(Input(mine, currency: "JPY"))).Fields!["currencyCode"]);
            Assert.Equal("NOT_INTEGER", (await Create(Input(mine, value: 10.5m))).Fields!["value"]);
            Assert.Equal("MUST_BE_POSITIVE", (await Create(Input(mine, value: 0))).Fields!["value"]);
            Assert.Equal("BEFORE_START", (await Create(Input(mine, end: Today.AddDays(-1)))).Fields!["endDate"]);
            Assert.Equal("REQUIRED",
                (await Create(new ContractInput(null, null, null, null, null, null, null, null))).Fields!["customerId"]);

            await using var db = env.NewContext();
            Assert.Equal(0, await db.Contracts.CountAsync());
            Assert.Equal(0, await db.AuditRecords.CountAsync(a => a.Action == "CONTRACT_CREATE"));
            // The rejected attempts must not have burned a business code.
            var first = await Create(Input(mine));
            Assert.EndsWith("-000001", first.Value!.Code);
        });
    }

    [PostgresFact]
    public async Task OwnerUpdatesDraftButCannotChangeCustomerAndOthersCannotTouchIt() // CTR-AC-03, CTR-AC-04
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var customer = await env.NewCustomerAsync(env.Owner1);
            var other = await env.NewCustomerAsync(env.Owner1, "222");
            var contract = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;

            var updated = await env.Contracts().UpdateAsync(env.Owner1, contract.Id, 1,
                Input(customer, value: 2_000_000m, currency: "EUR"));
            Assert.Equal(ContractOutcome.Success, updated.Outcome);
            Assert.Equal(2_000_000, updated.Value!.Value);
            Assert.Equal("EUR", updated.Value.CurrencyCode);
            Assert.Equal(2, updated.Value.Version);
            Assert.Equal(contract.Code, updated.Value.Code);
            Assert.Equal(customer, updated.Value.CustomerId);

            var unchanged = await env.Contracts().UpdateAsync(env.Owner1, contract.Id, 2,
                Input(customer, value: 2_000_000m, currency: "EUR"));
            Assert.Equal(2, unchanged.Value!.Version);

            Assert.Equal("IMMUTABLE",
                (await env.Contracts().UpdateAsync(env.Owner1, contract.Id, 2, Input(other))).Fields!["customerId"]);
            Assert.Equal(ContractOutcome.ConcurrentUpdate,
                (await env.Contracts().UpdateAsync(env.Owner1, contract.Id, 1, Input(customer))).Outcome);
            Assert.Equal("REQUIRED",
                (await env.Contracts().UpdateAsync(env.Owner1, contract.Id, null, Input(customer))).Fields!["version"]);
            Assert.Equal(ContractOutcome.NotFound,
                (await env.Contracts().UpdateAsync(env.Owner2, contract.Id, 2, Input(customer, value: 5m))).Outcome);
            Assert.Equal(ContractOutcome.Forbidden,
                (await env.Contracts().UpdateAsync(env.Admin, contract.Id, 2, Input(customer, value: 5m))).Outcome);
            Assert.Equal(ContractOutcome.NotFound,
                (await env.Contracts().UpdateAsync(env.Owner1, Guid.NewGuid(), 1, Input(customer))).Outcome);

            await using var db = env.NewContext();
            var stored = await db.Contracts.AsNoTracking().SingleAsync();
            Assert.Equal(2_000_000, stored.Value);
            Assert.Equal(customer, stored.CustomerId);
            var audit = await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "CONTRACT_UPDATE");
            Assert.Contains("1000000", audit.BeforeJson);
            Assert.Contains("2000000", audit.AfterJson);
        });
    }

    [PostgresFact]
    public async Task OnlyDraftAndRevisionRequestedCanBeEdited() // CTR-AC-04, CTR-01
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var customer = await env.NewCustomerAsync(env.Owner1);
            var contract = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
            var version = 1;
            foreach (var status in new[] { "Submitted", "Rejected", "Approved", "Active", "Cancelled", "Expired" })
            {
                await env.SetStatusAsync(contract.Id, status);
                var result = await env.Contracts().UpdateAsync(env.Owner1, contract.Id, version, Input(customer, value: 7m));
                Assert.Equal(ContractOutcome.NotEditable, result.Outcome);
            }

            await env.SetStatusAsync(contract.Id, "RevisionRequested");
            var allowed = await env.Contracts().UpdateAsync(env.Owner1, contract.Id, version, Input(customer, value: 7m));
            Assert.Equal(ContractOutcome.Success, allowed.Outcome);
            Assert.Equal("RevisionRequested", allowed.Value!.Status);
            await using var db = env.NewContext();
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action == "CONTRACT_UPDATE"));
        });
    }

    [PostgresFact]
    public async Task ListAndDetailApplyScopeBeforeSearchCountAndPaging() // CTR-AC-05
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var mine = await env.NewCustomerAsync(env.Owner1);
            var theirs = await env.NewCustomerAsync(env.Owner2, "777");
            for (var i = 0; i < 3; i++) await env.Contracts().CreateAsync(env.Owner1, Input(mine));
            var foreign = (await env.Contracts().CreateAsync(env.Owner2, Input(theirs))).Value!;

            var own = await env.Contracts().ListAsync(env.Owner1, new ContractListQuery(1, 2, "HD-", null, null));
            Assert.Equal(3, own.Page!.TotalCount);
            Assert.Equal(2, own.Page.Items.Count);
            Assert.All(own.Page.Items, item => Assert.Equal(env.Owner1, item.OwnerAccountId));
            Assert.Equal(4, (await env.Contracts().ListAsync(env.Admin, new ContractListQuery(1, 50, null, null, null))).Page!.TotalCount);
            Assert.Equal(0, (await env.Contracts().ListAsync(env.Owner1, new ContractListQuery(1, 50, null, theirs, null))).Page!.TotalCount);
            Assert.Equal(1, (await env.Contracts().ListAsync(env.Owner2, new ContractListQuery(1, 50, null, null, "draft"))).Page!.TotalCount);
            Assert.Equal("INVALID_VALUE",
                (await env.Contracts().ListAsync(env.Owner1, new ContractListQuery(1, 50, null, null, "zzz"))).Errors!["status"]);

            Assert.Equal(ContractOutcome.NotFound, (await env.Contracts().GetAsync(env.Owner1, foreign.Id)).Outcome);
            Assert.Equal(ContractOutcome.NotFound, (await env.Contracts().GetAsync(env.Owner1, Guid.NewGuid())).Outcome);
            var seen = await env.Contracts().GetAsync(env.Admin, foreign.Id);
            Assert.Equal(theirs, seen.Value!.CustomerId);
            Assert.Equal("KH-" + DateTime.UtcNow.Year + "-000002", seen.Value.CustomerCode);
        });
    }

    [PostgresFact]
    public async Task SuspendingTheCustomerHoldsItsContractsWithoutChangingTheirStatus() // CTR-AC-07, CUS-AC-07
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var customer = await env.NewCustomerAsync(env.Owner1);
            var draft = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
            var active = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
            var cancelled = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
            await env.SetStatusAsync(active.Id, "Active");
            await env.SetStatusAsync(cancelled.Id, "Cancelled");

            await env.Customers().SuspendAsync(env.Owner1, customer, "Nợ quá hạn");

            var viewDraft = (await env.Contracts().GetAsync(env.Owner1, draft.Id)).Value!;
            var viewActive = (await env.Contracts().GetAsync(env.Owner1, active.Id)).Value!;
            var viewCancelled = (await env.Contracts().GetAsync(env.Owner1, cancelled.Id)).Value!;
            Assert.True(viewDraft.OnHold);
            Assert.True(viewActive.OnHold);
            Assert.False(viewCancelled.OnHold);
            Assert.Equal(new[] { "Draft", "Active", "Cancelled" },
                new[] { viewDraft.Status, viewActive.Status, viewCancelled.Status });

            Assert.Equal(ContractOutcome.CustomerSuspended,
                (await env.Contracts().UpdateAsync(env.Owner1, draft.Id, 1, Input(customer, value: 9m))).Outcome);
            Assert.Equal("CUSTOMER_SUSPENDED", (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Fields!["customerId"]);

            await using var db = env.NewContext();
            var held = await db.AuditRecords.AsNoTracking().Where(a => a.Action == "CONTRACT_ON_HOLD")
                .Select(a => a.TargetId).ToListAsync();
            Assert.Equal(2, held.Count);
            Assert.Contains(draft.Id, held);
            Assert.Contains(active.Id, held);
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action == "CUSTOMER_SUSPEND"));
        });
    }

    [PostgresFact]
    public async Task ReactivationResumesOnlyEligibleContractsAndKeepsHistory() // CTR-AC-11, CUS-AC-09
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var customer = await env.NewCustomerAsync(env.Owner1);
            var valid = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
            var pastEnd = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
            var cancelled = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
            var expired = (await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!;
            await env.SetStatusAsync(cancelled.Id, "Cancelled");
            await env.SetStatusAsync(expired.Id, "Expired");
            await env.SetEndDateAsync(pastEnd.Id, Today.AddDays(-1));
            await env.Customers().SuspendAsync(env.Owner1, customer, null);

            var reactivated = await env.Customers().ReactivateAsync(env.Owner1, customer, "Đã thanh toán");
            Assert.Equal(CustomerOutcome.Success, reactivated.Outcome);

            await using var db = env.NewContext();
            var events = await db.AuditRecords.AsNoTracking()
                .Where(a => a.Action == "CONTRACT_RESUMED" || a.Action == "CONTRACT_NOT_ELIGIBLE")
                .ToDictionaryAsync(a => a.TargetId!.Value);
            Assert.Equal(4, events.Count);
            Assert.Equal("CONTRACT_RESUMED", events[valid.Id].Action);
            Assert.Equal("CONTRACT_NOT_ELIGIBLE", events[pastEnd.Id].Action);
            Assert.Equal("CONTRACT_PAST_END_DATE", events[pastEnd.Id].Reason);
            Assert.Equal("CONTRACT_CANCELLED", events[cancelled.Id].Reason);
            Assert.Equal("CONTRACT_EXPIRED", events[expired.Id].Reason);
            // Held history stays: ON_HOLD was written only for the two non-terminal contracts.
            Assert.Equal(2, await db.AuditRecords.CountAsync(a => a.Action == "CONTRACT_ON_HOLD"));

            Assert.False((await env.Contracts().GetAsync(env.Owner1, valid.Id)).Value!.OnHold);
            Assert.Equal("Cancelled", (await env.Contracts().GetAsync(env.Owner1, cancelled.Id)).Value!.Status);
            Assert.Equal("Expired", (await env.Contracts().GetAsync(env.Owner1, expired.Id)).Value!.Status);
            Assert.Equal(ContractOutcome.Success,
                (await env.Contracts().UpdateAsync(env.Owner1, valid.Id, 1, Input(customer, value: 11m))).Outcome);
        });
    }

    [PostgresFact]
    public async Task ContractWritesRacingWithASuspensionAreSplitCleanlyBeforeOrAfter() // CTR-AC-08, CUS-AC-08
    {
        await ServiceEnv.RunAsync(async env =>
        {
            var customer = await env.NewCustomerAsync(env.Owner1);
            var contracts = new List<ContractItem>();
            for (var i = 0; i < 6; i++) contracts.Add((await env.Contracts().CreateAsync(env.Owner1, Input(customer))).Value!);

            var updates = contracts.Select(c =>
                env.Contracts().UpdateAsync(env.Owner1, c.Id, 1, Input(customer, value: 42m))).ToList();
            var suspend = env.Customers().SuspendAsync(env.Owner1, customer, null);
            var results = await Task.WhenAll(updates);
            Assert.Equal(CustomerOutcome.Success, (await suspend).Outcome);

            Assert.All(results, r => Assert.True(
                r.Outcome is ContractOutcome.Success or ContractOutcome.CustomerSuspended, r.Outcome.ToString()));
            await using var db = env.NewContext();
            var suspendedAt = (await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "CUSTOMER_SUSPEND")).OccurredAtUtc;
            var updateTimes = await db.AuditRecords.AsNoTracking().Where(a => a.Action == "CONTRACT_UPDATE")
                .Select(a => a.OccurredAtUtc).ToListAsync();
            Assert.Equal(results.Count(r => r.Outcome == ContractOutcome.Success), updateTimes.Count);
            Assert.All(updateTimes, time => Assert.True(time <= suspendedAt)); // nothing slipped in after the suspension
            Assert.Equal(6, await db.AuditRecords.CountAsync(a => a.Action == "CONTRACT_ON_HOLD"));
        });
    }
}
