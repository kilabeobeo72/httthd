using System.Net;
using System.Text.Json;
using HTTTHD.Tests.Customers;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Payments;

public sealed class PaymentLifecycleTests
{
    [PostgresFact]
    public Task Approved_replacement_and_cancellation_preserve_signed_original_amounts() => PaymentApiTests.RunAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var original = await CreateApprovedAsync(api, owner, reviewer, admin);
        var originalId = original.GetProperty("documentId").GetGuid();
        await api.Db.PaymentStatements.Where(row => row.Id == originalId).ExecuteUpdateAsync(set => set.SetProperty(row => row.SigningStatus, "Signed"));
        var adjustment = await api.CallAsync(HttpMethod.Post, $"/api/payments/{originalId}/adjustments", owner,
            new { version = 4, reason = "Thay thế bảng có sai sót" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, adjustment.Status);
        var adjustedId = adjustment.Body.GetProperty("id").GetGuid();
        await api.CallAsync(HttpMethod.Post, $"/api/payments/{adjustedId}/reconcile", owner,
            new { version = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        await PaymentApiTests.PublishAsync(api, admin, "PaymentAdjustment");
        await ApproveAsync(api, owner, reviewer, $"/api/payments/{adjustedId}/submit", 2);
        var old = await api.CallAsync(HttpMethod.Get, $"/api/payments/{originalId}", owner);
        Assert.Equal(adjustedId, old.Body.GetProperty("replacedById").GetGuid());
        Assert.Equal("Signed", old.Str("signingStatus"));
        Assert.Equal("0.17", old.Str("total"));
        var cancellation = await api.CallAsync(HttpMethod.Post, $"/api/payments/{adjustedId}/cancellations", owner,
            new { version = 4, reason = "Hủy bảng theo đối soát" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, cancellation.Status);
        var requestId = cancellation.Body.GetProperty("id").GetGuid();
        await PaymentApiTests.PublishAsync(api, admin, "PaymentCancellation");
        await ApproveAsync(api, owner, reviewer, $"/api/payment-cancellations/{requestId}/submit", 1);
        var cancelled = await api.CallAsync(HttpMethod.Get, $"/api/payments/{adjustedId}", owner);
        Assert.Equal("Cancelled", cancelled.Str("status"));
        Assert.Equal("0.17", cancelled.Str("total"));
        Assert.Equal(1, await api.Db.OutboxMessages.CountAsync(row => row.EventType == "PaymentCancelled"));
        Assert.Equal(1, await api.Db.OutboxMessages.CountAsync(row => row.EventType == "PaymentReplaced"));
    });

    [PostgresFact]
    public Task Editing_after_reconciliation_invalidates_it_and_required_lines_cannot_be_omitted() => PaymentApiTests.RunAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var id = await PaymentApiTests.EligibleContractAsync(api, owner);
        await PaymentApiTests.GrantAccountingAsync(api);
        var created = await api.CallAsync(HttpMethod.Post, "/api/payments", owner,
            new { contractId = id, periodStart = "2026-01-01", periodEnd = "2026-01-31" }, idempotencyKey: Guid.NewGuid().ToString());
        var paymentId = created.Str("id");
        var lineId = created.Body.GetProperty("lines")[0].GetProperty("id").GetGuid();
        await api.CallAsync(HttpMethod.Post, $"/api/payments/{paymentId}/reconcile", owner, new { version = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        var edited = await api.CallAsync(HttpMethod.Put, $"/api/payments/{paymentId}/lines", owner,
            new { version = 2, reason = "Loại dòng để kiểm tra", lines = new[] { new { id = lineId, quantity = "3", unitPrice = "0.05", isIncluded = false } } },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(JsonValueKind.Null, edited.Body.GetProperty("reconciledVersion").ValueKind);
        var reconcile = await api.CallAsync(HttpMethod.Post, $"/api/payments/{paymentId}/reconcile", owner,
            new { version = 3 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("PAYMENT_REQUIRED_SERVICE_MISSING", reconcile.Str("code"));
    });

    [PostgresFact]
    public Task Unconfirmed_volume_rolls_back_the_payment_and_command() => PaymentApiTests.RunAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var id = await PaymentApiTests.EligibleContractAsync(api, owner);
        await PaymentApiTests.GrantAccountingAsync(api);
        var result = await api.CallAsync(HttpMethod.Post, "/api/payments", owner,
            new { contractId = id, periodStart = "2026-01-01", periodEnd = "2026-01-31" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("BILLING_SOURCE_INVALID", result.Str("code"));
        Assert.Equal(0, await api.Db.PaymentStatements.CountAsync());
        Assert.Equal(0, await api.Db.WorkflowCommands.CountAsync());
    }, new SampleBillingState { VolumeConfirmed = false });

    internal static async Task<JsonElement> CreateApprovedAsync(ApiHarness.ApiContext api, string owner, string reviewer, string admin)
    {
        var contractId = await PaymentApiTests.EligibleContractAsync(api, owner);
        await PaymentApiTests.GrantAccountingAsync(api);
        var created = await api.CallAsync(HttpMethod.Post, "/api/payments", owner,
            new { contractId, periodStart = "2026-01-01", periodEnd = "2026-01-31" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, created.Status);
        var id = created.Str("id");
        await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/reconcile", owner, new { version = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        await PaymentApiTests.PublishAsync(api, admin, "PaymentStatement");
        return await ApproveAsync(api, owner, reviewer, $"/api/payments/{id}/submit", 2);
    }

    private static async Task<JsonElement> ApproveAsync(ApiHarness.ApiContext api, string owner, string reviewer, string route, int version)
    {
        var submitted = await api.CallAsync(HttpMethod.Post, route, owner, new { documentVersion = version }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, submitted.Status);
        var approval = submitted.Body;
        var approved = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{approval.GetProperty("id").GetGuid()}/decisions", reviewer,
            new { stepId = approval.GetProperty("steps")[0].GetProperty("id").GetGuid(), action = "Approve", documentVersion = version + 1, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, approved.Status);
        Assert.Equal("Approved", approved.Str("status"));
        return approved.Body;
    }
}
