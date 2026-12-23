using System.Net;
using HTTTHD.Api.Conversations;
using HTTTHD.Tests.Customers;
using HTTTHD.Tests.Workflow;
using HTTTHD.Tests.Payments;
using HTTTHD.Api.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HTTTHD.Tests.BusinessAssistant;

public sealed class BusinessAssistantApiTests
{
    [PostgresFact]
    public Task Context_and_model_receive_only_currently_permitted_records() => RunAsync(async (api, agent) =>
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CallAsync(HttpMethod.Get, "/api/business-assistant/context", null)).Status);
        var owner = await api.LoginAsync("sales1");
        var other = await api.LoginAsync("sales2");
        var nobody = await api.LoginAsync("nobody");
        var id = await WorkflowApiTests.ContractAsync(api, owner);
        var hidden = await WorkflowApiTests.ContractAsync(api, other);
        var visibleCode = (await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}", owner)).Str("code");
        var hiddenCode = (await api.CallAsync(HttpMethod.Get, $"/api/contracts/{hidden}", other)).Str("code");
        Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Get, "/api/business-assistant/context", nobody)).Status);
        var context = await api.CallAsync(HttpMethod.Get, "/api/business-assistant/context", owner);
        Assert.Equal(HttpStatusCode.OK, context.Status);
        Assert.Single(context.Items());
        Assert.Equal(id, context.Items()[0].GetProperty("documentId").GetString());
        var denied = await api.CallAsync(HttpMethod.Get, $"/api/business-assistant/context?documentType=Contract&documentId={hidden}", owner);
        Assert.Equal(HttpStatusCode.NotFound, denied.Status);
        var search = await api.CallAsync(HttpMethod.Get, $"/api/business-assistant/context?search={hiddenCode}", owner);
        Assert.Empty(search.Items());
        var auditCount = await api.Db.AuditRecords.CountAsync();
        var commands = await api.Db.WorkflowCommands.CountAsync();
        var requestedAt = DateTimeOffset.UtcNow;
        var reply = await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = "Hồ sơ đang ở đâu?" });
        Assert.Equal(HttpStatusCode.OK, reply.Status);
        Assert.Contains(visibleCode!, reply.Str("answer"));
        Assert.InRange(reply.Body.GetProperty("retrievedAtUtc").GetDateTimeOffset(), requestedAt, DateTimeOffset.UtcNow);
        Assert.Contains(visibleCode!, agent.Messages![1].Content);
        Assert.DoesNotContain(hiddenCode!, agent.Messages[1].Content);
        Assert.DoesNotContain("paymentTerms", agent.Messages[1].Content);
        Assert.DoesNotContain(id, agent.Messages[1].Content);
        Assert.Equal(auditCount, await api.Db.AuditRecords.CountAsync());
        Assert.Equal(commands, await api.Db.WorkflowCommands.CountAsync());
        Assert.Empty(await api.Db.Conversations.ToListAsync());
        var account = await api.Db.UserAccounts.SingleAsync(row => row.UserName == "sales1");
        await api.Db.UserRoles.Where(row => row.UserAccountId == account.Id).ExecuteDeleteAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = "Hỏi lại" })).Status);
        Assert.Equal(1, agent.Calls);
    });

    [PostgresFact]
    public Task Invalid_questions_empty_scope_and_untrusted_provider_output_are_safe() => RunAsync(async (api, agent) =>
    {
        var owner = await api.LoginAsync("sales1");
        Assert.Equal(HttpStatusCode.BadRequest, (await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = " " })).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = new string('x', 2001) })).Status);
        var empty = await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = "Ai xử lý?" });
        Assert.Equal(HttpStatusCode.OK, empty.Status);
        Assert.Empty(empty.Body.GetProperty("sources").EnumerateArray());
        Assert.Equal(0, agent.Calls);
        await WorkflowApiTests.ContractAsync(api, owner);
        foreach (var payload in new[] { "Không có JSON", "{\"intent\":\"status\",\"sourceIds\":[\"S999\"]}", "{\"intent\":\"delete\",\"sourceIds\":[\"S1\"]}" })
        {
            agent.Reply = payload;
            var invalid = await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = "Ai xử lý?" });
            Assert.Equal(HttpStatusCode.ServiceUnavailable, invalid.Status);
            Assert.Equal("ASSISTANT_UNAVAILABLE", invalid.Str("code"));
        }
        agent.Fail = true;
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = "Ai xử lý?" })).Status);
    });

    [PostgresFact]
    public Task Exact_code_in_question_can_find_older_record_beyond_default_page() => RunAsync(async (api, agent) =>
    {
        var owner = await api.LoginAsync("sales1");
        var id = Guid.Parse(await WorkflowApiTests.ContractAsync(api, owner));
        var original = await api.Db.Contracts.AsNoTracking().SingleAsync(row => row.Id == id);
        for (var index = 0; index < 22; index++)
        {
            var copy = new HTTTHD.Api.Contracts.Contract
            {
                Id = Guid.NewGuid(), Code = $"HD-2026-{900000 + index}", CustomerId = original.CustomerId,
                OwnerAccountId = original.OwnerAccountId, StartDate = original.StartDate, EndDate = original.EndDate,
                Value = original.Value, CurrencyCode = original.CurrencyCode, PaymentTerms = original.PaymentTerms, ServiceTerms = original.ServiceTerms,
                PaymentPeriods = original.PaymentPeriods, CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow
            };
            api.Db.Contracts.Add(copy);
        }
        await api.Db.SaveChangesAsync();
        var list = await api.CallAsync(HttpMethod.Get, "/api/business-assistant/context", owner);
        Assert.Equal(20, list.Items().Count);
        Assert.True(list.Body.GetProperty("truncated").GetBoolean());
        Assert.Equal(23, list.Body.GetProperty("totalCount").GetInt32());
        var answer = await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = $"Trạng thái {original.Code}?" });
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.Equal(id, answer.Body.GetProperty("sources")[0].GetProperty("documentId").GetGuid());
        Assert.True(agent.Messages![1].Content.Length <= 12000);
    });

    [PostgresFact]
    public Task History_is_bounded_and_keeps_latest_reason_and_current_handler() => RunAsync(async (api, agent) =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        await WorkflowApiTests.PublishAsync(api, await api.LoginAsync("admin"));
        var id = Guid.Parse(await WorkflowApiTests.ContractAsync(api, owner));
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        var instanceId = submitted.Body.GetProperty("id").GetGuid();
        var original = await api.Db.ApprovalInstances.AsNoTracking().Include(row => row.Steps).SingleAsync(row => row.Id == instanceId);
        await api.Db.ApprovalInstances.Where(row => row.Id == instanceId).ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "RevisionRequested"));
        for (var round = 2; round <= 12; round++)
        {
            var copy = new HTTTHD.Api.Workflow.ApprovalInstance
            {
                Id = Guid.NewGuid(), DocumentType = "Contract", DocumentId = id, DocumentCode = original.DocumentCode,
                OwnerAccountId = original.OwnerAccountId, SubmittedBy = original.SubmittedBy, SubmittedByName = original.SubmittedByName,
                DefinitionId = original.DefinitionId, DefinitionName = original.DefinitionName, DefinitionRevision = 1,
                Round = round, Status = round == 12 ? "Running" : "RevisionRequested", SubmittedAtUtc = DateTimeOffset.UtcNow
            };
            for (var order = 1; order <= 3; order++)
            {
                var step = new HTTTHD.Api.Workflow.ApprovalStep
                {
                    Id = Guid.NewGuid(), Order = order, Name = $"Bước {order}", RoleId = original.Steps[0].RoleId,
                    RoleName = "Sales", AssigneeId = original.Steps[0].AssigneeId, AssigneeName = "sales2",
                    Status = order == 3 && round == 12 ? "Current" : "RevisionRequested"
                };
                if (step.Status != "Current") step.Decision = new()
                {
                    Id = Guid.NewGuid(), ActorId = step.AssigneeId, ActorName = "sales2", Action = "RequestRevision",
                    Reason = $"Latest-{round}-{order}-" + new string('x', 970), OccurredAtUtc = DateTimeOffset.UtcNow
                };
                step.Assignments.Add(new() { Id = Guid.NewGuid(), AssigneeId = step.AssigneeId, AssigneeName = "sales2", ActorId = original.OwnerAccountId, ActorName = "sales1", OccurredAtUtc = DateTimeOffset.UtcNow });
                copy.Steps.Add(step);
            }
            api.Db.ApprovalInstances.Add(copy);
        }
        await api.Db.SaveChangesAsync();
        agent.Reply = "{\"intent\":\"history\",\"sourceIds\":[\"S1\"]}";
        var result = await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", reviewer, new { question = "Lịch sử xử lý?", documentType = "Contract", documentId = id });
        Assert.Equal(HttpStatusCode.OK, result.Status);
        Assert.Contains("Latest-12-1", result.Str("answer"));
        Assert.True(result.Body.GetProperty("truncated").GetBoolean());
        Assert.True(agent.Messages![1].Content.Length <= 12000);
        var context = System.Text.Json.JsonDocument.Parse(agent.Messages[1].Content).RootElement;
        Assert.Equal("sales2", context.GetProperty("items")[0].GetProperty("currentHandler").GetString());
        Assert.Equal(12, context.GetProperty("items")[0].GetProperty("history")[0].GetProperty("round").GetInt32());
        Assert.Equal(12, context.GetProperty("items")[0].GetProperty("historyTotalCount").GetInt32());
    });

    [PostgresFact]
    public Task Payment_inbox_uses_assignment_and_current_role_without_expanding_contract_scope() => RunAsync(async (api, agent) =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        await PaymentApiTests.GrantAccountingAsync(api);
        var contractId = await PaymentApiTests.EligibleContractAsync(api, owner);
        var created = await api.CallAsync(HttpMethod.Post, "/api/payments", owner,
            new { contractId, periodStart = "2026-01-01", periodEnd = "2026-01-31" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, created.Status);
        var id = created.Str("id");
        await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/reconcile", owner, new { version = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        await PaymentApiTests.PublishAsync(api, admin, "PaymentStatement");
        await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/submit", owner, new { documentVersion = 2 }, idempotencyKey: Guid.NewGuid().ToString());
        var inbox = await api.CallAsync(HttpMethod.Get, "/api/business-assistant/context?filter=inbox", reviewer);
        Assert.Equal(HttpStatusCode.OK, inbox.Status);
        Assert.Equal("PaymentStatement", Assert.Single(inbox.Items()).GetProperty("documentType").GetString());
        Assert.Equal("sales2", inbox.Items()[0].GetProperty("currentHandler").GetString());
        Assert.Empty((await api.CallAsync(HttpMethod.Get, "/api/business-assistant/context?filter=mine", reviewer)).Items());
        var answer = await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", reviewer,
            new { question = "Ai xử lý?", documentType = "PaymentStatement", documentId = id });
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.DoesNotContain("unitPrice", agent.Messages![1].Content);
        var role = await api.Db.Roles.SingleAsync(row => row.Code == "SALES");
        var approval = await api.Db.Permissions.SingleAsync(row => row.Code == "APPROVAL_ACTION");
        await api.Db.RolePermissions.Where(row => row.RoleId == role.Id && row.PermissionId == approval.Id).ExecuteDeleteAsync();
        Assert.Empty((await api.CallAsync(HttpMethod.Get, "/api/business-assistant/context?filter=inbox", reviewer)).Items());
        Assert.Single((await api.CallAsync(HttpMethod.Get, "/api/business-assistant/context", reviewer)).Items());
    });

    [PostgresFact]
    public Task Complete_payment_code_selects_exact_document_while_partial_search_keeps_related_codes() => RunAsync(async (api, agent) =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var original = await PaymentLifecycleTests.CreateApprovedAsync(api, owner, reviewer, admin);
        var id = original.GetProperty("documentId").GetGuid();
        var code = original.GetProperty("documentCode").GetString()!;
        var cancel = await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/cancellations", owner,
            new { version = 4, reason = "Đề nghị hủy" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, cancel.Status);
        await PaymentApiTests.PublishAsync(api, admin, "PaymentCancellation");
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/payment-cancellations/{cancel.Str("id")}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, submitted.Status);
        var decision = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{submitted.Str("id")}/decisions", reviewer,
            new { stepId = submitted.Body.GetProperty("steps")[0].GetProperty("id").GetGuid(), action = "Reject",
                reason = "Giữ hiệu lực bảng", documentVersion = 2, instanceVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, decision.Status);
        var current = await api.CallAsync(HttpMethod.Get, $"/api/payments/{id}", owner);
        var adjustment = await api.CallAsync(HttpMethod.Post, $"/api/payments/{id}/adjustments", owner,
            new { version = current.Body.GetProperty("version").GetInt32(), reason = "Điều chỉnh thay cho hủy" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, adjustment.Status);
        var partial = await api.CallAsync(HttpMethod.Get, $"/api/business-assistant/context?search={code}", owner);
        Assert.Equal(3, partial.Items().Count);
        var result = await api.CallAsync(HttpMethod.Post, "/api/business-assistant/ask", owner, new { question = $"Trạng thái {code}?" });
        Assert.Equal(HttpStatusCode.OK, result.Status);
        Assert.Equal(id, Assert.Single(result.Body.GetProperty("sources").EnumerateArray()).GetProperty("documentId").GetGuid());
        var sent = System.Text.Json.JsonDocument.Parse(agent.Messages![1].Content).RootElement;
        Assert.Single(sent.GetProperty("items").EnumerateArray());
        Assert.DoesNotContain(adjustment.Str("code")!, agent.Messages[1].Content);
        Assert.DoesNotContain(cancel.Str("code")!, agent.Messages[1].Content);
    });

    private static Task RunAsync(Func<ApiHarness.ApiContext, FakeAgent, Task> run)
    {
        var agent = new FakeAgent();
        return ApiHarness.WithApiAsync(api => run(api, agent), services =>
        {
            services.AddSingleton<IAgentClient>(agent);
            services.AddSingleton(new SampleBillingState());
            services.AddScoped<IBillingSource, SampleBillingSource>();
        });
    }

    private sealed class FakeAgent : IAgentClient
    {
        public string Reply { get; set; } = "{\"intent\":\"status\",\"sourceIds\":[\"S1\"]}";
        public bool Fail { get; set; }
        public int Calls { get; private set; }
        public IReadOnlyList<AgentMessage>? Messages { get; private set; }
        public Task<string> ReplyAsync(IReadOnlyList<AgentMessage> messages, CancellationToken cancellationToken)
        {
            Calls++; Messages = messages;
            if (Fail) throw new AgentUnavailableException("Private provider error");
            return Task.FromResult(Reply);
        }
    }
}
