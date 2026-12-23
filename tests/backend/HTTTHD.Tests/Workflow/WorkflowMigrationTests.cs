using HTTTHD.Tests.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace HTTTHD.Tests.Workflow;

public sealed class WorkflowMigrationTests
{
    [PostgresFact]
    public Task Payment_upgrade_and_downgrade_preserve_preconfigured_document_types() => ApiHarness.WithApiAsync(async api =>
    {
        var migrator = api.Db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261221104954_ApprovalWorkflow");
        await api.Db.WorkflowDocumentTypes.Where(row => row.Code.StartsWith("Payment")).ExecuteDeleteAsync();
        api.Db.WorkflowDocumentTypes.AddRange(
            new() { Code = "PaymentStatement", Name = "BTT nội bộ", IsEnabled = false, Version = 7 },
            new() { Code = "PaymentCancellation", Name = "Quy trình hủy nội bộ", IsEnabled = true, Version = 3 });
        await api.Db.SaveChangesAsync();
        await migrator.MigrateAsync();
        var restored = await api.Db.WorkflowDocumentTypes.AsNoTracking().SingleAsync(row => row.Code == "PaymentStatement");
        Assert.Equal("BTT nội bộ", restored.Name);
        Assert.False(restored.IsEnabled);
        Assert.Equal(7, restored.Version);
        Assert.Equal("Quy trình hủy nội bộ", (await api.Db.WorkflowDocumentTypes.AsNoTracking().SingleAsync(row => row.Code == "PaymentCancellation")).Name);
        Assert.True(await api.Db.WorkflowDocumentTypes.AnyAsync(row => row.Code == "PaymentAdjustment"));
        await migrator.MigrateAsync("20261221104954_ApprovalWorkflow");
        restored = await api.Db.WorkflowDocumentTypes.AsNoTracking().SingleAsync(row => row.Code == "PaymentStatement");
        Assert.Equal("BTT nội bộ", restored.Name);
        Assert.False(restored.IsEnabled);
        Assert.Equal(7, restored.Version);
    });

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
        Assert.True(await api.Db.WorkflowDocumentTypes.AnyAsync(row => row.Code == "Contract"));
    });
}
