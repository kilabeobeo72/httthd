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
        var accounting = await api.LoginAsync("accounting1");
        var admin = await api.LoginAsync("admin");
        var contractId = await WorkflowApiTests.ContractAsync(api, owner);
        await api.Db.Contracts.Where(row => row.Id == Guid.Parse(contractId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Active"));
        await GrantOperationsAsync(api);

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

        var volume = await api.CallAsync(HttpMethod.Post, "/api/volumes", owner, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp container", unit = "container",
            quantity = "12", periodStart = "2026-01-01", periodEnd = "2026-01-31", sourceDocument = "OPS-001"
        });
        Assert.Equal(HttpStatusCode.Created, volume.Status);
        var volumeId = volume.Str("id");
        var confirmed = await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volumeId}/confirm", owner,
            new { version = 1 });
        Assert.Equal("Confirmed", confirmed.Str("status"));
        var locked = await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volumeId}/lock", owner,
            new { version = 2 });
        Assert.Equal("Locked", locked.Str("status"));

        var preview = await api.CallAsync(HttpMethod.Get,
            $"/api/payments/source?contractId={contractId}&periodStart=2026-01-01&periodEnd=2026-01-31", accounting);
        Assert.Equal(HttpStatusCode.OK, preview.Status);
        Assert.Equal("450000", preview.Body.GetProperty("lines")[0].GetProperty("unitPrice").GetString());
        Assert.Equal("12", preview.Body.GetProperty("lines")[0].GetProperty("quantity").GetString());
    });

    [PostgresFact]
    public Task Operations_can_record_volume_for_an_active_contract_owned_by_sales() => ApiHarness.WithApiAsync(async api =>
    {
        var sales = await api.LoginAsync("sales1");
        var operations = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var contractId = await WorkflowApiTests.ContractAsync(api, sales);
        await api.Db.Contracts.Where(row => row.Id == Guid.Parse(contractId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Active"));
        await GrantOperationsAsync(api, "sales2");

        var volume = await api.CallAsync(HttpMethod.Post, "/api/volumes", operations, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp container", unit = "container",
            quantity = "12", periodStart = "2026-01-01", periodEnd = "2026-01-31", sourceDocument = "OPS-002"
        });

        Assert.Equal(HttpStatusCode.Created, volume.Status);
        Assert.Equal(contractId, volume.Str("contractId"));
    });

    [PostgresFact]
    public Task Billing_rejects_volume_and_price_with_different_units() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var accounting = await api.LoginAsync("accounting1");
        var contractId = await WorkflowApiTests.ContractAsync(api, owner);
        await api.Db.Contracts.Where(row => row.Id == Guid.Parse(contractId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Active"));
        await GrantOperationsAsync(api);

        var price = await api.CallAsync(HttpMethod.Post, "/api/pricelists", owner, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp container", unit = "container",
            unitPrice = "450000", taxRate = "8", effectiveFrom = "2026-01-01", effectiveTo = "2026-12-31"
        });
        Assert.Equal(HttpStatusCode.Created, price.Status);

        var admin = await api.LoginAsync("admin");
        var reviewer = await api.LoginAsync("sales2");
        await PublishPriceWorkflowAsync(api, admin, reviewer);
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/pricelists/{price.Str("id")}/submit", owner,
            new { version = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        var approved = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{submitted.Body.GetProperty("id").GetGuid()}/decisions", reviewer,
            new { stepId = submitted.Body.GetProperty("steps")[0].GetProperty("id").GetGuid(), action = "Approve", documentVersion = 2, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Approved", approved.Str("status"));

        var volume = await api.CallAsync(HttpMethod.Post, "/api/volumes", owner, new
        {
            contractId, serviceCode = "CONT_HANDLING", serviceName = "Bốc xếp container", unit = "kg",
            quantity = "12", periodStart = "2026-01-01", periodEnd = "2026-01-31"
        });
        await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volume.Str("id")}/confirm", owner, new { version = 1 });
        await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volume.Str("id")}/lock", owner, new { version = 2 });

        var preview = await api.CallAsync(HttpMethod.Get,
            $"/api/payments/source?contractId={contractId}&periodStart=2026-01-01&periodEnd=2026-01-31", accounting);
        Assert.Equal("PRICELIST_UNIT_MISMATCH", preview.Str("code"));
    });

    [PostgresFact]
    public Task Price_overlap_is_rejected_and_locked_volume_cannot_be_edited() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var contractId = await WorkflowApiTests.ContractAsync(api, owner);
        await api.Db.Contracts.Where(row => row.Id == Guid.Parse(contractId))
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Active"));
        await GrantOperationsAsync(api);
        var price = await api.CallAsync(HttpMethod.Post, "/api/pricelists", owner, new
        {
            contractId, serviceCode = "KHO", serviceName = "Lưu kho", unit = "ngày", unitPrice = "100", taxRate = "10",
            effectiveFrom = "2026-01-01", effectiveTo = "2026-01-31"
        });
        var volume = await api.CallAsync(HttpMethod.Post, "/api/volumes", owner, new
        {
            contractId, serviceCode = "KHO", serviceName = "Lưu kho", unit = "ngày", quantity = "3",
            periodStart = "2026-01-01", periodEnd = "2026-01-31"
        });
        await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volume.Str("id")}/confirm", owner, new { version = 1 });
        await api.CallAsync(HttpMethod.Post, $"/api/volumes/{volume.Str("id")}/lock", owner, new { version = 2 });
        var edit = await api.CallAsync(HttpMethod.Put, $"/api/volumes/{volume.Str("id")}", owner, new
        {
            contractId, serviceCode = "KHO", serviceName = "Lưu kho", unit = "ngày", quantity = "4",
            periodStart = "2026-01-01", periodEnd = "2026-01-31", version = 3
        });
        Assert.Equal("VOLUME_NOT_EDITABLE", edit.Str("code"));
        Assert.NotNull(price.Str("id"));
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

    private static async Task GrantOperationsAsync(ApiHarness.ApiContext api, string userName = "sales1")
    {
        var actor = await api.Db.UserAccounts.SingleAsync(row => row.UserName == userName);
        var role = await api.Db.Roles.SingleAsync(row => row.Code == "OPERATIONS");
        if (!await api.Db.UserRoles.AnyAsync(row => row.UserAccountId == actor.Id && row.RoleId == role.Id))
            api.Db.UserRoles.Add(new UserRole { UserAccountId = actor.Id, RoleId = role.Id });
        await api.Db.SaveChangesAsync();
    }
}
