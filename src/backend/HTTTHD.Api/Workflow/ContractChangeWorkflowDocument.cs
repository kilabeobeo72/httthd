// Gói A, mục 3 và 6–10: F1 khóa hợp đồng trước hồ sơ con và commit lịch sử cùng quyết định.
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;

namespace HTTTHD.Api.Workflow;

public sealed class ContractChangeWorkflowDocument(string documentType, AppDbContext db, ContractChangeService changes,
    AuditWriter audit, TimeProvider clock) : IWorkflowDocumentHandler
{
    public string DocumentType => documentType;
    public string ViewPermission => "CONTRACT_VIEW";
    public string SubmitPermission => ContractChangeService.Permission(documentType);
    public string ErrorPrefix => "CONTRACT_CHANGE";
    public string? RequiredAssigneeRole => documentType == ContractChange.Cancellation ? "BOD" : null;

    public async Task<WorkflowDocument> VisibleAsync(Guid actor, Guid id, CancellationToken ct) =>
        ToDocument(await changes.VisibleAsync(actor, documentType, id, ct));

    public async Task<WorkflowDocument> LockAsync(Guid id, CancellationToken ct) =>
        ToDocument((await changes.LockAsync(documentType, id, ct)).Change);

    public async Task<string> SnapshotAsync(WorkflowDocument document, CancellationToken ct)
    {
        var row = db.ContractChanges.Local.Single(change => change.Id == document.Id);
        var parent = db.Contracts.Local.Single(contract => contract.Id == row.ContractId);
        await changes.ValidateAsync(row, parent, clock.GetUtcNow(), false, ct);
        return WorkflowJson.Serialize(ContractChangeService.ToItem(row, parent, false));
    }

    public async Task<WorkflowDocument> TransitionAsync(Guid id, string status, Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        var row = db.ContractChanges.Local.Single(change => change.Id == id);
        var parent = db.Contracts.Local.Single(contract => contract.Id == row.ContractId);
        if (status == ContractStatus.Approved)
        {
            var before = ContractChangeService.ToItem(row, parent, false);
            row.EffectiveDate = await changes.ValidateAsync(row, parent, now, true, ct);
            parent.Version++;
            parent.UpdatedAtUtc = now;
            row.Status = status;
            row.Version++;
            row.UpdatedAtUtc = now;
            await audit.WriteAsync(actor, documentType == ContractChange.Addendum ? "CONTRACT_ADDENDUM_APPROVED" :
                "CONTRACT_CANCELLATION_SCHEDULED", "Contract", parent.Id, before,
                ContractChangeService.ToItem(row, parent, false), row.Reason, ct, documentType, row.Id);
            return ToDocument(row);
        }
        row.Status = status;
        row.Version++;
        row.UpdatedAtUtc = now;
        return ToDocument(row);
    }

    private static WorkflowDocument ToDocument(ContractChange row) =>
        new(row.Id, row.Code, row.OwnerAccountId, row.Status, row.Version);
}
