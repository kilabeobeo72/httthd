using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Signing;

public sealed record SigningTargetSnapshot(
    string DocumentType,
    Guid DocumentId,
    string DocumentCode,
    int DocumentVersion,
    string DocumentStatus,
    Guid OwnerAccountId,
    string? CustomerName,
    bool IsEligibleForSigning,
    string? IneligibleCode,
    string SummaryTitle,
    IReadOnlyList<string> SummaryLines,
    Guid? ContractId = null);

public sealed class SigningDocumentStore(
    AppDbContext db,
    IPermissionService permissions,
    AuditWriter audit)
{
    public async Task RequireActiveAccountAsync(Guid actor, CancellationToken ct)
    {
        var active = await db.UserAccounts.AsNoTracking()
            .AnyAsync(row => row.Id == actor && !row.IsLocked && !row.RequiresPasswordChange, ct);
        if (!active) throw new WorkflowException(403, "FORBIDDEN");
    }

    public async Task RequirePermissionAsync(Guid actor, string permission, CancellationToken ct)
    {
        await RequireActiveAccountAsync(actor, ct);
        if (!await permissions.HasPermissionAsync(actor, permission, ct))
            throw new WorkflowException(403, "FORBIDDEN");
    }

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(Guid actor, CancellationToken ct)
    {
        await RequireActiveAccountAsync(actor, ct);
        return await permissions.GetEffectivePermissionsAsync(actor, ct);
    }

    public async Task<bool> CanViewDocumentAsync(
        Guid actor,
        IReadOnlySet<string> perms,
        RecordScope scope,
        string documentType,
        Guid documentId,
        Guid ownerAccountId,
        bool isApprovedOrSigned,
        CancellationToken ct)
    {
        if (!perms.Contains(SigningDocumentTypes.ViewPermission(documentType)))
            return false;

        if (scope.ViewAll || ownerAccountId == actor)
            return true;

        // Authorized signers/issuers (ESIGN_REQUEST) can view approved/signed documents for signing & issuance.
        if (isApprovedOrSigned && perms.Contains("ESIGN_REQUEST"))
            return true;

        return await HasWorkflowAssignmentAsync(actor, documentType, documentId, ct);
    }

    private async Task<bool> HasWorkflowAssignmentAsync(Guid actor, string documentType, Guid documentId, CancellationToken ct)
    {
        if (documentType == SigningDocumentTypes.Contract)
        {
            return await db.ApprovalInstances.AsNoTracking().AnyAsync(instance =>
                instance.DocumentType == "Contract" &&
                instance.DocumentId == documentId &&
                instance.Steps.Any(step => step.Assignments.Any(a => a.AssigneeId == actor)), ct);
        }

        if (documentType == SigningDocumentTypes.ContractAddendum)
        {
            var contractId = await db.ContractChanges.AsNoTracking()
                .Where(c => c.Id == documentId)
                .Select(c => (Guid?)c.ContractId)
                .SingleOrDefaultAsync(ct);

            return await db.ApprovalInstances.AsNoTracking().AnyAsync(instance =>
                ((instance.DocumentType == "ContractAddendum" && instance.DocumentId == documentId) ||
                 (contractId.HasValue && instance.DocumentType == "Contract" && instance.DocumentId == contractId.Value)) &&
                instance.Steps.Any(step => step.Assignments.Any(a => a.AssigneeId == actor)), ct);
        }

        return await db.ApprovalInstances.AsNoTracking().AnyAsync(instance =>
            instance.DocumentType == documentType &&
            instance.DocumentId == documentId &&
            instance.Steps.Any(step => step.Assignments.Any(a => a.AssigneeId == actor)), ct);
    }

    /// <summary>
    /// Locks Customer (SHARE) -> Contract (UPDATE) -> sub-document (UPDATE) in canonical order
    /// to avoid cross-module deadlocks.
    /// </summary>
    public async Task<SigningTargetSnapshot> LockTargetAsync(string documentType, Guid documentId, CancellationToken ct)
    {
        if (!SigningDocumentTypes.Supported.Contains(documentType))
            throw WorkflowException.Invalid("documentType", "UNSUPPORTED_DOCUMENT_TYPE");

        return documentType switch
        {
            SigningDocumentTypes.Contract => await LockContractTargetAsync(documentId, ct),
            SigningDocumentTypes.ContractAddendum => await LockAddendumTargetAsync(documentId, ct),
            SigningDocumentTypes.PaymentStatement or SigningDocumentTypes.PaymentAdjustment =>
                await LockPaymentTargetAsync(documentType, documentId, ct),
            _ => throw WorkflowException.Invalid("documentType", "UNSUPPORTED_DOCUMENT_TYPE")
        };
    }

    public async Task<SigningTargetSnapshot?> TryReadTargetAsync(string documentType, Guid documentId, CancellationToken ct)
    {
        return documentType switch
        {
            SigningDocumentTypes.Contract => await ReadContractTargetAsync(documentId, ct),
            SigningDocumentTypes.ContractAddendum => await ReadAddendumTargetAsync(documentId, ct),
            SigningDocumentTypes.PaymentStatement or SigningDocumentTypes.PaymentAdjustment =>
                await ReadPaymentTargetAsync(documentType, documentId, ct),
            _ => null
        };
    }

    public async Task SyncPaymentSigningStatusAsync(string documentType, Guid documentId, string signingStatus, CancellationToken ct)
    {
        if (documentType is not (SigningDocumentTypes.PaymentStatement or SigningDocumentTypes.PaymentAdjustment))
            return;

        var payment = await db.PaymentStatements.SingleOrDefaultAsync(row => row.Id == documentId, ct);
        if (payment is null) return;
        payment.SigningStatus = signingStatus;
    }

    public async Task CancelOpenSessionsForDocumentAsync(
        string documentType,
        Guid documentId,
        Guid? actorId,
        string reason,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var open = await db.SigningSessions
            .FromSqlInterpolated($"""
                SELECT * FROM "SigningSessions"
                WHERE "DocumentType" = {documentType} AND "DocumentId" = {documentId}
                  AND "Status" IN ('WaitingToSend', 'Signing')
                FOR UPDATE
                """)
            .ToListAsync(ct);

        foreach (var session in open)
        {
            var before = SessionAuditSnapshot(session);
            session.Status = SigningStatus.Cancelled;
            session.CancelReason = reason;
            session.CompletedAtUtc = now;
            session.UpdatedAtUtc = now;
            session.Version++;

            await audit.WriteAsync(
                actorId,
                "SIGNING_CANCELLED",
                "SigningSession",
                session.Id,
                before,
                SessionAuditSnapshot(session),
                reason,
                ct,
                documentType: session.DocumentType,
                documentId: session.DocumentId,
                signingSessionId: session.Id);

            EmitSigningOutbox(db, "DocumentSigningCancelled", session, actorId, now);
        }

        if (open.Count > 0)
        {
            await SyncPaymentSigningStatusAsync(documentType, documentId, SigningStatus.Cancelled, ct);
        }
    }

    public static object SessionAuditSnapshot(SigningSession session) => new
    {
        session.Id,
        session.Code,
        session.DocumentType,
        session.DocumentId,
        session.DocumentCode,
        session.DocumentVersion,
        session.Status,
        session.ProviderCode,
        session.ExternalTransactionId,
        session.AttemptCount,
        session.FailureReason,
        session.CancelReason,
        session.Version
    };

    public static void EmitSigningOutbox(
        AppDbContext db,
        string eventType,
        SigningSession session,
        Guid? actorId,
        DateTimeOffset now)
    {
        var eventId = Guid.NewGuid();
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = eventId,
            EventType = eventType,
            DocumentType = session.DocumentType,
            DocumentId = session.DocumentId,
            DocumentVersion = session.DocumentVersion,
            OccurredAtUtc = now,
            NextAttemptAtUtc = now,
            PayloadJson = WorkflowJson.Serialize(new
            {
                eventId,
                schemaVersion = 1,
                eventType,
                occurredAtUtc = now,
                documentType = session.DocumentType,
                documentId = session.DocumentId,
                documentCode = session.DocumentCode,
                documentVersion = session.DocumentVersion,
                actorId,
                ownerAccountId = session.OwnerAccountId,
                signingSessionId = session.Id,
                signingSessionCode = session.Code,
                externalTransactionId = session.ExternalTransactionId,
                status = session.Status
            })
        });
    }

    private async Task<SigningTargetSnapshot> LockContractTargetAsync(Guid id, CancellationToken ct)
    {
        var customerId = await db.Contracts.AsNoTracking()
            .Where(row => row.Id == id)
            .Select(row => (Guid?)row.CustomerId)
            .SingleOrDefaultAsync(ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");

        var customer = await db.Customers
            .FromSqlInterpolated($"SELECT * FROM \"Customers\" WHERE \"Id\" = {customerId} FOR SHARE")
            .AsNoTracking()
            .SingleAsync(ct);

        var contract = await db.Contracts
            .FromSqlInterpolated($"SELECT * FROM \"Contracts\" WHERE \"Id\" = {id} FOR UPDATE")
            .AsNoTracking()
            .SingleAsync(ct);

        return await BuildContractSnapshotAsync(contract, customer, ct);
    }

    private async Task<SigningTargetSnapshot?> ReadContractTargetAsync(Guid id, CancellationToken ct)
    {
        var contract = await db.Contracts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct);
        if (contract is null) return null;
        var customer = await db.Customers.AsNoTracking().SingleAsync(row => row.Id == contract.CustomerId, ct);
        return await BuildContractSnapshotAsync(contract, customer, ct);
    }

    private async Task<SigningTargetSnapshot> BuildContractSnapshotAsync(Contract contract, Customer customer, CancellationToken ct)
    {
        var hasOpenCancel = await db.ContractChanges.AsNoTracking().AnyAsync(c =>
            c.ContractId == contract.Id &&
            c.DocumentType == ContractChange.Cancellation &&
            (c.Status == ContractStatus.Submitted || c.Status == ContractStatus.Approved), ct);

        var eligible = contract.Status is ContractStatus.Approved or ContractStatus.Active
            && customer.Status == CustomerStatus.Active
            && !hasOpenCancel;

        string? ineligibleCode = null;
        if (contract.Status is not (ContractStatus.Approved or ContractStatus.Active))
            ineligibleCode = "DOCUMENT_NOT_APPROVED";
        else if (customer.Status != CustomerStatus.Active)
            ineligibleCode = "CUSTOMER_SUSPENDED";
        else if (hasOpenCancel)
            ineligibleCode = "CONTRACT_CANCELLATION_PENDING";

        var lines = new List<string>
        {
            $"Document Type: Contract",
            $"Contract Code: {contract.Code} (v{contract.Version})",
            $"Customer: {customer.Name} ({customer.Code})",
            $"Term: {contract.StartDate:yyyy-MM-dd} to {contract.EndDate:yyyy-MM-dd}",
            $"Value: {contract.Value} {contract.CurrencyCode} ({contract.PaymentPeriods} periods)",
            $"Status: {contract.Status}",
            $"Payment Terms: {Truncate(contract.PaymentTerms, 90)}",
            $"Service Terms: {Truncate(contract.ServiceTerms, 90)}"
        };

        return new SigningTargetSnapshot(
            SigningDocumentTypes.Contract,
            contract.Id,
            contract.Code,
            contract.Version,
            contract.Status,
            contract.OwnerAccountId,
            customer.Name,
            eligible,
            ineligibleCode,
            $"Hop dong {contract.Code}",
            lines,
            contract.Id);
    }

    private async Task<SigningTargetSnapshot> LockAddendumTargetAsync(Guid id, CancellationToken ct)
    {
        var contractId = await db.ContractChanges.AsNoTracking()
            .Where(row => row.Id == id && row.DocumentType == ContractChange.Addendum)
            .Select(row => (Guid?)row.ContractId)
            .SingleOrDefaultAsync(ct)
            ?? throw new WorkflowException(404, "CONTRACT_CHANGE_NOT_FOUND");

        var customerId = await db.Contracts.AsNoTracking()
            .Where(row => row.Id == contractId)
            .Select(row => row.CustomerId)
            .SingleAsync(ct);

        var customer = await db.Customers
            .FromSqlInterpolated($"SELECT * FROM \"Customers\" WHERE \"Id\" = {customerId} FOR SHARE")
            .AsNoTracking()
            .SingleAsync(ct);

        var contract = await db.Contracts
            .FromSqlInterpolated($"SELECT * FROM \"Contracts\" WHERE \"Id\" = {contractId} FOR UPDATE")
            .AsNoTracking()
            .SingleAsync(ct);

        var change = await db.ContractChanges
            .FromSqlInterpolated($"SELECT * FROM \"ContractChanges\" WHERE \"Id\" = {id} FOR UPDATE")
            .AsNoTracking()
            .SingleAsync(ct);

        return BuildAddendumSnapshot(change, contract, customer);
    }

    private async Task<SigningTargetSnapshot?> ReadAddendumTargetAsync(Guid id, CancellationToken ct)
    {
        var change = await db.ContractChanges.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == id && row.DocumentType == ContractChange.Addendum, ct);
        if (change is null) return null;
        var contract = await db.Contracts.AsNoTracking().SingleAsync(row => row.Id == change.ContractId, ct);
        var customer = await db.Customers.AsNoTracking().SingleAsync(row => row.Id == contract.CustomerId, ct);
        return BuildAddendumSnapshot(change, contract, customer);
    }

    private static SigningTargetSnapshot BuildAddendumSnapshot(ContractChange change, Contract contract, Customer customer)
    {
        var eligible = change.Status == ContractStatus.Approved
            && customer.Status == CustomerStatus.Active
            && contract.Status != ContractStatus.Cancelled;

        string? ineligibleCode = null;
        if (change.Status != ContractStatus.Approved) ineligibleCode = "DOCUMENT_NOT_APPROVED";
        else if (customer.Status != CustomerStatus.Active) ineligibleCode = "CUSTOMER_SUSPENDED";
        else if (contract.Status == ContractStatus.Cancelled) ineligibleCode = "CONTRACT_CHANGE_PARENT_INELIGIBLE";

        var lines = new List<string>
        {
            $"Document Type: Contract Addendum",
            $"Addendum Code: {change.Code} (v{change.Version})",
            $"Parent Contract: {contract.Code}",
            $"Customer: {customer.Name}",
            $"Requested Date: {change.RequestedDate:yyyy-MM-dd}",
            $"Effective Date: {(change.EffectiveDate?.ToString("yyyy-MM-dd") ?? "-")}",
            $"Status: {change.Status}",
            $"Reason: {Truncate(change.Reason ?? "-", 90)}"
        };

        return new SigningTargetSnapshot(
            SigningDocumentTypes.ContractAddendum,
            change.Id,
            change.Code,
            change.Version,
            change.Status,
            change.OwnerAccountId,
            customer.Name,
            eligible,
            ineligibleCode,
            $"Phu luc {change.Code}",
            lines,
            contract.Id);
    }

    private async Task<SigningTargetSnapshot> LockPaymentTargetAsync(string documentType, Guid id, CancellationToken ct)
    {
        var known = await db.PaymentStatements.AsNoTracking()
            .Where(row => row.Id == id)
            .Select(row => new { row.ContractId, row.OriginalId, row.Kind })
            .SingleOrDefaultAsync(ct)
            ?? throw new WorkflowException(404, "PAYMENT_NOT_FOUND");

        var expected = known.Kind == "Original"
            ? SigningDocumentTypes.PaymentStatement
            : SigningDocumentTypes.PaymentAdjustment;
        if (expected != documentType)
            throw new WorkflowException(404, "PAYMENT_NOT_FOUND");

        var customerId = await db.Contracts.AsNoTracking()
            .Where(row => row.Id == known.ContractId)
            .Select(row => row.CustomerId)
            .SingleAsync(ct);

        var customer = await db.Customers
            .FromSqlInterpolated($"SELECT * FROM \"Customers\" WHERE \"Id\" = {customerId} FOR SHARE")
            .AsNoTracking()
            .SingleAsync(ct);

        var contract = await db.Contracts
            .FromSqlInterpolated($"SELECT * FROM \"Contracts\" WHERE \"Id\" = {known.ContractId} FOR UPDATE")
            .AsNoTracking()
            .SingleAsync(ct);

        if (known.OriginalId is { } originalId)
        {
            await db.PaymentStatements
                .FromSqlInterpolated($"SELECT * FROM \"PaymentStatements\" WHERE \"Id\" = {originalId} FOR UPDATE")
                .AsNoTracking()
                .SingleAsync(ct);
        }

        var payment = await db.PaymentStatements
            .FromSqlInterpolated($"SELECT * FROM \"PaymentStatements\" WHERE \"Id\" = {id} FOR UPDATE")
            .AsNoTracking()
            .SingleAsync(ct);

        return BuildPaymentSnapshot(payment, contract, customer);
    }

    private async Task<SigningTargetSnapshot?> ReadPaymentTargetAsync(string documentType, Guid id, CancellationToken ct)
    {
        var payment = await db.PaymentStatements.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct);
        if (payment is null) return null;
        var expected = payment.Kind == "Original"
            ? SigningDocumentTypes.PaymentStatement
            : SigningDocumentTypes.PaymentAdjustment;
        if (expected != documentType) return null;

        var contract = await db.Contracts.AsNoTracking().SingleAsync(row => row.Id == payment.ContractId, ct);
        var customer = await db.Customers.AsNoTracking().SingleAsync(row => row.Id == contract.CustomerId, ct);
        return BuildPaymentSnapshot(payment, contract, customer);
    }

    private static SigningTargetSnapshot BuildPaymentSnapshot(PaymentStatement payment, Contract contract, Customer customer)
    {
        var expectedType = payment.Kind == "Original"
            ? SigningDocumentTypes.PaymentStatement
            : SigningDocumentTypes.PaymentAdjustment;

        var eligible = payment.Status == "Approved"
            && payment.ReplacedById is null
            && payment.OpenChangeId is null;

        string? ineligibleCode = null;
        if (payment.Status != "Approved") ineligibleCode = "DOCUMENT_NOT_APPROVED";
        else if (payment.ReplacedById is not null) ineligibleCode = "PAYMENT_SUPERSEDED";
        else if (payment.OpenChangeId is not null) ineligibleCode = "PAYMENT_CHANGE_IN_PROGRESS";

        var lines = new List<string>
        {
            $"Document Type: {expectedType}",
            $"Payment Code: {payment.Code} (v{payment.Version})",
            $"Contract: {contract.Code} | Customer: {customer.Name}",
            $"Period: {payment.PeriodStart:yyyy-MM-dd} to {payment.PeriodEnd:yyyy-MM-dd}",
            $"Net: {PaymentCalculator.Text(payment.Net)} {payment.CurrencyCode}",
            $"Tax: {PaymentCalculator.Text(payment.Tax)} {payment.CurrencyCode}",
            $"Total: {PaymentCalculator.Text(payment.Total)} {payment.CurrencyCode}",
            $"Status: {payment.Status}"
        };

        return new SigningTargetSnapshot(
            expectedType,
            payment.Id,
            payment.Code,
            payment.Version,
            payment.Status,
            payment.OwnerAccountId,
            customer.Name,
            eligible,
            ineligibleCode,
            $"Bang thanh toan {payment.Code}",
            lines,
            contract.Id);
    }

    private static string Truncate(string text, int max) =>
        text.Length <= max ? text : text[..(max - 3)] + "...";
}
