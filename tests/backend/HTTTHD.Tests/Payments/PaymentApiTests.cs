using System.Net;
using System.Text.Json;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Tests.Customers;
using HTTTHD.Tests.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HTTTHD.Tests.Payments;

public sealed class PaymentApiTests
{
    [PostgresFact]
    public Task Owner_calculates_reconciles_and_approves_a_payment_with_frozen_source_prices()
    {
        var state = new SampleBillingState();
        return RunAsync(async api =>
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CallAsync(HttpMethod.Get, "/api/payments", null)).Status);
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var contractId = await EligibleContractAsync(api, owner);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Post, "/api/payments", owner,
            new { contractId, periodStart = "2026-01-01", periodEnd = "2026-01-31" }, idempotencyKey: Guid.NewGuid().ToString())).Status);
        await GrantAccountingAsync(api);
        var key = Guid.NewGuid().ToString();
        var body = new { contractId, periodStart = "2026-01-01", periodEnd = "2026-01-31" };
        var created = await api.CallAsync(HttpMethod.Post, "/api/payments", owner, body, idempotencyKey: key);
        Assert.Equal(HttpStatusCode.Created, created.Status);
        Assert.Equal("0.17", created.Str("total"));
        var id = created.Str("id");
        state.UnitPrice = .25m;
        state.PriceVersion = "v2";
        var frozen = await api.CallAsync(HttpMethod.Get, $"/api/payments/{id}", owner);
        Assert.Equal("0.05", frozen.Body.GetProperty("lines")[0].GetProperty("originalUnitPrice").GetString());
        Assert.Equal("0.17", frozen.Str("total"));
        Assert.Equal(id, (await api.CallAsync(HttpMethod.Post, "/api/payments", owner, body, idempotencyKey: key)).Str("id"));
        Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Get, $"/api/payments/{id}", reviewer)).Status);
        Assert.Equal("PAYMENT_NOT_RECONCILED", (await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString())).Str("code"));
        var lineId = created.Body.GetProperty("lines")[0].GetProperty("id").GetGuid();
        var edited = await api.CallAsync(HttpMethod.Put, $"/api/payments/{id}/lines", owner,
            new { version = 1, reason = "Điều chỉnh sản lượng đối soát", lines = new[] { new { id = lineId, quantity = "4", unitPrice = "0.05", isIncluded = true } } },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, edited.Status);
        Assert.Equal("0.22", edited.Str("total"));
        Assert.Equal("3", edited.Body.GetProperty("lines")[0].GetProperty("originalQuantity").GetString());
        var reconciled = await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/reconcile", owner,
            new { version = 2 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(3, reconciled.Body.GetProperty("reconciledVersion").GetInt32());
        await PublishAsync(api, admin, "PaymentStatement");
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/submit", owner,
            new { documentVersion = 3 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, submitted.Status);
        Assert.Equal(HttpStatusCode.OK, (await api.CallAsync(HttpMethod.Get, $"/api/payments/{id}", reviewer)).Status);
        var approval = submitted.Body;
        var approved = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{approval.GetProperty("id").GetGuid()}/decisions", reviewer,
            new { stepId = approval.GetProperty("steps")[0].GetProperty("id").GetGuid(), action = "Approve", documentVersion = 4, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Approved", approved.Str("status"));
        Assert.Equal("PAYMENT_NOT_EDITABLE", (await api.CallAsync(HttpMethod.Put, $"/api/payments/{id}/lines", owner,
            new { version = 5, reason = "Thử sửa sau duyệt", lines = new[] { new { id = lineId, quantity = "5", unitPrice = "0.05", isIncluded = true } } },
            idempotencyKey: Guid.NewGuid().ToString())).Str("code"));
        var adjustment = await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/adjustments", owner,
            new { version = 5, reason = "Sai sót được phát hiện sau duyệt" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, adjustment.Status);
        Assert.Equal("Adjustment", adjustment.Str("kind"));
        Assert.Equal("0.22", adjustment.Str("total"));
        Assert.Equal("0.22", (await api.CallAsync(HttpMethod.Get, $"/api/payments/{id}", owner)).Str("total"));
        Assert.Equal("PAYMENT_CHANGE_IN_PROGRESS", (await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/cancellations", owner,
            new { version = 6, reason = "Đang có điều chỉnh" }, idempotencyKey: Guid.NewGuid().ToString())).Str("code"));
        }, state);
    }

    [PostgresFact]
    public Task Duplicate_manifest_is_rejected_and_failed_source_reservation_rolls_back_all_rows()
    {
        var state = new SampleBillingState();
        return RunAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            await GrantAccountingAsync(api);
            var contractId = await EligibleContractAsync(api, owner);
            var input = new { contractId, periodStart = "2026-01-01", periodEnd = "2026-01-31" };
            state.FailReservation = true;
            var failed = await api.CallAsync(HttpMethod.Post, "/api/payments", owner, input, idempotencyKey: Guid.NewGuid().ToString());
            Assert.Equal("TEST_RESERVATION_FAILED", failed.Str("code"));
            Assert.Empty(await api.Db.PaymentStatements.ToListAsync());
            Assert.Empty(await api.Db.WorkflowCommands.ToListAsync());
            Assert.False(await api.Db.OutboxMessages.AnyAsync(row => row.EventType == "TestBillingReservation"));
            Assert.False(await api.Db.AuditRecords.AnyAsync(row => row.Action == "PAYMENT_CREATE"));
            state.FailReservation = false;
            Assert.Equal(HttpStatusCode.Created, (await api.CallAsync(HttpMethod.Post, "/api/payments", owner, input, idempotencyKey: Guid.NewGuid().ToString())).Status);
            var duplicate = await api.CallAsync(HttpMethod.Post, "/api/payments", owner, input, idempotencyKey: Guid.NewGuid().ToString());
            Assert.Equal("PAYMENT_SOURCE_ALREADY_USED", duplicate.Str("code"));
            Assert.Single(await api.Db.PaymentStatements.ToListAsync());
            Assert.Single(await api.Db.WorkflowCommands.ToListAsync());
        }, state);
    }

    [PostgresFact]
    public Task Development_sample_billing_source_supports_preview_create_and_duplicate_period_rejection() =>
        ApiHarness.WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            await GrantAccountingAsync(api);
            var contractId = await EligibleContractAsync(api, owner);
            var preview = await api.CallAsync(HttpMethod.Get,
                $"/api/payments/source?contractId={contractId}&periodStart=2026-01-01&periodEnd=2026-01-10", owner);
            Assert.Equal(HttpStatusCode.OK, preview.Status);
            Assert.Equal(2, preview.Body.GetProperty("lines").GetArrayLength());
            Assert.Equal("CONT_HANDLING", preview.Body.GetProperty("lines")[0].GetProperty("serviceCode").GetString());
            Assert.Equal("WAREHOUSE_STORAGE", preview.Body.GetProperty("lines")[1].GetProperty("serviceCode").GetString());
            var input = new { contractId, periodStart = "2026-01-01", periodEnd = "2026-01-10" };
            var created = await api.CallAsync(HttpMethod.Post, "/api/payments", owner, input, idempotencyKey: Guid.NewGuid().ToString());
            Assert.Equal(HttpStatusCode.Created, created.Status);
            var duplicate = await api.CallAsync(HttpMethod.Post, "/api/payments", owner, input, idempotencyKey: Guid.NewGuid().ToString());
            Assert.Equal("PAYMENT_SOURCE_ALREADY_USED", duplicate.Str("code"));
            var outOfRange = await api.CallAsync(HttpMethod.Get,
                $"/api/payments/source?contractId={contractId}&periodStart=2025-12-01&periodEnd=2025-12-31", owner);
            Assert.Equal("BILLING_SOURCE_INVALID", outOfRange.Str("code"));
        }, services => services.AddScoped<IBillingSource, DevelopmentSampleBillingSource>());

    internal static Task RunAsync(Func<ApiHarness.ApiContext, Task> run, SampleBillingState? state = null) => ApiHarness.WithApiAsync(run, services =>
    {
        services.AddSingleton(state ?? new SampleBillingState());
        services.AddScoped<IBillingSource, SampleBillingSource>();
    });

    internal static async Task<Guid> EligibleContractAsync(ApiHarness.ApiContext api, string owner)
    {
        var id = Guid.Parse(await WorkflowApiTests.ContractAsync(api, owner));
        await api.Db.Contracts.Where(row => row.Id == id).ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Active"));
        return id;
    }

    internal static async Task GrantAccountingAsync(ApiHarness.ApiContext api)
    {
        var actor = await api.Db.UserAccounts.SingleAsync(row => row.UserName == "sales1");
        var role = await api.Db.Roles.SingleAsync(row => row.Code == "ACCOUNTING");
        api.Db.UserRoles.Add(new UserRole { UserAccountId = actor.Id, RoleId = role.Id });
        await api.Db.SaveChangesAsync();
    }

    internal static async Task PublishAsync(ApiHarness.ApiContext api, string admin, string documentType)
    {
        var role = await api.Db.Roles.SingleAsync(row => row.Code == "SALES");
        var actor = await api.Db.UserAccounts.SingleAsync(row => row.UserName == "sales2");
        var definition = await api.CallAsync(HttpMethod.Post, "/api/workflow/definitions", admin,
            new { documentType, name = "Duyệt " + documentType, steps = new[] { new { order = 1, name = "Phê duyệt", roleId = role.Id, assigneeId = actor.Id } } });
        Assert.Equal(HttpStatusCode.Created, definition.Status);
        var result = await api.CallAsync(HttpMethod.Post, $"/api/workflow/definitions/{definition.Str("id")}/publish", admin, new { version = 1 });
        Assert.Equal(HttpStatusCode.OK, result.Status);
    }
}
