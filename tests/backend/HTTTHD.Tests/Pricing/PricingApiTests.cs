using System.Net;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Tests.Customers;
using HTTTHD.Tests.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Pricing;

public sealed class PricingApiTests
{
    [PostgresFact]
    public Task Price_and_volume_lifecycle_feeds_the_package_billing_source() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var contractId = await WorkflowApiTests.ContractAsync(api, owner);
        await api.Db.Contracts.Where(row => row.Id == Guid.Parse(contractId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Active"));
        var operations = await AssignOperationsAsync(api, owner, contractId);

        var price = await api.CallAsync(HttpMethod.Post, "/api/pricelists", owner, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp container", unit = "container",
            unitPrice = "450000", taxRate = "8", effectiveFrom = "2026-01-01", effectiveTo = "2026-12-31"
        });
        Assert.Equal(HttpStatusCode.Created, price.Status);
        Assert.Equal("Draft", price.Str("status"));
        var priceId = price.Str("id");

        await PublishPriceWorkflowAsync(api, admin, reviewer);
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/pricelists/{priceId}/submit", owner,
            new { version = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, submitted.Status);
        var approvalId = submitted.Body.GetProperty("id").GetGuid();
        var stepId = submitted.Body.GetProperty("steps")[0].GetProperty("id").GetGuid();
        var approved = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{approvalId}/decisions", reviewer,
            new { stepId, action = "Approve", documentVersion = 2, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Approved", approved.Str("status"));

        var volume = await api.CallAsync(HttpMethod.Post, "/api/volumes", operations, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp container", unit = "container",
            quantity = "12", periodStart = "2026-01-01", periodEnd = "2026-01-31", sourceDocument = "OPS-001"
        });
        Assert.Equal(HttpStatusCode.Created, volume.Status);
        var overlap = await api.CallAsync(HttpMethod.Post, "/api/pricelists", owner, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp", unit = "container",
            unitPrice = "1", taxRate = "8", effectiveFrom = "2026-12-31", effectiveTo = "2027-01-31"
        });
        Assert.Equal("PRICELIST_EFFECTIVE_OVERLAP", overlap.Str("code"));
        var next = await api.CallAsync(HttpMethod.Post, "/api/pricelists", owner, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp", unit = "container", supersedesId = priceId,
            unitPrice = "460000", taxRate = "8", effectiveFrom = "2027-01-01", effectiveTo = "2027-12-31"
        });
        Assert.Equal(2, next.Body.GetProperty("revision").GetInt32());
        var volumeId = volume.Str("id");
        var confirmed = await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volumeId}/confirm", operations,
            new { version = 1 });
        Assert.Equal("Confirmed", confirmed.Str("status"));
        var locked = await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volumeId}/lock", operations,
            new { version = 2 });
        Assert.Equal("Locked", locked.Str("status"));

        var accounting = await api.LoginAsync("accounting1");
        var january = $"/api/payments/source?contractId={contractId}&periodStart=2026-01-01&periodEnd=2026-01-31";
        Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Get, january, owner)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Get, january, accounting)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Post, "/api/payments", accounting,
            new { contractId, periodStart = "2026-01-01", periodEnd = "2026-01-31" },
            idempotencyKey: Guid.NewGuid().ToString())).Status);
        await ContractLifecyclePostgresTests.AddRole(api, "sales1", "ACCOUNTING");
        var preview = await api.CallAsync(HttpMethod.Get,
            $"/api/payments/source?contractId={contractId}&periodStart=2026-01-01&periodEnd=2026-01-31", owner);
        Assert.Equal(HttpStatusCode.OK, preview.Status);
        Assert.Equal("450000", preview.Body.GetProperty("lines")[0].GetProperty("unitPrice").GetString());
        Assert.Equal("12", preview.Body.GetProperty("lines")[0].GetProperty("quantity").GetString());
        var payment = await api.CallAsync(HttpMethod.Post, "/api/payments", owner,
            new { contractId, periodStart = "2026-01-01", periodEnd = "2026-01-31" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, payment.Status);
        var reopen = await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volumeId}/reopen", operations, new { version = 3 });
        Assert.Equal("VOLUME_ALREADY_BILLED", reopen.Str("code"));

        var wrongUnit = await api.CallAsync(HttpMethod.Post, "/api/volumes", operations, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp", unit = "kg",
            quantity = "12", periodStart = "2026-02-01", periodEnd = "2026-02-28"
        });
        Assert.Equal(HttpStatusCode.Created, wrongUnit.Status);
        var path = $"/api/volumes/{wrongUnit.Str("id")}";
        var rejected = await api.CallAsync(HttpMethod.Post, path + "/confirm", operations, new { version = 1 });
        Assert.Equal(HttpStatusCode.Conflict, rejected.Status);
        Assert.Equal("PRICELIST_UNIT_MISMATCH", rejected.Str("code"));
        Assert.Equal("Draft", (await api.CallAsync(HttpMethod.Get, path, operations)).Str("status"));

        // Simulate legacy data confirmed before the unit check was introduced.
        await api.Db.VolumeEntries.Where(x => x.Id == wrongUnit.Body.GetProperty("id").GetGuid())
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Status, "Confirmed").SetProperty(x => x.Version, 2));
        var partial = await api.CallAsync(HttpMethod.Get,
            $"/api/payments/source?contractId={contractId}&periodStart=2026-02-01&periodEnd=2026-02-14", owner);
        Assert.Equal("VOLUME_SPLIT_REQUIRED", partial.Str("code"));
        var mismatch = await api.CallAsync(HttpMethod.Get,
            $"/api/payments/source?contractId={contractId}&periodStart=2026-02-01&periodEnd=2026-02-28", owner);
        Assert.Equal("PRICELIST_UNIT_MISMATCH", mismatch.Str("code"));
        var withdrawn = await api.CallAsync(HttpMethod.Post, $"/api/volumes/{wrongUnit.Str("id")}/unconfirm", operations, new { version = 2 });
        Assert.Equal("Draft", withdrawn.Str("status"));

        var peerId = await ContractLifecyclePostgresTests.AddRole(api, "sales2", "OPERATIONS");
        await api.CallAsync(HttpMethod.Put, $"/api/volumes/assignments/{contractId}", owner,
            new { accountId = peerId, assigned = true });
        var corrected = await api.CallAsync(HttpMethod.Put, path, reviewer, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp", unit = "CONTAINER",
            quantity = "12", periodStart = "2026-02-01", periodEnd = "2026-02-28", version = 3
        });
        Assert.Equal(HttpStatusCode.OK, corrected.Status);
        var peerConfirmed = await api.CallAsync(HttpMethod.Post, path + "/confirm", reviewer, new { version = 4 });
        Assert.Equal("Confirmed", peerConfirmed.Str("status"));
        Assert.Equal(peerId, peerConfirmed.Body.GetProperty("confirmedBy").GetGuid());
        Assert.Equal(wrongUnit.Str("ownerAccountId"), peerConfirmed.Str("ownerAccountId"));

        var changeDate = new DateOnly(2026, 3, 15);
        api.Db.ContractChanges.Add(new()
        {
            Id = Guid.NewGuid(), ContractId = Guid.Parse(contractId), Code = "PL-TEST", Status = "Approved",
            OwnerAccountId = price.Body.GetProperty("ownerAccountId").GetGuid(),
            RequestedDate = changeDate, EffectiveDate = changeDate,
            ServicesJson = """[{"serviceCode":"CONT_HANDLING","unit":"container","unitPrice":500000,"addsService":false}]"""
        });
        await api.Db.SaveChangesAsync();
        var source = $"/api/payments/source?contractId={contractId}&periodStart=2026-03-01&periodEnd=2026-03-31";
        async Task<string> Record(string start, string end, string quantity)
        {
            var entry = await api.CallAsync(HttpMethod.Post, "/api/volumes", operations, new
            {
                contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp", unit = "container",
                quantity, periodStart = start, periodEnd = end
            });
            var path = $"/api/volumes/{entry.Str("id")}";
            var result = await api.CallAsync(HttpMethod.Post, path + "/confirm", operations, new { version = 1 });
            Assert.Equal("Confirmed", result.Str("status"));
            return path;
        }
        var aggregate = await Record("2026-03-01", "2026-03-31", "31");
        Assert.Equal("VOLUME_SPLIT_REQUIRED", (await api.CallAsync(HttpMethod.Get, source, owner)).Str("code"));
        await api.CallAsync(HttpMethod.Post, aggregate + "/unconfirm", operations, new { version = 2 });
        await Record("2026-03-01", "2026-03-14", "14");
        Assert.Equal("VOLUME_SPLIT_REQUIRED", (await api.CallAsync(HttpMethod.Get, source, owner)).Str("code"));
        await Record("2026-03-15", "2026-03-31", "17");
        var split = await api.CallAsync(HttpMethod.Get, source, owner);
        Assert.Equal("14800000", split.Str("net"));
        Assert.Equal(2, split.Body.GetProperty("lines").GetArrayLength());
    });

    [PostgresFact]
    public Task Locked_volume_requires_unlock_and_assignment() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var contractId = await WorkflowApiTests.ContractAsync(api, owner);
        await api.Db.Contracts.Where(row => row.Id == Guid.Parse(contractId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Active"));
        var operations = await AssignOperationsAsync(api, owner, contractId);
        var price = await api.CallAsync(HttpMethod.Post, "/api/pricelists", owner, new
        {
            contractId, serviceCode = "KHO", serviceName = "Lưu kho", unit = "ngày", unitPrice = "100", taxRate = "10",
            effectiveFrom = "2026-01-01", effectiveTo = "2026-01-31"
        });
        var volume = await api.CallAsync(HttpMethod.Post, "/api/volumes", operations, new
        {
            contractId, serviceCode = "KHO", serviceName = "Lưu kho", unit = "ngày", quantity = "3",
            periodStart = "2026-01-01", periodEnd = "2026-01-31"
        });
        await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volume.Str("id")}/confirm", operations, new { version = 1 });
        await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volume.Str("id")}/lock", operations, new { version = 2 });
        var edit = await api.CallAsync(HttpMethod.Put, $"/api/volumes/{volume.Str("id")}", operations, new
        {
            contractId, serviceCode = "KHO", serviceName = "Lưu kho", unit = "ngày", quantity = "4",
            periodStart = "2026-01-01", periodEnd = "2026-01-31", version = 3
        });
        Assert.Equal("VOLUME_NOT_EDITABLE", edit.Str("code"));
        Assert.NotNull(price.Str("id"));
        var reopened = await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volume.Str("id")}/reopen", operations, new { version = 3 });
        Assert.Equal("Draft", reopened.Str("status"));
        var accountId = await api.Db.UserAccounts.Where(x => x.UserName == "nobody").Select(x => x.Id).SingleAsync();
        await api.CallAsync(HttpMethod.Put, $"/api/volumes/assignments/{contractId}", owner, new { accountId, assigned = false });
        Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Get, $"/api/volumes/{volume.Str("id")}", operations)).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Post,
            $"/api/volumes/{volume.Str("id")}/confirm", operations, new { version = 4 })).Status);
    });

    [PostgresFact]
    public Task Addendum_price_alone_cannot_supply_tax_for_billing() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var contractId = await WorkflowApiTests.ContractAsync(api, owner);
        var id = Guid.Parse(contractId);
        await api.Db.Contracts.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Active"));
        var operations = await AssignOperationsAsync(api, owner, contractId);
        var sales = await ContractLifecyclePostgresTests.AddRole(api, "sales1", "ACCOUNTING");
        var date = new DateOnly(2026, 2, 1);
        api.Db.ContractChanges.Add(new()
        {
            Id = Guid.NewGuid(), ContractId = id, OwnerAccountId = sales, Code = "PL-NO-VAT", Status = "Approved",
            RequestedDate = date, EffectiveDate = date,
            ServicesJson = """[{"serviceCode":"KHO","unit":"ngày","unitPrice":120000,"addsService":false}]"""
        });
        await api.Db.SaveChangesAsync();
        var draft = await api.CallAsync(HttpMethod.Post, "/api/volumes", operations, new
        {
            contractId, serviceCode = "KHO", serviceName = "Lưu kho", unit = "ngày",
            quantity = "1", periodStart = "2026-02-01", periodEnd = "2026-02-01"
        });
        var result = await api.CallAsync(HttpMethod.Post, $"/api/volumes/{draft.Str("id")}/confirm", operations, new { version = 1 });
        Assert.Equal("Confirmed", result.Str("status"));
        var bill = await api.CallAsync(HttpMethod.Post, "/api/payments", owner,
            new { contractId, periodStart = "2026-02-01", periodEnd = "2026-02-01" },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("PRICELIST_NOT_FOUND", bill.Str("code"));
        Assert.Null((await api.Db.VolumeEntries.SingleAsync(x => x.ContractId == id)).ReservedPaymentId);
    });

    private static async Task PublishPriceWorkflowAsync(ApiHarness.ApiContext api, string admin, string reviewer)
    {
        var roleId = await api.Db.Roles.Where(row => row.Code == "SALES").Select(row => row.Id).SingleAsync();
        var reviewerId = await api.Db.UserAccounts.Where(row => row.UserName == "sales2").Select(row => row.Id).SingleAsync();
        var created = await api.CallAsync(HttpMethod.Post, "/api/workflow/definitions", admin, new
        {
            documentType = "PriceList", name = "Duyệt bảng giá",
            steps = new[] { new { order = 1, name = "Phê duyệt", roleId, assigneeId = reviewerId } }
        });
        Assert.Equal(HttpStatusCode.Created, created.Status);
        var published = await api.CallAsync(HttpMethod.Post, $"/api/workflow/definitions/{created.Str("id")}/publish", admin,
            new { version = created.Body.GetProperty("rowVersion").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, published.Status);
    }

    private static async Task<string> AssignOperationsAsync(ApiHarness.ApiContext api, string owner, string contractId)
    {
        var operatorId = await ContractLifecyclePostgresTests.AddRole(api, "nobody", "OPERATIONS");
        var operations = await api.LoginAsync("nobody");
        var path = $"/api/volumes/assignments/{contractId}";
        var before = await api.CallAsync(HttpMethod.Get, "/api/volumes/contracts", operations);
        Assert.Empty(before.Body.EnumerateArray());
        var denied = await api.CallAsync(HttpMethod.Post, "/api/volumes", operations, new
        {
            contractId, serviceCode = "KHO", serviceName = "Kho", unit = "ngày", quantity = "1",
            periodStart = "2026-01-01", periodEnd = "2026-01-31"
        });
        Assert.Equal(HttpStatusCode.Forbidden, denied.Status);
        Assert.Equal("VOLUME_NOT_ASSIGNED", denied.Str("code"));
        var assignment = new { accountId = operatorId, assigned = true };
        var sales2 = await api.LoginAsync("sales2");
        Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Put, path, sales2, assignment)).Status);
        Assert.Equal(HttpStatusCode.OK, (await api.CallAsync(HttpMethod.Put, path, owner, assignment)).Status);
        var after = await api.CallAsync(HttpMethod.Get, "/api/volumes/contracts", operations);
        Assert.Single(after.Body.EnumerateArray());
        return operations;
    }
}
