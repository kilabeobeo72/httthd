using System.Net;
using HTTTHD.Tests.Customers;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace HTTTHD.Tests.Workflow;

public sealed class WorkflowApiTests
{
    [PostgresFact]
    public Task Workflow_configuration_requires_an_authenticated_session() => ApiHarness.WithApiAsync(async api =>
    {
        var result = await api.CallAsync(HttpMethod.Get, "/api/workflow/document-types", null);
        Assert.Equal(HttpStatusCode.Unauthorized, result.Status);
    });

    [PostgresFact]
    public Task Configuration_rejects_empty_steps_and_non_admin_users() => ApiHarness.WithApiAsync(async api =>
    {
        var admin = await api.LoginAsync("admin");
        var sales = await api.LoginAsync("sales1");
        var body = new { documentType = "Contract", name = "Duyệt hợp đồng", steps = Array.Empty<object>() };
        Assert.Equal(HttpStatusCode.Forbidden,
            (await api.CallAsync(HttpMethod.Post, "/api/workflow/definitions", sales, body)).Status);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await api.CallAsync(HttpMethod.Post, "/api/workflow/definitions", admin, body)).Status);
    });

    [PostgresFact]
    public Task Work_items_follow_owner_and_return_after_revision() => ApiHarness.WithApiAsync(async api =>
    {
        const string path = "/api/work-items";
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CallAsync(HttpMethod.Get, path, null)).Status);
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        await PublishAsync(api, await api.LoginAsync("admin"));
        var id = await ContractAsync(api, owner);
        var pending = await api.CallAsync(HttpMethod.Get, path, owner);
        Assert.Equal("Submit", pending.Body[0].GetProperty("action").GetString());
        Assert.Equal(0, (await api.CallAsync(HttpMethod.Get, path, reviewer)).Body.GetArrayLength());
        var result = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Running", result.Str("status"));
        Assert.Equal(0, (await api.CallAsync(HttpMethod.Get, path, owner)).Body.GetArrayLength());
    });

    [PostgresFact]
    public Task Revision_restarts_the_workflow_and_keeps_snapshots_and_retried_decisions() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        await PublishAsync(api, admin);
        var id = await ContractAsync(api, owner);
        var key = Guid.NewGuid().ToString();
        var submitBody = new { documentVersion = 1 };
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner, submitBody,
            idempotencyKey: key);
        Assert.Equal(HttpStatusCode.OK, submitted.Status);
        var instance = submitted.Body;
        var instanceId = instance.GetProperty("id").GetGuid();
        var step = instance.GetProperty("steps")[0].GetProperty("id").GetGuid();
        var retry = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner, submitBody,
            idempotencyKey: key);
        Assert.Equal(instanceId, retry.Body.GetProperty("id").GetGuid());
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", (await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit",
            owner, new { documentVersion = 2 }, idempotencyKey: key)).Str("code"));
        Assert.Equal(HttpStatusCode.OK,
            (await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}", reviewer)).Status);
        var inbox = await api.CallAsync(HttpMethod.Get, "/api/approvals/inbox", reviewer);
        Assert.Single(inbox.Items());

        object Decision(string? reason) => new { stepId = step, action = "RequestRevision", reason,
            documentVersion = instance.GetProperty("documentVersion").GetInt32(),
            instanceVersion = instance.GetProperty("version").GetInt32() };
        var route = $"/api/approvals/{instanceId}/decisions";
        Assert.Equal(HttpStatusCode.Forbidden,
            (await api.CallAsync(HttpMethod.Post, route, owner, Decision("Sửa"), idempotencyKey: Guid.NewGuid().ToString())).Status);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await api.CallAsync(HttpMethod.Post, route, reviewer, Decision(" "), idempotencyKey: Guid.NewGuid().ToString())).Status);
        var decisionKey = Guid.NewGuid().ToString();
        var revised = await api.CallAsync(HttpMethod.Post, route, reviewer, Decision("Bổ sung điều khoản"), idempotencyKey: decisionKey);
        Assert.Equal("RevisionRequested", revised.Str("status"));
        var returned = await api.CallAsync(HttpMethod.Get, "/api/work-items", owner);
        Assert.Equal("Revise", returned.Body[0].GetProperty("action").GetString());
        var revisedAgain = await api.CallAsync(HttpMethod.Post, route, reviewer, Decision("Bổ sung điều khoản"), idempotencyKey: decisionKey);
        Assert.Equal(revised.Body.GetProperty("version").GetInt32(), revisedAgain.Body.GetProperty("version").GetInt32());
        var version = revised.Body.GetProperty("documentVersion").GetInt32();
        var next = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner,
            new { documentVersion = version }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(2, next.Body.GetProperty("round").GetInt32());
        var history = await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}/approval-history", owner);
        Assert.Equal(2, history.Body.GetArrayLength());
        Assert.Equal("RevisionRequested", history.Body[1].GetProperty("status").GetString());
        Assert.Equal("Bổ sung điều khoản", history.Body[1].GetProperty("steps")[0].GetProperty("decision").GetProperty("reason").GetString());
        Assert.Equal(1, await api.Db.AuditRecords.AsNoTracking().CountAsync(a => a.Action == "APPROVAL_REQUEST_REVISION"));
    });

    [PostgresFact]
    public Task Final_approval_and_rejection_are_terminal_and_admin_can_reassign() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        await PublishAsync(api, admin);
        var id = await ContractAsync(api, owner);
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        var instance = submitted.Body;
        var instanceId = instance.GetProperty("id").GetGuid();
        var stepId = instance.GetProperty("steps")[0].GetProperty("id").GetGuid();
        var ownerId = await api.Db.UserAccounts.Where(a => a.UserName == "sales1").Select(a => a.Id).SingleAsync();
        var assigned = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/assignments", admin,
            new { stepId, assigneeId = ownerId, reason = "Thay người xử lý", instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, assigned.Status);
        object Decision(string action) => new { stepId, action, reason = "Đã kiểm tra", documentVersion = 2, instanceVersion = 2 };
        Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Post,
            $"/api/approvals/{instanceId}/decisions", reviewer, Decision("Approve"), idempotencyKey: Guid.NewGuid().ToString())).Status);
        var approved = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/decisions", owner,
            Decision("Approve"), idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Approved", approved.Str("status"));
        var contract = await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}", owner);
        Assert.Equal("Approved", contract.Str("status"));
        Assert.Equal(HttpStatusCode.Conflict, (await api.CallAsync(HttpMethod.Post,
            $"/api/contracts/{id}/submit", owner, new { documentVersion = 3 }, idempotencyKey: Guid.NewGuid().ToString())).Status);
    });

    internal static async Task<JsonElement> PublishAsync(ApiHarness.ApiContext api, string admin, int stepCount = 1)
    {
        var role = await api.Db.Roles.SingleAsync(r => r.Code == "SALES");
        var reviewer = await api.Db.UserAccounts.SingleAsync(a => a.UserName == "sales2");
        var created = await api.CallAsync(HttpMethod.Post, "/api/workflow/definitions", admin,
            new { documentType = "Contract", name = "Duyệt hợp đồng", steps = Enumerable.Range(1, stepCount).Select(order =>
                new { order, name = $"Kiểm tra {order}", roleId = role.Id, assigneeId = reviewer.Id }).ToArray() });
        Assert.Equal(HttpStatusCode.Created, created.Status);
        var id = created.Body.GetProperty("id").GetGuid();
        var published = await api.CallAsync(HttpMethod.Post, $"/api/workflow/definitions/{id}/publish", admin,
            new { version = created.Body.GetProperty("rowVersion").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, published.Status);
        return published.Body;
    }

    [PostgresFact]
    public Task Attachment_changes_invalidate_submission_and_snapshot_files_survive_removal() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        await PublishAsync(api, await api.LoginAsync("admin"));
        var id = await ContractAsync(api, owner);
        var bytes = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\nworkflow snapshot\n%%EOF");
        var uploaded = await api.CallMultipartAsync(HttpMethod.Post, $"/api/contracts/{id}/attachments", owner,
            "original.pdf", "application/pdf", bytes);
        Assert.Equal(HttpStatusCode.Created, uploaded.Status);
        Assert.Equal("CONCURRENT_UPDATE", (await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString())).Str("code"));
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner,
            new { documentVersion = 2 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, submitted.Status);
        var instanceId = submitted.Body.GetProperty("id").GetGuid();
        var stepId = submitted.Body.GetProperty("steps")[0].GetProperty("id").GetGuid();
        var revised = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/decisions", reviewer,
            new { stepId, action = "RequestRevision", reason = "Thay PDF", documentVersion = 3, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, revised.Status);
        var fileId = uploaded.Str("id");
        await api.CallAsync(HttpMethod.Delete, $"/api/contracts/{id}/attachments/{fileId}", owner);
        var historical = await api.DownloadAsync($"/api/contracts/{id}/approval-history/{instanceId}/attachments/{fileId}", reviewer);
        Assert.Equal(HttpStatusCode.OK, historical.Status);
        Assert.Equal(bytes, historical.Bytes);
        Assert.Equal(HttpStatusCode.NotFound,
            (await api.DownloadAsync($"/api/contracts/{id}/attachments/{fileId}", owner)).Status);
    });

    [PostgresFact]
    public Task Publishing_new_configuration_preserves_running_steps_and_prevents_skipping() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var roleId = (await api.Db.Roles.SingleAsync(row => row.Code == "SALES")).Id;
        var reviewerId = (await api.Db.UserAccounts.SingleAsync(row => row.UserName == "sales2")).Id;
        var definition = await api.CallAsync(HttpMethod.Post, "/api/workflow/definitions", admin, new {
            documentType = "Contract", name = "Hai bước", steps = new[] {
                new { order = 1, name = "Rà soát", roleId, assigneeId = reviewerId },
                new { order = 2, name = "Quyết định", roleId, assigneeId = reviewerId } } });
        var definitionId = definition.Str("id");
        await api.CallAsync(HttpMethod.Post, $"/api/workflow/definitions/{definitionId}/publish", admin, new { version = 1 });
        var id = await ContractAsync(api, owner);
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        var instance = submitted.Body;
        var instanceId = instance.GetProperty("id").GetGuid();
        await PublishAsync(api, admin);
        Assert.Equal(2, instance.GetProperty("steps").GetArrayLength());
        var wrongStep = instance.GetProperty("steps")[1].GetProperty("id").GetGuid();
        var skipped = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/decisions", reviewer,
            new { stepId = wrongStep, action = "Approve", documentVersion = 2, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("STEP_ALREADY_COMPLETED", skipped.Str("code"));
        var first = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/decisions", reviewer,
            new { stepId = instance.GetProperty("steps")[0].GetProperty("id").GetGuid(), action = "Approve", documentVersion = 2, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Running", first.Str("status"));
        Assert.False(string.IsNullOrWhiteSpace(first.Str("submittedByRoleName")));
        Assert.False(string.IsNullOrWhiteSpace(first.Body.GetProperty("steps")[0].GetProperty("roleName").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(first.Body.GetProperty("steps")[0].GetProperty("decision").GetProperty("actorName").GetString()));
        var completed = await api.Db.OutboxMessages.AsNoTracking().SingleAsync(row => row.EventType == "ApprovalStepCompleted");
        var completedPayload = JsonDocument.Parse(completed.PayloadJson).RootElement;
        Assert.Equal(instance.GetProperty("steps")[0].GetProperty("id").GetGuid(), completedPayload.GetProperty("stepId").GetGuid());
        Assert.Equal(reviewerId, completedPayload.GetProperty("assigneeId").GetGuid());
        var rejected = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/decisions", reviewer,
            new { stepId = wrongStep, action = "Reject", reason = "Không đạt", documentVersion = 3, instanceVersion = 2 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Rejected", rejected.Str("status"));
        Assert.Equal(HttpStatusCode.Conflict, (await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner,
            new { documentVersion = 4 }, idempotencyKey: Guid.NewGuid().ToString())).Status);
        var history = await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}/approval-history", owner);
        Assert.Equal(1, history.Body[0].GetProperty("definitionRevision").GetInt32());
        Assert.Equal(2, history.Body[0].GetProperty("steps").GetArrayLength());
        var terminalEvent = await api.Db.OutboxMessages.AsNoTracking().SingleAsync(row => row.EventType == "DocumentRejected");
        Assert.Equal(wrongStep, JsonDocument.Parse(terminalEvent.PayloadJson).RootElement.GetProperty("stepId").GetGuid());
    });

    internal static async Task<string> ContractAsync(ApiHarness.ApiContext api, string owner)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = new[] { new DateOnly(2026, 1, 1), today.AddDays(-30) }.Min();
        var end = new[] { new DateOnly(2026, 12, 31), today.AddDays(30) }.Max();
        var customer = await api.CallAsync(HttpMethod.Post, "/api/customers", owner,
            new { name = "Khách hàng workflow", taxCode = Guid.NewGuid().ToString("N") });
        var created = await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, new {
            customerId = customer.Str("id"), startDate = start, endDate = end, value = 5000000,
            currencyCode = "VND", paymentTerms = "30 ngày", serviceTerms = "Kho bãi", paymentPeriods = 4 });
        Assert.Equal(HttpStatusCode.Created, created.Status);
        return created.Str("id")!;
    }

    [PostgresFact]
    public Task Reassigning_a_pending_step_emits_the_affected_step_and_new_assignee() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var admin = await api.LoginAsync("admin");
        await PublishAsync(api, admin, 2);
        var documentId = await ContractAsync(api, owner);
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{documentId}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        var instanceId = submitted.Body.GetProperty("id").GetGuid();
        var stepId = submitted.Body.GetProperty("steps")[1].GetProperty("id").GetGuid();
        var assigneeId = await api.Db.UserAccounts.Where(row => row.UserName == "sales1").Select(row => row.Id).SingleAsync();
        var reassigned = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/assignments", admin,
            new { stepId, assigneeId, reason = "Đổi bước sau", instanceVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, reassigned.Status);
        var message = await api.Db.OutboxMessages.AsNoTracking().SingleAsync(row => row.EventType == "ApprovalReassigned");
        var payload = JsonDocument.Parse(message.PayloadJson).RootElement;
        Assert.Equal(stepId, payload.GetProperty("stepId").GetGuid());
        Assert.Equal(assigneeId, payload.GetProperty("assigneeId").GetGuid());
    });
}
