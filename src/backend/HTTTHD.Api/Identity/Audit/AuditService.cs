using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Identity.Audit;

/// <summary>
/// Read-only lookup of audit records (T12.2, AC-17). Records are never modified or deleted here.
/// Filters combine with AND; <c>TargetId</c> matches the record's target object or target account.
/// </summary>
public sealed class AuditService(AppDbContext db)
{
    public async Task<AuditPage> SearchAsync(AuditQuery query, CancellationToken cancellationToken = default)
    {
        var records = db.AuditRecords.AsNoTracking().AsQueryable();
        if (query.ActorId is { } actorId) records = records.Where(record => record.ActorAccountId == actorId);
        if (query.TargetId is { } targetId)
            records = records.Where(record => record.TargetId == targetId || record.TargetAccountId == targetId);
        if (!string.IsNullOrEmpty(query.Action))
        {
            var action = query.Action;
            records = records.Where(record => record.Action == action);
        }
        if (query.From is { } from) records = records.Where(record => record.OccurredAtUtc >= from);
        if (query.To is { } to) records = records.Where(record => record.OccurredAtUtc <= to);

        var total = await records.CountAsync(cancellationToken);
        var offset = ((long)query.Page - 1) * query.PageSize;
        if (offset >= total) return new AuditPage([], query.Page, query.PageSize, total);
        var rows = await records.OrderByDescending(record => record.OccurredAtUtc)
            .ThenByDescending(record => record.Id)
            .Skip((int)offset).Take(query.PageSize)
            .ToListAsync(cancellationToken);

        var accountIds = rows.SelectMany(row => new[] { row.ActorAccountId, row.TargetAccountId })
            .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
        var userNames = await db.UserAccounts.AsNoTracking().Where(account => accountIds.Contains(account.Id))
            .Select(account => new { account.Id, account.UserName, account.FullName })
            .ToDictionaryAsync(account => account.Id, cancellationToken);
        string? NameOf(Guid? id) => id is { } value && userNames.TryGetValue(value, out var name) ? name.UserName : null;
        string? FullNameOf(Guid? id) => id is { } value && userNames.TryGetValue(value, out var name) ? name.FullName : null;

        var items = rows.Select(row => new AuditItem(row.Id, row.OccurredAtUtc, row.Action, row.ActorAccountId,
            NameOf(row.ActorAccountId), row.TargetType, row.TargetId, row.TargetAccountId,
            NameOf(row.TargetAccountId), row.BeforeJson, row.AfterJson, row.Reason, row.ActorDisplayName ?? FullNameOf(row.ActorAccountId),
            row.DocumentType, row.DocumentId, row.WorkflowInstanceId, row.CorrelationId, row.SigningSessionId)).ToList();
        return new AuditPage(items, query.Page, query.PageSize, total);
    }
}
