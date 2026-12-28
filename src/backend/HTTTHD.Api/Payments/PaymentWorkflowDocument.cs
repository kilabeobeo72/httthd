using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Signing;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Payments;

public sealed class PaymentWorkflowDocument(string documentType, AppDbContext db, PaymentDocumentStore store, AuditWriter audit)
    : IWorkflowDocumentHandler
{
    public string DocumentType => documentType;
    public string ViewPermission => "PAYMENT_VIEW";
    public string SubmitPermission => "PAYMENT_SUBMIT";
    public string ErrorPrefix => "PAYMENT";

    public async Task<WorkflowDocument> VisibleAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var row = await store.VisibleAsync(actor, id, ct);
        CheckType(row);
        return ToDocument(row);
    }

    public async Task<WorkflowDocument> LockAsync(Guid id, CancellationToken ct)
    {
        var row = await store.LockAsync(id, ct);
        CheckType(row);
        return ToDocument(row);
    }

    public async Task<string> SnapshotAsync(WorkflowDocument document, CancellationToken ct)
    {
        var row = await db.PaymentStatements.Include(item => item.Lines).SingleAsync(item => item.Id == document.Id, ct);
        PaymentDocumentStore.RequireFinanciallyValid(row);
        if (row.ReconciledVersion != row.Version) throw WorkflowException.Conflict("PAYMENT_NOT_RECONCILED");
        if (row.OriginalId is { } originalId)
        {
            var original = await db.PaymentStatements.SingleAsync(item => item.Id == originalId, ct);
            RequirePendingChange(original, row.Id);
        }
        return WorkflowJson.Serialize(await store.ToItemAsync(row, ct));
    }

    public async Task<WorkflowDocument> TransitionAsync(Guid id, string status, Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        var row = await db.PaymentStatements.SingleAsync(item => item.Id == id, ct);
        if (row.OriginalId is { } originalId && status is "Approved" or "Rejected")
        {
            var original = await db.PaymentStatements.SingleAsync(item => item.Id == originalId, ct);
            RequirePendingChange(original, row.Id);
            var before = ChangeSnapshot(original);
            original.OpenChangeId = null;
            if (status == "Approved") original.ReplacedById = row.Id;
            original.Version++;
            original.UpdatedAtUtc = now;
            await audit.WriteAsync(actor, status == "Approved" ? "PAYMENT_REPLACED" : "PAYMENT_CHANGE_CLOSED",
                "PaymentStatement", original.Id, before, ChangeSnapshot(original), row.Reason, ct,
                "PaymentStatement", original.Id);
            if (status == "Approved") EmitChange(db, "PaymentReplaced", original, row.Id, actor, now);
        }
        row.Status = status;
        row.Version++;
        row.UpdatedAtUtc = now;
        return ToDocument(row);
    }

    private void CheckType(PaymentStatement row)
    {
        var expected = row.Kind == "Original" ? "PaymentStatement" : "PaymentAdjustment";
        if (expected != DocumentType) throw new WorkflowException(404, "PAYMENT_NOT_FOUND");
    }

    internal static void RequirePendingChange(PaymentStatement original, Guid changeId)
    {
        if (original.Status != "Approved" || original.ReplacedById is not null || original.OpenChangeId != changeId)
            throw WorkflowException.Conflict("PAYMENT_CHANGE_STALE");
    }

    internal static object ChangeSnapshot(PaymentStatement row) =>
        new { row.Id, row.Status, row.Version, row.OpenChangeId, row.ReplacedById };

    internal static void EmitChange(AppDbContext db, string eventType, PaymentStatement payment, Guid changeId, Guid actor, DateTimeOffset now)
    {
        var eventId = Guid.NewGuid();
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = eventId, EventType = eventType, DocumentType = "PaymentStatement", DocumentId = payment.Id,
            DocumentVersion = payment.Version, OccurredAtUtc = now, NextAttemptAtUtc = now,
            PayloadJson = WorkflowJson.Serialize(new { eventId, schemaVersion = 1, eventType, occurredAtUtc = now,
                documentType = "PaymentStatement", documentId = payment.Id, documentCode = payment.Code,
                documentVersion = payment.Version, changeId, actorId = actor, payment.Status })
        });
    }

    private static WorkflowDocument ToDocument(PaymentStatement row) => new(row.Id, row.Code, row.OwnerAccountId, row.Status, row.Version);
}

public sealed class PaymentCancellationWorkflowDocument(
    AppDbContext db,
    PaymentDocumentStore store,
    AuditWriter audit,
    SigningDocumentStore? signing = null) : IWorkflowDocumentHandler
{
    public string DocumentType => "PaymentCancellation";
    public string ViewPermission => "PAYMENT_VIEW";
    public string SubmitPermission => "PAYMENT_SUBMIT";
    public string ErrorPrefix => "PAYMENT_CANCELLATION";

    public async Task<WorkflowDocument> VisibleAsync(Guid actor, Guid id, CancellationToken ct) =>
        ToDocument(await store.VisibleCancellationAsync(actor, id, ct));

    public async Task<WorkflowDocument> LockAsync(Guid id, CancellationToken ct) =>
        ToDocument(await store.LockCancellationAsync(id, ct));

    public async Task<string> SnapshotAsync(WorkflowDocument document, CancellationToken ct)
    {
        var request = await db.PaymentCancellationRequests.SingleAsync(row => row.Id == document.Id, ct);
        var original = await db.PaymentStatements.Include(row => row.Lines).SingleAsync(row => row.Id == request.OriginalPaymentId, ct);
        PaymentWorkflowDocument.RequirePendingChange(original, request.Id);
        PaymentService.Reason(request.Reason);
        return WorkflowJson.Serialize(new { request = PaymentDocumentStore.ToCancellationItem(request), original = await store.ToItemAsync(original, ct) });
    }

    public async Task<WorkflowDocument> TransitionAsync(Guid id, string status, Guid actor, DateTimeOffset now, CancellationToken ct)
    {
        var request = await db.PaymentCancellationRequests.SingleAsync(row => row.Id == id, ct);
        if (status is "Approved" or "Rejected")
        {
            var original = await db.PaymentStatements.SingleAsync(row => row.Id == request.OriginalPaymentId, ct);
            PaymentWorkflowDocument.RequirePendingChange(original, request.Id);
            var before = PaymentWorkflowDocument.ChangeSnapshot(original);
            original.OpenChangeId = null;
            if (status == "Approved")
            {
                original.Status = "Cancelled";
                var originalDocType = original.Kind == "Original"
                    ? SigningDocumentTypes.PaymentStatement
                    : SigningDocumentTypes.PaymentAdjustment;
                if (signing is not null)
                {
                    await signing.CancelOpenSessionsForDocumentAsync(originalDocType, original.Id, actor, request.Reason, now, ct);
                }
            }
            original.Version++;
            original.UpdatedAtUtc = now;
            await audit.WriteAsync(actor, status == "Approved" ? "PAYMENT_CANCELLED" : "PAYMENT_CHANGE_CLOSED",
                "PaymentStatement", original.Id, before, PaymentWorkflowDocument.ChangeSnapshot(original), request.Reason, ct,
                "PaymentStatement", original.Id);
            if (status == "Approved") PaymentWorkflowDocument.EmitChange(db, "PaymentCancelled", original, request.Id, actor, now);
        }
        request.Status = status;
        request.Version++;
        request.UpdatedAtUtc = now;
        return ToDocument(request);
    }

    private static WorkflowDocument ToDocument(PaymentCancellationRequest row) => new(row.Id, row.Code, row.OwnerAccountId, row.Status, row.Version);
}
