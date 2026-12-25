using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Identity.Audit;

/// <summary>Stages an immutable audit entry in the caller's business transaction.</summary>
public sealed class AuditWriter(AppDbContext db, TimeProvider clock)
{
    public async Task WriteAsync(Guid? actorId, string action, string targetType, Guid targetId,
        object? before, object? after, string? reason, CancellationToken ct,
        string? documentType = null, Guid? documentId = null, Guid? instanceId = null, Guid? correlationId = null,
        Guid? signingSessionId = null)
    {
        var name = actorId is null ? "Hệ thống" : await db.UserAccounts.AsNoTracking().Where(row => row.Id == actorId)
            .Select(row => row.FullName).SingleAsync(ct);
        db.AuditRecords.Add(new AuditRecord
        {
            Id = Guid.NewGuid(), ActorAccountId = actorId, ActorDisplayName = name,
            Action = action, TargetType = targetType, TargetId = targetId, OccurredAtUtc = clock.GetUtcNow(),
            BeforeJson = before is null ? null : WorkflowJson.Serialize(before),
            AfterJson = after is null ? null : WorkflowJson.Serialize(after), Reason = reason,
            DocumentType = documentType, DocumentId = documentId, WorkflowInstanceId = instanceId,
            CorrelationId = correlationId, SigningSessionId = signingSessionId
        });
    }
}
