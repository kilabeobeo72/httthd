using HTTTHD.Api.Common;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Workflow;
using HTTTHD.Tests.Customers;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Workflow;

public sealed class WorkflowDocumentHandlerTests
{
    [PostgresFact]
    public Task Existing_contract_command_payload_retries_after_document_handler_registration() => ApiHarness.WithApiAsync(async api =>
    {
        var ownerCookie = await api.LoginAsync("sales1");
        await WorkflowApiTests.PublishAsync(api, await api.LoginAsync("admin"));
        var documentId = Guid.Parse(await WorkflowApiTests.ContractAsync(api, ownerCookie));
        var key = Guid.NewGuid();
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{documentId}/submit", ownerCookie,
            new { documentVersion = 1 }, idempotencyKey: key.ToString());
        Assert.Equal(System.Net.HttpStatusCode.OK, submitted.Status);
        var legacyRequest = "{\"operation\":\"submit\",\"documentId\":\"" + documentId + "\",\"input\":{\"documentVersion\":1}}";
        var legacyResponse = submitted.Body.GetRawText();
        await api.Db.WorkflowCommands.Where(row => row.Key == key).ExecuteUpdateAsync(set => set
            .SetProperty(row => row.RequestJson, legacyRequest).SetProperty(row => row.ResponseJson, legacyResponse));
        var actor = await api.Db.UserAccounts.Where(row => row.UserName == "sales1").Select(row => row.Id).SingleAsync();
        await using var db = WorkflowOutboxTests.Context(api.Db);
        var result = await WorkflowConcurrencyTests.Service(db).SubmitAsync(actor, "Contract", documentId, key, new(1), default);
        Assert.Equal(submitted.Body.GetProperty("id").GetGuid(), result.Id);
        Assert.Equal(1, await api.Db.ApprovalInstances.CountAsync());
    });

    [PostgresFact]
    public Task Registered_document_type_uses_its_permissions_and_transitions_through_the_shared_engine() =>
        ApiHarness.WithApiAsync(async api =>
        {
            var cookie = await api.LoginAsync("sales1");
            var documentId = Guid.Parse(await WorkflowApiTests.ContractAsync(api, cookie));
            var actor = await api.Db.UserAccounts.SingleAsync(row => row.UserName == "sales1");
            var admin = await api.Db.UserAccounts.SingleAsync(row => row.IsBootstrapAdmin);
            var accounting = await api.Db.Roles.SingleAsync(row => row.Code == "ACCOUNTING");
            var sales = await api.Db.Roles.SingleAsync(row => row.Code == "SALES");
            api.Db.UserRoles.Add(new UserRole { UserAccountId = actor.Id, RoleId = accounting.Id });
            await api.Db.SaveChangesAsync();
            var contractView = await api.Db.Permissions.Where(row => row.Code == "CONTRACT_VIEW").Select(row => row.Id).SingleAsync();
            await api.Db.RolePermissions.Where(row => row.PermissionId == contractView &&
                (row.RoleId == sales.Id || row.RoleId == accounting.Id)).ExecuteDeleteAsync();

            await using var db = WorkflowOutboxTests.Context(api.Db);
            var permissions = new PermissionService(db);
            var audit = new AuditWriter(db, TimeProvider.System);
            var contract = new ContractWorkflowDocument(db, new RecordScopeService(db));
            var registry = new WorkflowDocumentRegistry([contract, new PaymentTestDocumentHandler(contract)]);
            var configuration = new WorkflowConfigurationService(db, permissions, audit, TimeProvider.System, registry);
            var type = await configuration.SaveTypeAsync(admin.Id, null,
                new DocumentTypeInput("PaymentStatement", "Bảng thanh toán", true, null), default);
            Assert.True(type.IsSupported);
            var definition = await configuration.SaveAsync(admin.Id, null,
                new DefinitionInput("PaymentStatement", "Duyệt thanh toán", [new(1, "Kiểm tra", sales.Id, actor.Id)], null), default);
            await configuration.PublishAsync(admin.Id, definition.Id, definition.RowVersion, default);

            var service = new WorkflowService(db, registry, configuration, permissions, audit, TimeProvider.System);
            var submitted = await service.SubmitAsync(actor.Id, "PaymentStatement", documentId, Guid.NewGuid(), new(1), default);
            Assert.Equal("PaymentStatement", submitted.DocumentType);
            Assert.Single((await service.InboxAsync(actor.Id, 1, 20, default)).Items);
            var approved = await service.DecideAsync(actor.Id, submitted.Id, Guid.NewGuid(),
                new(submitted.Steps[0].Id, "Approve", null, submitted.DocumentVersion, submitted.Version), default);
            Assert.Equal("Approved", approved.Status);
            Assert.Equal("Approved", await api.Db.Contracts.AsNoTracking().Where(row => row.Id == documentId)
                .Select(row => row.Status).SingleAsync());
            var history = await service.HistoryAsync(actor.Id, "PaymentStatement", documentId, default);
            Assert.Single(history);
            Assert.Equal("PaymentStatement", (await api.Db.AuditRecords.AsNoTracking()
                .SingleAsync(row => row.Action == "APPROVAL_APPROVE")).TargetType);
        });

    // A test adapter persists to the existing fixture contract table. Production F6 supplies its own store.
    private sealed class PaymentTestDocumentHandler(ContractWorkflowDocument contract) : IWorkflowDocumentHandler
    {
        public string DocumentType => "PaymentStatement";
        public string ViewPermission => "PAYMENT_VIEW";
        public string SubmitPermission => "PAYMENT_SUBMIT";
        public string ErrorPrefix => "PAYMENT";
        public Task<WorkflowDocument> VisibleAsync(Guid actor, Guid id, CancellationToken ct) => contract.VisibleAsync(actor, id, ct);
        public Task<WorkflowDocument> LockAsync(Guid id, CancellationToken ct) => contract.LockAsync(id, ct);
        public Task<string> SnapshotAsync(WorkflowDocument document, CancellationToken ct) => contract.SnapshotAsync(document, ct);
        public Task<WorkflowDocument> TransitionAsync(Guid id, string status, DateTimeOffset now, CancellationToken ct) =>
            contract.TransitionAsync(id, status, now, ct);
    }
}
