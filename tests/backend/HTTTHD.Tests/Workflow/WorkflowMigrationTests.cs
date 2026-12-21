using HTTTHD.Tests.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HTTTHD.Tests.Workflow;

public sealed class WorkflowMigrationTests
{
    [PostgresFact]
    public Task Upgrading_a_pre_workflow_database_preserves_contract_and_audit_data() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var id = Guid.Parse(await WorkflowApiTests.ContractAsync(api, owner));
        var original = await api.Db.Contracts.AsNoTracking().SingleAsync(row => row.Id == id);
        var audit = await api.Db.AuditRecords.AsNoTracking().SingleAsync(row => row.Action == "CONTRACT_CREATE");
        // WithApiAsync owns a disposable database. Reproduce an existing US03 schema with its data.
        var migrator = api.Db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261203060000_AddContractAttachments");
        await migrator.MigrateAsync();
        var restored = await api.Db.Contracts.AsNoTracking().SingleAsync(row => row.Id == id);
        Assert.Equal(original.Code, restored.Code);
        Assert.Equal(original.OwnerAccountId, restored.OwnerAccountId);
        Assert.Equal(original.Value, restored.Value);
        Assert.Equal("Draft", restored.Status);
        var restoredAudit = await api.Db.AuditRecords.AsNoTracking().SingleAsync(row => row.Id == audit.Id);
        Assert.Equal(audit.AfterJson, restoredAudit.AfterJson);
        Assert.Null(restoredAudit.ActorDisplayName);
        Assert.Null(restoredAudit.WorkflowInstanceId);
        Assert.Equal("Contract", (await api.Db.WorkflowDocumentTypes.SingleAsync()).Code);
    });
}
