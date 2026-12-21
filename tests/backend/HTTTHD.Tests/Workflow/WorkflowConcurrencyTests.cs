using HTTTHD.Api.Common;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;
using HTTTHD.Tests.Customers;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Workflow;

public sealed class WorkflowConcurrencyTests
{
    [PostgresFact]
    public Task Simultaneous_retries_submit_once_and_competing_approvals_commit_once() => ApiHarness.WithApiAsync(async api =>
    {
        var ownerCookie = await api.LoginAsync("sales1");
        await WorkflowApiTests.PublishAsync(api, await api.LoginAsync("admin"));
        var documentId = Guid.Parse(await WorkflowApiTests.ContractAsync(api, ownerCookie));
        var owner = (await api.Db.UserAccounts.SingleAsync(row => row.UserName == "sales1")).Id;
        var reviewer = (await api.Db.UserAccounts.SingleAsync(row => row.UserName == "sales2")).Id;
        await using var first = WorkflowOutboxTests.Context(api.Db);
        await using var second = WorkflowOutboxTests.Context(api.Db);
        var key = Guid.NewGuid();
        var submissions = await Task.WhenAll(Service(first).SubmitAsync(owner, documentId, key, new(1), default),
            Service(second).SubmitAsync(owner, documentId, key, new(1), default));
        Assert.Equal(submissions[0].Id, submissions[1].Id);
        Assert.Equal(1, await api.Db.ApprovalInstances.CountAsync());
        Assert.Equal(2, await api.Db.OutboxMessages.CountAsync());
        var instance = submissions[0];
        var input = new DecisionInput(instance.Steps[0].Id, "Approve", null, 2, 1);
        await using var third = WorkflowOutboxTests.Context(api.Db);
        await using var fourth = WorkflowOutboxTests.Context(api.Db);
        async Task<bool> Approve(AppDbContext db)
        {
            try { await Service(db).DecideAsync(reviewer, instance.Id, Guid.NewGuid(), input, default); return true; }
            catch (WorkflowException error) when (error.Status == 409) { return false; }
        }
        Assert.Single(await Task.WhenAll(Approve(third), Approve(fourth)), success => success);
        Assert.Equal(1, await api.Db.ApprovalDecisions.CountAsync());
        Assert.Equal(1, await api.Db.OutboxMessages.CountAsync(row => row.EventType == "DocumentApproved"));
        Assert.Equal(1, await api.Db.AuditRecords.CountAsync(row => row.Action == "APPROVAL_APPROVE"));
    });

    [PostgresFact]
    public Task Unavailable_assignee_rolls_back_submission_without_audit_or_events() => ApiHarness.WithApiAsync(async api =>
    {
        var ownerCookie = await api.LoginAsync("sales1");
        await WorkflowApiTests.PublishAsync(api, await api.LoginAsync("admin"));
        var id = Guid.Parse(await WorkflowApiTests.ContractAsync(api, ownerCookie));
        var owner = (await api.Db.UserAccounts.SingleAsync(row => row.UserName == "sales1")).Id;
        await api.Db.UserAccounts.Where(row => row.UserName == "sales2").ExecuteUpdateAsync(set => set.SetProperty(row => row.IsLocked, true));
        await using var db = WorkflowOutboxTests.Context(api.Db);
        var error = await Assert.ThrowsAsync<WorkflowException>(() => Service(db).SubmitAsync(owner, id, Guid.NewGuid(), new(1), default));
        Assert.Equal("ASSIGNEE_UNAVAILABLE", error.Code);
        Assert.Empty(await api.Db.ApprovalInstances.ToListAsync());
        Assert.Empty(await api.Db.WorkflowCommands.ToListAsync());
        Assert.Empty(await api.Db.OutboxMessages.ToListAsync());
        Assert.Equal("Draft", await api.Db.Contracts.AsNoTracking().Where(row => row.Id == id).Select(row => row.Status).SingleAsync());
        Assert.Equal(0, await api.Db.AuditRecords.CountAsync(row => row.Action == "DOCUMENT_SUBMIT"));
    });

    internal static WorkflowService Service(AppDbContext db)
    {
        var permissions = new PermissionService(db);
        var audit = new AuditWriter(db, TimeProvider.System);
        var documents = new WorkflowDocumentRegistry([new ContractWorkflowDocument(db, new RecordScopeService(db))]);
        return new WorkflowService(db, documents,
            new WorkflowConfigurationService(db, permissions, audit, TimeProvider.System, documents), permissions, audit, TimeProvider.System);
    }
}
