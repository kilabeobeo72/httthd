using System.Text.Json;
using HTTTHD.Api.Common;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Contracts;

/// <summary>
/// UC03-05…08: add, download, replace and remove PDFs of a contract. Write paths use the same locking order
/// as <see cref="ContractService"/> (customer FOR SHARE, then contract FOR UPDATE), so a file can never be
/// attached while the customer is being suspended. The file is written inside the transaction and deleted
/// again if anything fails, so no orphan file or metadata is left (CTR-AC-08). Replace and remove are soft:
/// metadata and bytes stay for history.
/// </summary>
public sealed class ContractAttachmentService(AppDbContext db, RecordScopeService scopes, IContractFileStore store,
    TimeProvider clock)
{
    public async Task<AttachmentListResult> ListAsync(Guid actorId, Guid contractId,
        CancellationToken cancellationToken = default)
    {
        var scope = await scopes.GetAsync(actorId, cancellationToken);
        if (!await scope.Apply(db.Contracts.AsNoTracking()).AnyAsync(contract => contract.Id == contractId, cancellationToken))
            return new(null, true);
        var rows = await db.ContractAttachments.AsNoTracking()
            .Where(file => file.ContractId == contractId && file.RemovedAtUtc == null)
            .OrderBy(file => file.UploadedAtUtc).ThenBy(file => file.Id).ToListAsync(cancellationToken);
        return new(await ToItemsAsync(rows, cancellationToken), false);
    }

    public async Task<(AttachmentOutcome Outcome, AttachmentDownload? File)> DownloadAsync(Guid actorId,
        Guid contractId, Guid fileId, CancellationToken cancellationToken = default)
    {
        var scope = await scopes.GetAsync(actorId, cancellationToken);
        if (!await scope.Apply(db.Contracts.AsNoTracking()).AnyAsync(contract => contract.Id == contractId, cancellationToken))
            return (AttachmentOutcome.ContractNotFound, null);
        var file = await db.ContractAttachments.AsNoTracking().SingleOrDefaultAsync(row =>
            row.Id == fileId && row.ContractId == contractId && row.RemovedAtUtc == null, cancellationToken);
        var stream = file is null ? null : await store.OpenReadAsync(file.StorageKey, cancellationToken);
        return stream is null
            ? (AttachmentOutcome.AttachmentNotFound, null)
            : (AttachmentOutcome.Success, new AttachmentDownload(stream, file!.FileName, file.ContentType));
    }

    public Task<AttachmentResult> AddAsync(Guid actorId, Guid contractId, AttachmentUpload upload,
        CancellationToken cancellationToken = default) =>
        WriteAsync(actorId, contractId, upload, replaceId: null, cancellationToken);

    public Task<AttachmentResult> ReplaceAsync(Guid actorId, Guid contractId, Guid fileId, AttachmentUpload upload,
        CancellationToken cancellationToken = default) =>
        WriteAsync(actorId, contractId, upload, fileId, cancellationToken);

    public async Task<AttachmentResult> RemoveAsync(Guid actorId, Guid contractId, Guid fileId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var rejected = await LockForWriteAsync(actorId, contractId, cancellationToken);
        if (rejected is not null) return new(rejected.Value);
        var old = await FindActiveAsync(contractId, fileId, cancellationToken);
        if (old is null) return new(AttachmentOutcome.AttachmentNotFound);

        var now = clock.GetUtcNow();
        old.RemovedAtUtc = now;
        old.RemovedByAccountId = actorId;
        db.AuditRecords.Add(NewAudit(actorId, contractId, "CONTRACT_ATTACHMENT_REMOVE", now, Snapshot(old), null));
        await TouchContractAsync(contractId, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(AttachmentOutcome.Success);
    }

    private async Task<AttachmentResult> WriteAsync(Guid actorId, Guid contractId, AttachmentUpload upload,
        Guid? replaceId, CancellationToken cancellationToken)
    {
        if (AttachmentValidator.Check(upload) is { } problem) return new(AttachmentOutcome.InvalidFile, null, problem);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var rejected = await LockForWriteAsync(actorId, contractId, cancellationToken);
        if (rejected is not null) return new(rejected.Value);

        if (upload.PaperVersion is int version)
        {
            var currentVersion = await db.Contracts.AsNoTracking().Where(c => c.Id == contractId)
                .Select(c => c.Version).SingleAsync(cancellationToken);
            if (currentVersion != version || await db.ContractAttachments.AnyAsync(f =>
                f.ContractId == contractId && f.PaperVersion != null && f.RemovedAtUtc == null, cancellationToken))
                return new(AttachmentOutcome.ConcurrentUpdate);
        }

        ContractAttachment? old = null;
        if (replaceId is { } fileId)
        {
            old = await FindActiveAsync(contractId, fileId, cancellationToken);
            if (old is null) return new(AttachmentOutcome.AttachmentNotFound);
        }
        else if (await db.ContractAttachments.CountAsync(file =>
                     file.ContractId == contractId && file.RemovedAtUtc == null, cancellationToken) >= AttachmentValidator.MaxFiles)
            return new(AttachmentOutcome.LimitReached);

        var now = clock.GetUtcNow();
        var file = new ContractAttachment
        {
            Id = Guid.NewGuid(), ContractId = contractId, FileName = AttachmentValidator.CleanFileName(upload.FileName),
            ContentType = "application/pdf", SizeBytes = upload.Content!.Length, PaperVersion = upload.PaperVersion,
            StorageKey = Guid.NewGuid().ToString("N"), UploadedByAccountId = actorId, UploadedAtUtc = now
        };
        var stored = false;
        try
        {
            await store.SaveAsync(file.StorageKey, upload.Content, cancellationToken);
            stored = true;
            db.ContractAttachments.Add(file);
            if (old is not null)
            {
                old.RemovedAtUtc = now;
                old.RemovedByAccountId = actorId;
                old.ReplacedByAttachmentId = file.Id;
            }
            db.AuditRecords.Add(NewAudit(actorId, contractId,
                old is null ? "CONTRACT_ATTACHMENT_ADD" : "CONTRACT_ATTACHMENT_REPLACE", now,
                old is null ? null : Snapshot(old), Snapshot(file)));
            await TouchContractAsync(contractId, now, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            if (stored) await store.DeleteAsync(file.StorageKey, CancellationToken.None);
            throw;
        }

        return new(AttachmentOutcome.Success, (await ToItemsAsync([file], cancellationToken)).Single());
    }

    // Same preconditions for every write: scope/ownership, then customer Active, then editable status.
    private async Task<AttachmentOutcome?> LockForWriteAsync(Guid actorId, Guid contractId,
        CancellationToken cancellationToken)
    {
        var scope = await scopes.GetAsync(actorId, cancellationToken);
        var known = await scope.Apply(db.Contracts.AsNoTracking())
            .SingleOrDefaultAsync(row => row.Id == contractId, cancellationToken);
        if (known is null) return AttachmentOutcome.ContractNotFound;
        if (known.OwnerAccountId != actorId) return AttachmentOutcome.Forbidden;

        var customer = await db.Customers
            .FromSqlInterpolated($"SELECT * FROM \"Customers\" WHERE \"Id\" = {known.CustomerId} FOR SHARE")
            .AsNoTracking().SingleAsync(cancellationToken);
        var contract = await db.Contracts
            .FromSqlInterpolated($"SELECT * FROM \"Contracts\" WHERE \"Id\" = {contractId} FOR UPDATE")
            .AsNoTracking().SingleAsync(cancellationToken);
        if (customer.Status != CustomerStatus.Active) return AttachmentOutcome.CustomerSuspended;
        if (!ContractStatus.IsEditable(contract.Status)) return AttachmentOutcome.NotEditable;
        return null;
    }

    private Task<int> TouchContractAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.Contracts.Where(contract => contract.Id == id).ExecuteUpdateAsync(set => set
            .SetProperty(contract => contract.Version, contract => contract.Version + 1)
            .SetProperty(contract => contract.UpdatedAtUtc, now), cancellationToken);

    private Task<ContractAttachment?> FindActiveAsync(Guid contractId, Guid fileId, CancellationToken cancellationToken) =>
        db.ContractAttachments.SingleOrDefaultAsync(file =>
            file.Id == fileId && file.ContractId == contractId && file.RemovedAtUtc == null, cancellationToken);

    private async Task<List<AttachmentItem>> ToItemsAsync(IReadOnlyList<ContractAttachment> files,
        CancellationToken cancellationToken)
    {
        var ids = files.Select(file => file.UploadedByAccountId).Distinct().ToList();
        var names = await db.UserAccounts.AsNoTracking().Where(account => ids.Contains(account.Id))
            .ToDictionaryAsync(account => account.Id, account => account.UserName, cancellationToken);
        return files.Select(file => new AttachmentItem(file.Id, file.FileName, file.ContentType, file.SizeBytes,
            file.UploadedAtUtc, file.UploadedByAccountId,
            names.TryGetValue(file.UploadedByAccountId, out var name) ? name : null, file.PaperVersion)).ToList();
    }

    // Audit never contains file bytes or the storage key.
    private static object Snapshot(ContractAttachment file) => new
    {
        attachmentId = file.Id, fileName = file.FileName, sizeBytes = file.SizeBytes
    };

    private static AuditRecord NewAudit(Guid actorId, Guid contractId, string action, DateTimeOffset now,
        object? before, object? after) => new()
    {
        Id = Guid.NewGuid(), ActorAccountId = actorId, TargetType = "Contract", TargetId = contractId,
        Action = action, OccurredAtUtc = now,
        BeforeJson = before is null ? null : JsonSerializer.Serialize(before),
        AfterJson = after is null ? null : JsonSerializer.Serialize(after)
    };
}
