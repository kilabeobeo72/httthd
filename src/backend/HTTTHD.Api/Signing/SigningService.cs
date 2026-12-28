using System.Text.RegularExpressions;
using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Signing;

public sealed partial class SigningService(
    AppDbContext db,
    SigningDocumentStore store,
    RecordScopeService scopes,
    CodeSequenceService sequences,
    IContractFileStore fileStore,
    IESignProvider provider,
    AuditWriter audit,
    TimeProvider clock)
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    private IdempotentCommandExecutor Commands => new(db, clock);

    public async Task<IReadOnlyList<EligibleSigningDocumentItem>> ListEligibleAsync(Guid actor, CancellationToken ct)
    {
        var perms = await store.GetPermissionsAsync(actor, ct);
        if (!perms.Contains("CONTRACT_VIEW") && !perms.Contains("PAYMENT_VIEW") && !perms.Contains("ESIGN_REQUEST"))
            throw new WorkflowException(403, "FORBIDDEN");

        var scope = await scopes.GetAsync(actor, ct);
        var items = new List<EligibleSigningDocumentItem>();
        var canEsign = perms.Contains("ESIGN_REQUEST");

        if (perms.Contains("CONTRACT_VIEW"))
        {
            var contracts = await db.Contracts.AsNoTracking()
                .Where(row => row.Status == ContractStatus.Approved || row.Status == ContractStatus.Active)
                .OrderByDescending(row => row.UpdatedAtUtc)
                .ToListAsync(ct);

            foreach (var c in contracts)
            {
                if (!await store.CanViewDocumentAsync(actor, perms, scope, SigningDocumentTypes.Contract, c.Id, c.OwnerAccountId, true, ct))
                    continue;
                var target = await store.TryReadTargetAsync(SigningDocumentTypes.Contract, c.Id, ct);
                if (target is null || !target.IsEligibleForSigning) continue;
                items.Add(await BuildEligibleItemAsync(target, $"{c.Value:N0} {c.CurrencyCode}", ct));
            }

            var addenda = await db.ContractChanges.AsNoTracking()
                .Where(row => row.DocumentType == ContractChange.Addendum && row.Status == ContractStatus.Approved)
                .OrderByDescending(row => row.UpdatedAtUtc)
                .ToListAsync(ct);

            foreach (var a in addenda)
            {
                if (!await store.CanViewDocumentAsync(actor, perms, scope, SigningDocumentTypes.ContractAddendum, a.Id, a.OwnerAccountId, true, ct))
                    continue;
                var target = await store.TryReadTargetAsync(SigningDocumentTypes.ContractAddendum, a.Id, ct);
                if (target is null || !target.IsEligibleForSigning) continue;
                items.Add(await BuildEligibleItemAsync(target, a.Reason ?? "Phụ lục hợp đồng", ct));
            }
        }

        if (perms.Contains("PAYMENT_VIEW"))
        {
            var payments = await db.PaymentStatements.AsNoTracking()
                .Where(row => row.Status == "Approved" && row.ReplacedById == null && row.OpenChangeId == null)
                .OrderByDescending(row => row.UpdatedAtUtc)
                .ToListAsync(ct);

            foreach (var p in payments)
            {
                var docType = p.Kind == "Original"
                    ? SigningDocumentTypes.PaymentStatement
                    : SigningDocumentTypes.PaymentAdjustment;
                if (!await store.CanViewDocumentAsync(actor, perms, scope, docType, p.Id, p.OwnerAccountId, true, ct))
                    continue;
                var target = await store.TryReadTargetAsync(docType, p.Id, ct);
                if (target is null || !target.IsEligibleForSigning) continue;
                items.Add(await BuildEligibleItemAsync(target, $"{PaymentCalculator.Text(p.Total)} {p.CurrencyCode}", ct));
            }
        }

        if (!canEsign && items.Count == 0 && !perms.Contains("CONTRACT_VIEW") && !perms.Contains("PAYMENT_VIEW"))
            throw new WorkflowException(403, "FORBIDDEN");

        return items;
    }

    public async Task<SigningSessionPage> ListSessionsAsync(
        Guid actor,
        int page,
        int pageSize,
        string? documentType,
        Guid? documentId,
        string? status,
        string? search,
        CancellationToken ct)
    {
        var perms = await store.GetPermissionsAsync(actor, ct);
        if (!perms.Contains("CONTRACT_VIEW") && !perms.Contains("PAYMENT_VIEW") && !perms.Contains("ESIGN_REQUEST"))
            throw new WorkflowException(403, "FORBIDDEN");

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var scope = await scopes.GetAsync(actor, ct);

        var query = db.SigningSessions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(documentType)) query = query.Where(row => row.DocumentType == documentType.Trim());
        if (documentId.HasValue) query = query.Where(row => row.DocumentId == documentId.Value);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(row => row.Status == status.Trim());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(row =>
                row.Code.ToLower().Contains(term) ||
                row.DocumentCode.ToLower().Contains(term) ||
                row.SignerName.ToLower().Contains(term));
        }

        var all = await query.OrderByDescending(row => row.UpdatedAtUtc).ThenBy(row => row.Id).ToListAsync(ct);
        var visible = new List<SigningSessionItem>();
        foreach (var row in all)
        {
            var target = await store.TryReadTargetAsync(row.DocumentType, row.DocumentId, ct);
            var isApprovedOrSigned = row.Status == SigningStatus.Signed || (target?.IsEligibleForSigning ?? false);
            if (!await store.CanViewDocumentAsync(actor, perms, scope, row.DocumentType, row.DocumentId, row.OwnerAccountId, isApprovedOrSigned, ct))
                continue;
            visible.Add(await ToSessionItemAsync(row, target, ct));
        }

        var total = visible.Count;
        var paged = visible.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new SigningSessionPage(paged, page, pageSize, total);
    }

    public async Task<SigningSessionItem> GetSessionAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var perms = await store.GetPermissionsAsync(actor, ct);
        if (!perms.Contains("CONTRACT_VIEW") && !perms.Contains("PAYMENT_VIEW") && !perms.Contains("ESIGN_REQUEST"))
            throw new WorkflowException(403, "FORBIDDEN");

        var session = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
        var scope = await scopes.GetAsync(actor, ct);
        var target = await store.TryReadTargetAsync(session.DocumentType, session.DocumentId, ct);
        var isApprovedOrSigned = session.Status == SigningStatus.Signed || (target?.IsEligibleForSigning ?? false);
        if (!await store.CanViewDocumentAsync(actor, perms, scope, session.DocumentType, session.DocumentId, session.OwnerAccountId, isApprovedOrSigned, ct))
            throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");

        return await ToSessionItemAsync(session, target, ct);
    }

    public Task<SigningSessionItem> CreateSessionAsync(
        Guid actor,
        Guid key,
        CreateSigningSessionInput input,
        CancellationToken ct)
    {
        var docType = input.DocumentType?.Trim() ?? "";
        if (!SigningDocumentTypes.Supported.Contains(docType))
            throw WorkflowException.Invalid("documentType", "UNSUPPORTED_DOCUMENT_TYPE");
        var signerName = (input.SignerName ?? "").Trim();
        var signerEmail = (input.SignerEmail ?? "").Trim();
        var providerCode = string.IsNullOrWhiteSpace(input.ProviderCode) ? provider.Code : input.ProviderCode.Trim();
        if (!string.Equals(providerCode, provider.Code, StringComparison.Ordinal))
            throw WorkflowException.Invalid("providerCode", "UNSUPPORTED_SIGNING_PROVIDER");
        ValidateSigner(signerName, signerEmail);

        var normalized = new CreateSigningSessionInput(docType, input.DocumentId, signerName, signerEmail, providerCode);
        return Commands.ExecuteAsync(actor, key, new { operation = "signing:create", input = normalized },
            async () =>
            {
                var perms = await store.GetPermissionsAsync(actor, ct);
                if (!perms.Contains("ESIGN_REQUEST") || !perms.Contains(SigningDocumentTypes.ViewPermission(docType)))
                    throw new WorkflowException(403, "FORBIDDEN");
            },
            async () =>
            {
                var target = await store.LockTargetAsync(docType, input.DocumentId, ct);
                if (!target.IsEligibleForSigning)
                    throw WorkflowException.Conflict(target.IneligibleCode ?? "DOCUMENT_NOT_APPROVED");

                var existing = await db.SigningSessions
                    .FromSqlInterpolated($"""
                        SELECT * FROM "SigningSessions"
                        WHERE "DocumentType" = {docType} AND "DocumentId" = {input.DocumentId}
                          AND "Status" IN ('WaitingToSend', 'Signing', 'Signed')
                        FOR UPDATE
                        """)
                    .ToListAsync(ct);

                if (existing.Any(row => row.Status == SigningStatus.Signed))
                    throw WorkflowException.Conflict("SIGNING_ALREADY_SIGNED");
                if (existing.Any(row => SigningStatus.Active.Contains(row.Status)))
                    throw WorkflowException.Conflict("SIGNING_ALREADY_ACTIVE");

                var now = clock.GetUtcNow();
                var actorName = await ActorNameAsync(actor, ct);
                var sessionCode = await sequences.NextAsync("KS", now, ct);

                var (pdfBytes, sha256) = SignedDocumentPdfBuilder.Build(
                    $"{target.SummaryTitle} - Signing Request {sessionCode}",
                    target.SummaryLines.Concat([$"Signer: {signerName} <{signerEmail}>", $"Requested At (UTC): {now:O}"]).ToList());

                var storageKey = Guid.NewGuid().ToString("N");
                await fileStore.SaveAsync(storageKey, pdfBytes, ct);

                try
                {
                    var session = new SigningSession
                    {
                        Id = Guid.NewGuid(),
                        Code = sessionCode,
                        DocumentType = docType,
                        DocumentId = target.DocumentId,
                        DocumentCode = target.DocumentCode,
                        DocumentVersion = target.DocumentVersion,
                        OwnerAccountId = target.OwnerAccountId,
                        RequestedById = actor,
                        RequestedByName = actorName,
                        SignerName = signerName,
                        SignerEmail = signerEmail,
                        ProviderCode = providerCode,
                        Status = SigningStatus.WaitingToSend,
                        PayloadFileName = $"{target.DocumentCode}-{sessionCode}.pdf",
                        PayloadSha256 = sha256,
                        PayloadStorageKey = storageKey,
                        AttemptCount = 1,
                        Version = 1,
                        CreatedAtUtc = now,
                        UpdatedAtUtc = now
                    };

                    db.SigningSessions.Add(session);
                    await store.SyncPaymentSigningStatusAsync(docType, target.DocumentId, SigningStatus.WaitingToSend, ct);

                    await audit.WriteAsync(
                        actor,
                        "SIGNING_REQUESTED",
                        "SigningSession",
                        session.Id,
                        null,
                        SigningDocumentStore.SessionAuditSnapshot(session),
                        null,
                        ct,
                        documentType: session.DocumentType,
                        documentId: session.DocumentId,
                        correlationId: key,
                        signingSessionId: session.Id);

                    SigningDocumentStore.EmitSigningOutbox(db, "SigningRequested", session, actor, now);
                    return await ToSessionItemAsync(session, target, ct);
                }
                catch
                {
                    await fileStore.DeleteAsync(storageKey, CancellationToken.None);
                    throw;
                }
            }, ct);
    }

    /// <summary>
    /// Executes provider dispatch for a WaitingToSend session (called by the Outbox consumer or an
    /// explicit dispatch command). Transient provider exceptions propagate so the Outbox dispatcher
    /// preserves WaitingToSend and retries with backoff without affecting the Approved document (APR-07).
    /// </summary>
    public async Task<SigningSessionItem> DispatchSessionInternalAsync(Guid sessionId, Guid? actorId, CancellationToken ct)
    {
        SigningSession? snapshotRow;
        snapshotRow = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == sessionId, ct);
        if (snapshotRow is null) throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
        if (snapshotRow.Status != SigningStatus.WaitingToSend)
            return await ToSessionItemAsync(snapshotRow, await store.TryReadTargetAsync(snapshotRow.DocumentType, snapshotRow.DocumentId, ct), ct);

        var dispatchContext = new ESignDispatchContext(
            snapshotRow.Id,
            snapshotRow.Code,
            snapshotRow.DocumentType,
            snapshotRow.DocumentId,
            snapshotRow.DocumentCode,
            snapshotRow.DocumentVersion,
            snapshotRow.SignerName,
            snapshotRow.SignerEmail,
            snapshotRow.PayloadFileName,
            snapshotRow.PayloadSha256,
            snapshotRow.AttemptCount);

        var result = await provider.DispatchAsync(dispatchContext, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var session = await db.SigningSessions
            .FromSqlInterpolated($"SELECT * FROM \"SigningSessions\" WHERE \"Id\" = {sessionId} FOR UPDATE")
            .SingleAsync(ct);

        if (session.Status != SigningStatus.WaitingToSend)
        {
            await transaction.CommitAsync(ct);
            return await ToSessionItemAsync(session, await store.TryReadTargetAsync(session.DocumentType, session.DocumentId, ct), ct);
        }

        var before = SigningDocumentStore.SessionAuditSnapshot(session);
        var now = clock.GetUtcNow();

        if (result.Accepted)
        {
            session.Status = SigningStatus.Signing;
            session.ExternalTransactionId = result.ExternalTransactionId;
            session.SigningUrl = result.SigningUrl;
            session.FailureReason = null;
            session.SentAtUtc = now;
            session.UpdatedAtUtc = now;
            session.Version++;

            await store.SyncPaymentSigningStatusAsync(session.DocumentType, session.DocumentId, SigningStatus.Signing, ct);

            await audit.WriteAsync(
                actorId,
                "SIGNING_DISPATCHED",
                "SigningSession",
                session.Id,
                before,
                SigningDocumentStore.SessionAuditSnapshot(session),
                null,
                ct,
                documentType: session.DocumentType,
                documentId: session.DocumentId,
                signingSessionId: session.Id);

            SigningDocumentStore.EmitSigningOutbox(db, "DocumentSigningStarted", session, actorId, now);
        }
        else
        {
            session.Status = SigningStatus.Failed;
            session.FailureReason = NormalizeFailureReason(result.ErrorMessage ?? result.ErrorCode ?? "Provider rejected.");
            session.CompletedAtUtc = now;
            session.UpdatedAtUtc = now;
            session.Version++;

            await store.SyncPaymentSigningStatusAsync(session.DocumentType, session.DocumentId, SigningStatus.Failed, ct);

            await audit.WriteAsync(
                actorId,
                "SIGNING_FAILED",
                "SigningSession",
                session.Id,
                before,
                SigningDocumentStore.SessionAuditSnapshot(session),
                session.FailureReason,
                ct,
                documentType: session.DocumentType,
                documentId: session.DocumentId,
                signingSessionId: session.Id);

            SigningDocumentStore.EmitSigningOutbox(db, "DocumentSigningFailed", session, actorId, now);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var target = await store.TryReadTargetAsync(session.DocumentType, session.DocumentId, ct);
        return await ToSessionItemAsync(session, target, ct);
    }

    public async Task<SigningSessionItem> DispatchFromApiAsync(Guid actor, Guid id, CancellationToken ct)
    {
        await store.RequirePermissionAsync(actor, "ESIGN_REQUEST", ct);
        var row = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
        await store.RequirePermissionAsync(actor, SigningDocumentTypes.ViewPermission(row.DocumentType), ct);
        if (row.Status != SigningStatus.WaitingToSend)
            return await ToSessionItemAsync(row, await store.TryReadTargetAsync(row.DocumentType, row.DocumentId, ct), ct);
        try
        {
            return await DispatchSessionInternalAsync(id, actor, ct);
        }
        catch (HttpRequestException)
        {
            throw new WorkflowException(503, "ESIGN_PROVIDER_UNAVAILABLE");
        }
    }

    public Task<SigningSessionItem> RetrySessionAsync(
        Guid actor,
        Guid id,
        Guid key,
        RetrySigningSessionInput input,
        CancellationToken ct)
    {
        var signerName = input.SignerName?.Trim();
        var signerEmail = input.SignerEmail?.Trim();
        if (signerName is not null || signerEmail is not null)
        {
            if (string.IsNullOrWhiteSpace(signerName) || string.IsNullOrWhiteSpace(signerEmail))
                throw WorkflowException.Invalid("signerEmail", "SIGNER_INFO_INCOMPLETE");
            ValidateSigner(signerName, signerEmail);
        }

        return Commands.ExecuteAsync(actor, key, new { operation = "signing:retry", id, input },
            async () =>
            {
                await store.RequirePermissionAsync(actor, "ESIGN_REQUEST", ct);
                var known = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
                    ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
                await store.RequirePermissionAsync(actor, SigningDocumentTypes.ViewPermission(known.DocumentType), ct);
            },
            async () =>
            {
                var known = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
                    ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
                var target = await store.LockTargetAsync(known.DocumentType, known.DocumentId, ct);
                if (!target.IsEligibleForSigning)
                    throw WorkflowException.Conflict(target.IneligibleCode ?? "DOCUMENT_NOT_APPROVED");

                var session = await db.SigningSessions
                    .FromSqlInterpolated($"SELECT * FROM \"SigningSessions\" WHERE \"Id\" = {id} FOR UPDATE")
                    .SingleAsync(ct);

                if (session.Version != input.Version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
                if (session.Status != SigningStatus.Failed)
                    throw WorkflowException.Conflict("SIGNING_RETRY_REQUIRES_FAILED");

                var conflict = await db.SigningSessions.AsNoTracking().AnyAsync(row =>
                    row.Id != session.Id &&
                    row.DocumentType == session.DocumentType &&
                    row.DocumentId == session.DocumentId &&
                    (row.Status == SigningStatus.WaitingToSend || row.Status == SigningStatus.Signing || row.Status == SigningStatus.Signed), ct);
                if (conflict) throw WorkflowException.Conflict("SIGNING_ALREADY_ACTIVE");

                var before = SigningDocumentStore.SessionAuditSnapshot(session);
                var now = clock.GetUtcNow();
                if (!string.IsNullOrWhiteSpace(signerName)) session.SignerName = signerName;
                if (!string.IsNullOrWhiteSpace(signerEmail)) session.SignerEmail = signerEmail;

                session.Status = SigningStatus.WaitingToSend;
                session.FailureReason = null;
                session.CancelReason = null;
                session.ExternalTransactionId = null;
                session.SigningUrl = null;
                session.CompletedAtUtc = null;
                session.AttemptCount++;
                session.Version++;
                session.UpdatedAtUtc = now;

                await store.SyncPaymentSigningStatusAsync(session.DocumentType, session.DocumentId, SigningStatus.WaitingToSend, ct);

                await audit.WriteAsync(
                    actor,
                    "SIGNING_RETRIED",
                    "SigningSession",
                    session.Id,
                    before,
                    SigningDocumentStore.SessionAuditSnapshot(session),
                    null,
                    ct,
                    documentType: session.DocumentType,
                    documentId: session.DocumentId,
                    correlationId: key,
                    signingSessionId: session.Id);

                SigningDocumentStore.EmitSigningOutbox(db, "SigningRequested", session, actor, now);
                return await ToSessionItemAsync(session, target, ct);
            }, ct);
    }

    public Task<SigningSessionItem> CancelSessionAsync(
        Guid actor,
        Guid id,
        Guid key,
        CancelSigningSessionInput input,
        CancellationToken ct)
    {
        var reason = (input.Reason ?? "").Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw WorkflowException.Invalid("reason", "REASON_REQUIRED");
        if (reason.Length > 1000)
            throw WorkflowException.Invalid("reason", "REASON_TOO_LONG");

        return Commands.ExecuteAsync(actor, key, new { operation = "signing:cancel", id, version = input.Version, reason },
            async () =>
            {
                await store.RequirePermissionAsync(actor, "ESIGN_REQUEST", ct);
                var known = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
                    ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
                await store.RequirePermissionAsync(actor, SigningDocumentTypes.ViewPermission(known.DocumentType), ct);
            },
            async () =>
            {
                var known = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
                    ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
                var target = await store.LockTargetAsync(known.DocumentType, known.DocumentId, ct);

                var session = await db.SigningSessions
                    .FromSqlInterpolated($"SELECT * FROM \"SigningSessions\" WHERE \"Id\" = {id} FOR UPDATE")
                    .SingleAsync(ct);

                if (session.Version != input.Version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
                if (!SigningStatus.Active.Contains(session.Status))
                    throw WorkflowException.Conflict("SIGNING_CANNOT_CANCEL");

                var before = SigningDocumentStore.SessionAuditSnapshot(session);
                var now = clock.GetUtcNow();
                session.Status = SigningStatus.Cancelled;
                session.CancelReason = reason;
                session.CompletedAtUtc = now;
                session.UpdatedAtUtc = now;
                session.Version++;

                await store.SyncPaymentSigningStatusAsync(session.DocumentType, session.DocumentId, SigningStatus.Cancelled, ct);

                await audit.WriteAsync(
                    actor,
                    "SIGNING_CANCELLED",
                    "SigningSession",
                    session.Id,
                    before,
                    SigningDocumentStore.SessionAuditSnapshot(session),
                    reason,
                    ct,
                    documentType: session.DocumentType,
                    documentId: session.DocumentId,
                    correlationId: key,
                    signingSessionId: session.Id);

                SigningDocumentStore.EmitSigningOutbox(db, "DocumentSigningCancelled", session, actor, now);
                return await ToSessionItemAsync(session, target, ct);
            }, ct);
    }

    public async Task<SigningSessionItem> HandleWebhookAsync(
        SigningWebhookInput input,
        string rawPayload,
        string? signatureHeader,
        CancellationToken ct)
    {
        if (!provider.VerifyWebhookSignature(rawPayload, signatureHeader))
            throw new WorkflowException(401, "INVALID_WEBHOOK_SIGNATURE");

        return await ApplyCallbackOutcomeAsync(input, actorId: null, ct);
    }

    public async Task<SigningSessionItem> SimulateCallbackAsync(
        Guid actor,
        Guid sessionId,
        SimulateSigningCallbackInput input,
        CancellationToken ct)
    {
        await store.RequirePermissionAsync(actor, "ESIGN_REQUEST", ct);
        var session = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == sessionId, ct)
            ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
        await store.RequirePermissionAsync(actor, SigningDocumentTypes.ViewPermission(session.DocumentType), ct);

        if (session.Version != input.Version)
            throw WorkflowException.Conflict("CONCURRENT_UPDATE");

        if (session.Status == SigningStatus.WaitingToSend)
        {
            await DispatchSessionInternalAsync(sessionId, actor, ct);
            session = await db.SigningSessions.AsNoTracking().SingleAsync(row => row.Id == sessionId, ct);
            if (session.Status == SigningStatus.Failed)
                return await ToSessionItemAsync(session, await store.TryReadTargetAsync(session.DocumentType, session.DocumentId, ct), ct);
        }

        if (string.IsNullOrWhiteSpace(session.ExternalTransactionId))
            throw WorkflowException.Conflict("SIGNING_NOT_DISPATCHED");

        var webhook = new SigningWebhookInput(
            session.ProviderCode,
            $"SIM-{session.Id:N}-V{session.Version}-{input.Outcome}",
            session.ExternalTransactionId,
            input.Outcome,
            input.FailureReason,
            SignedArtifactHash: input.Outcome == SigningStatus.Signed ? session.PayloadSha256 : null,
            SignedAtUtc: clock.GetUtcNow());

        return await ApplyCallbackOutcomeAsync(webhook, actor, ct);
    }

    private async Task<SigningSessionItem> ApplyCallbackOutcomeAsync(
        SigningWebhookInput input,
        Guid? actorId,
        CancellationToken ct)
    {
        var outcome = (input.Outcome ?? "").Trim();
        if (outcome is not (SigningStatus.Signed or SigningStatus.Failed or SigningStatus.Cancelled))
            throw WorkflowException.Invalid("outcome", "INVALID_SIGNING_OUTCOME");

        var eventId = (input.CallbackEventId ?? "").Trim();
        var txId = (input.ExternalTransactionId ?? "").Trim();
        var prov = string.IsNullOrWhiteSpace(input.ProviderCode) ? provider.Code : input.ProviderCode.Trim();
        if (string.IsNullOrWhiteSpace(eventId) || string.IsNullOrWhiteSpace(txId))
            throw WorkflowException.Invalid("callbackEventId", "INVALID_CALLBACK_PAYLOAD");

        if (outcome == SigningStatus.Failed && string.IsNullOrWhiteSpace(input.FailureReason))
            throw WorkflowException.Invalid("failureReason", "REASON_REQUIRED");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var existingReceipt = await db.SigningCallbackReceipts.AsNoTracking()
            .SingleOrDefaultAsync(row => row.ProviderCode == prov && row.CallbackEventId == eventId, ct);
        if (existingReceipt is not null)
        {
            var replayed = await db.SigningSessions.AsNoTracking().SingleAsync(row => row.Id == existingReceipt.SessionId, ct);
            await transaction.CommitAsync(ct);
            return await ToSessionItemAsync(replayed, await store.TryReadTargetAsync(replayed.DocumentType, replayed.DocumentId, ct), ct);
        }

        var found = await db.SigningSessions.AsNoTracking()
            .SingleOrDefaultAsync(row => row.ProviderCode == prov && row.ExternalTransactionId == txId, ct)
            ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");

        var target = await store.LockTargetAsync(found.DocumentType, found.DocumentId, ct);
        var session = await db.SigningSessions
            .FromSqlInterpolated($"SELECT * FROM \"SigningSessions\" WHERE \"Id\" = {found.Id} FOR UPDATE")
            .SingleAsync(ct);

        if (!SigningStatus.Active.Contains(session.Status))
            throw WorkflowException.Conflict("SIGNING_ALREADY_COMPLETED");

        var before = SigningDocumentStore.SessionAuditSnapshot(session);
        var now = clock.GetUtcNow();
        var completedAt = input.SignedAtUtc ?? now;

        session.Status = outcome;
        session.CompletedAtUtc = completedAt;
        session.UpdatedAtUtc = now;
        session.Version++;

        string auditAction;
        string outboxEvent;
        string? auditReason = null;

        if (outcome == SigningStatus.Signed)
        {
            session.SignedArtifactHash = string.IsNullOrWhiteSpace(input.SignedArtifactHash)
                ? session.PayloadSha256
                : input.SignedArtifactHash.Trim();
            session.FailureReason = null;
            auditAction = "SIGNING_COMPLETED";
            outboxEvent = "DocumentSigned";
        }
        else if (outcome == SigningStatus.Failed)
        {
            session.FailureReason = NormalizeFailureReason(input.FailureReason!);
            auditAction = "SIGNING_FAILED";
            outboxEvent = "DocumentSigningFailed";
            auditReason = session.FailureReason;
        }
        else
        {
            session.CancelReason = NormalizeFailureReason(input.FailureReason ?? "Đã hủy bởi dịch vụ ký.");
            auditAction = "SIGNING_CANCELLED";
            outboxEvent = "DocumentSigningCancelled";
            auditReason = session.CancelReason;
        }

        db.SigningCallbackReceipts.Add(new SigningCallbackReceipt
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            ProviderCode = prov,
            CallbackEventId = eventId,
            Outcome = outcome,
            ReceivedAtUtc = now
        });

        await store.SyncPaymentSigningStatusAsync(session.DocumentType, session.DocumentId, outcome, ct);

        await audit.WriteAsync(
            actorId,
            auditAction,
            "SigningSession",
            session.Id,
            before,
            SigningDocumentStore.SessionAuditSnapshot(session),
            auditReason,
            ct,
            documentType: session.DocumentType,
            documentId: session.DocumentId,
            signingSessionId: session.Id);

        SigningDocumentStore.EmitSigningOutbox(db, outboxEvent, session, actorId, now);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return await ToSessionItemAsync(session, target, ct);
    }

    public Task<DocumentIssuanceItem> IssueAsync(Guid actor, Guid key, CreateIssuanceInput input, CancellationToken ct)
    {
        var notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        if (notes is { Length: > 1000 })
            throw WorkflowException.Invalid("notes", "NOTES_TOO_LONG");

        return Commands.ExecuteAsync(actor, key, new { operation = "issuance:create", input = input with { Notes = notes } },
            async () =>
            {
                await store.RequirePermissionAsync(actor, "ESIGN_REQUEST", ct);
                var known = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == input.SigningSessionId, ct)
                    ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");
                await store.RequirePermissionAsync(actor, SigningDocumentTypes.ViewPermission(known.DocumentType), ct);
            },
            async () =>
            {
                var known = await db.SigningSessions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == input.SigningSessionId, ct)
                    ?? throw new WorkflowException(404, "SIGNING_SESSION_NOT_FOUND");

                var target = await store.LockTargetAsync(known.DocumentType, known.DocumentId, ct);
                var session = await db.SigningSessions
                    .FromSqlInterpolated($"SELECT * FROM \"SigningSessions\" WHERE \"Id\" = {input.SigningSessionId} FOR UPDATE")
                    .SingleAsync(ct);

                if (session.Status != SigningStatus.Signed)
                    throw WorkflowException.Conflict("SIGNING_NOT_COMPLETED");

                if (!target.IsEligibleForSigning)
                    throw WorkflowException.Conflict(target.IneligibleCode ?? "DOCUMENT_NOT_APPROVED");

                if (await db.DocumentIssuances.AnyAsync(row =>
                        (row.DocumentType == session.DocumentType && row.DocumentId == session.DocumentId) ||
                        row.SigningSessionId == session.Id, ct))
                    throw WorkflowException.Conflict("ISSUANCE_ALREADY_EXISTS");

                var now = clock.GetUtcNow();
                var actorName = await ActorNameAsync(actor, ct);
                var issuanceNumber = await sequences.NextAsync("PH", now, ct);

                var pdfLines = new List<string>(target.SummaryLines)
                {
                    $"Issuance Number: {issuanceNumber}",
                    $"Signing Session: {session.Code} ({session.ProviderCode})",
                    $"External Tx: {session.ExternalTransactionId ?? "-"}",
                    $"Signed By: {session.SignerName} <{session.SignerEmail}>",
                    $"Signed At (UTC): {(session.CompletedAtUtc ?? now):O}",
                    $"Issued By: {actorName} at {now:O}",
                    $"Source Payload SHA-256: {session.PayloadSha256}"
                };
                if (notes is not null) pdfLines.Add($"Notes: {notes}");

                var (pdfBytes, sha256) = SignedDocumentPdfBuilder.Build(
                    $"OFFICIAL ISSUED DOCUMENT - {issuanceNumber} ({session.DocumentCode})",
                    pdfLines);

                var archiveKey = Guid.NewGuid().ToString("N");
                await fileStore.SaveAsync(archiveKey, pdfBytes, ct);

                try
                {
                    var issuance = new DocumentIssuance
                    {
                        Id = Guid.NewGuid(),
                        IssuanceNumber = issuanceNumber,
                        DocumentType = session.DocumentType,
                        DocumentId = session.DocumentId,
                        DocumentCode = session.DocumentCode,
                        DocumentVersion = session.DocumentVersion,
                        OwnerAccountId = session.OwnerAccountId,
                        SigningSessionId = session.Id,
                        IssuedById = actor,
                        IssuedByName = actorName,
                        IssuedAtUtc = now,
                        ArtifactFileName = $"{issuanceNumber}-{session.DocumentCode}.pdf",
                        ArtifactContentType = "application/pdf",
                        ArtifactSizeBytes = pdfBytes.LongLength,
                        ArtifactSha256 = sha256,
                        ArchiveStorageKey = archiveKey,
                        Notes = notes,
                        Version = 1
                    };

                    db.DocumentIssuances.Add(issuance);

                    var item = ToIssuanceItem(issuance, session, target.CustomerName);
                    await audit.WriteAsync(
                        actor,
                        "DOCUMENT_ISSUED",
                        "DocumentIssuance",
                        issuance.Id,
                        null,
                        new
                        {
                            issuance.Id,
                            issuance.IssuanceNumber,
                            issuance.DocumentType,
                            issuance.DocumentId,
                            issuance.DocumentCode,
                            issuance.SigningSessionId,
                            issuance.ArtifactSha256,
                            issuance.IssuedAtUtc
                        },
                        notes,
                        ct,
                        documentType: issuance.DocumentType,
                        documentId: issuance.DocumentId,
                        correlationId: key,
                        signingSessionId: session.Id);

                    var eventId = Guid.NewGuid();
                    db.OutboxMessages.Add(new OutboxMessage
                    {
                        Id = eventId,
                        EventType = "DocumentIssued",
                        DocumentType = issuance.DocumentType,
                        DocumentId = issuance.DocumentId,
                        DocumentVersion = issuance.DocumentVersion,
                        OccurredAtUtc = now,
                        NextAttemptAtUtc = now,
                        PayloadJson = WorkflowJson.Serialize(new
                        {
                            eventId,
                            schemaVersion = 1,
                            eventType = "DocumentIssued",
                            occurredAtUtc = now,
                            documentType = issuance.DocumentType,
                            documentId = issuance.DocumentId,
                            documentCode = issuance.DocumentCode,
                            documentVersion = issuance.DocumentVersion,
                            actorId = actor,
                            ownerAccountId = issuance.OwnerAccountId,
                            signingSessionId = session.Id,
                            issuanceId = issuance.Id,
                            issuanceNumber = issuance.IssuanceNumber
                        })
                    });

                    return item;
                }
                catch
                {
                    await fileStore.DeleteAsync(archiveKey, CancellationToken.None);
                    throw;
                }
            }, ct);
    }

    public async Task<DocumentIssuancePage> ListIssuancesAsync(
        Guid actor,
        int page,
        int pageSize,
        string? documentType,
        Guid? documentId,
        string? search,
        CancellationToken ct)
    {
        var perms = await store.GetPermissionsAsync(actor, ct);
        if (!perms.Contains("CONTRACT_VIEW") && !perms.Contains("PAYMENT_VIEW") && !perms.Contains("ESIGN_REQUEST"))
            throw new WorkflowException(403, "FORBIDDEN");

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var scope = await scopes.GetAsync(actor, ct);

        var query = db.DocumentIssuances.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(documentType)) query = query.Where(row => row.DocumentType == documentType.Trim());
        if (documentId.HasValue) query = query.Where(row => row.DocumentId == documentId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(row =>
                row.IssuanceNumber.ToLower().Contains(term) ||
                row.DocumentCode.ToLower().Contains(term) ||
                row.ArtifactFileName.ToLower().Contains(term));
        }

        var all = await query.OrderByDescending(row => row.IssuedAtUtc).ThenBy(row => row.Id).ToListAsync(ct);
        var visible = new List<DocumentIssuanceItem>();
        foreach (var row in all)
        {
            if (!await store.CanViewDocumentAsync(actor, perms, scope, row.DocumentType, row.DocumentId, row.OwnerAccountId, true, ct))
                continue;
            var session = await db.SigningSessions.AsNoTracking().SingleAsync(s => s.Id == row.SigningSessionId, ct);
            var target = await store.TryReadTargetAsync(row.DocumentType, row.DocumentId, ct);
            visible.Add(ToIssuanceItem(row, session, target?.CustomerName));
        }

        var total = visible.Count;
        return new DocumentIssuancePage(visible.Skip((page - 1) * pageSize).Take(pageSize).ToList(), page, pageSize, total);
    }

    public async Task<DocumentIssuanceItem> GetIssuanceAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var (row, session, target) = await RequireVisibleIssuanceAsync(actor, id, ct);
        return ToIssuanceItem(row, session, target?.CustomerName);
    }

    public async Task<IssuanceDownload> DownloadIssuanceAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var (row, _, _) = await RequireVisibleIssuanceAsync(actor, id, ct);
        await using var stream = await fileStore.OpenReadAsync(row.ArchiveStorageKey, ct)
            ?? throw new WorkflowException(404, "ISSUANCE_FILE_NOT_FOUND");
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);
        return new IssuanceDownload(ms.ToArray(), row.ArtifactContentType, row.ArtifactFileName);
    }

    private async Task<(DocumentIssuance Issuance, SigningSession Session, SigningTargetSnapshot? Target)> RequireVisibleIssuanceAsync(
        Guid actor, Guid id, CancellationToken ct)
    {
        var perms = await store.GetPermissionsAsync(actor, ct);
        if (!perms.Contains("CONTRACT_VIEW") && !perms.Contains("PAYMENT_VIEW") && !perms.Contains("ESIGN_REQUEST"))
            throw new WorkflowException(403, "FORBIDDEN");

        var row = await db.DocumentIssuances.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new WorkflowException(404, "ISSUANCE_NOT_FOUND");
        var scope = await scopes.GetAsync(actor, ct);
        if (!await store.CanViewDocumentAsync(actor, perms, scope, row.DocumentType, row.DocumentId, row.OwnerAccountId, true, ct))
            throw new WorkflowException(404, "ISSUANCE_NOT_FOUND");

        var session = await db.SigningSessions.AsNoTracking().SingleAsync(s => s.Id == row.SigningSessionId, ct);
        var target = await store.TryReadTargetAsync(row.DocumentType, row.DocumentId, ct);
        return (row, session, target);
    }

    private async Task<EligibleSigningDocumentItem> BuildEligibleItemAsync(SigningTargetSnapshot target, string summary, CancellationToken ct)
    {
        var latestSession = await db.SigningSessions.AsNoTracking()
            .Where(row => row.DocumentType == target.DocumentType && row.DocumentId == target.DocumentId)
            .OrderByDescending(row => row.UpdatedAtUtc)
            .FirstOrDefaultAsync(ct);

        var issuance = await db.DocumentIssuances.AsNoTracking()
            .Where(row => row.DocumentType == target.DocumentType && row.DocumentId == target.DocumentId)
            .Select(row => row.IssuanceNumber)
            .SingleOrDefaultAsync(ct);

        return new EligibleSigningDocumentItem(
            target.DocumentType,
            target.DocumentId,
            target.DocumentCode,
            target.DocumentVersion,
            target.DocumentStatus,
            summary,
            target.CustomerName,
            latestSession?.Status ?? SigningStatus.NotRequested,
            latestSession?.Id,
            issuance);
    }

    private async Task<SigningSessionItem> ToSessionItemAsync(
        SigningSession session,
        SigningTargetSnapshot? target,
        CancellationToken ct)
    {
        var issuance = await db.DocumentIssuances.AsNoTracking()
            .Where(row => row.SigningSessionId == session.Id)
            .Select(row => new { row.Id, row.IssuanceNumber })
            .SingleOrDefaultAsync(ct);

        return new SigningSessionItem(
            session.Id,
            session.Code,
            session.DocumentType,
            session.DocumentId,
            session.DocumentCode,
            session.DocumentVersion,
            target?.DocumentStatus ?? "-",
            target?.CustomerName,
            session.OwnerAccountId,
            session.RequestedById,
            session.RequestedByName,
            session.SignerName,
            session.SignerEmail,
            session.ProviderCode,
            session.ExternalTransactionId,
            session.SigningUrl,
            session.Status,
            session.FailureReason,
            session.CancelReason,
            session.PayloadFileName,
            session.PayloadSha256,
            session.SignedArtifactHash,
            session.AttemptCount,
            session.Version,
            session.CreatedAtUtc,
            session.UpdatedAtUtc,
            session.SentAtUtc,
            session.CompletedAtUtc,
            issuance?.Id,
            issuance?.IssuanceNumber);
    }

    private static DocumentIssuanceItem ToIssuanceItem(
        DocumentIssuance row,
        SigningSession session,
        string? customerName) =>
        new(
            row.Id,
            row.IssuanceNumber,
            row.DocumentType,
            row.DocumentId,
            row.DocumentCode,
            row.DocumentVersion,
            customerName,
            row.OwnerAccountId,
            row.SigningSessionId,
            session.Code,
            session.ProviderCode,
            session.SignerName,
            session.SignerEmail,
            row.IssuedById,
            row.IssuedByName,
            row.IssuedAtUtc,
            row.ArtifactFileName,
            row.ArtifactContentType,
            row.ArtifactSizeBytes,
            row.ArtifactSha256,
            row.Notes,
            row.Version);

    private async Task<string> ActorNameAsync(Guid actor, CancellationToken ct) =>
        await db.UserAccounts.AsNoTracking()
            .Where(row => row.Id == actor)
            .Select(row => row.FullName)
            .SingleAsync(ct);

    private static void ValidateSigner(string signerName, string signerEmail)
    {
        if (string.IsNullOrWhiteSpace(signerName) || signerName.Length > 200)
            throw WorkflowException.Invalid("signerName", "INVALID_SIGNER_NAME");
        if (string.IsNullOrWhiteSpace(signerEmail) || signerEmail.Length > 254 || !EmailRegex().IsMatch(signerEmail))
            throw WorkflowException.Invalid("signerEmail", "INVALID_SIGNER_EMAIL");
    }

    private static string NormalizeFailureReason(string reason) =>
        reason.Length <= 1000 ? reason : reason[..1000];
}
