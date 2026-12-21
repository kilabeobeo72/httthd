using System.Text.Json;
using HTTTHD.Api.Data;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Common;

public sealed class IdempotentCommandExecutor(AppDbContext db, TimeProvider clock)
{
    public async Task<T> ExecuteAsync<T>(Guid actor, Guid key, object request, Func<Task> authorize,
        Func<Task<T>> execute, CancellationToken ct)
    {
        if (key == Guid.Empty) throw WorkflowException.Invalid("idempotencyKey", "REQUIRED_UUID");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var lockName = $"workflow-command:{actor}:{key}";
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockName}, 0))", ct);
        await authorize();
        var json = WorkflowJson.Serialize(request);
        var previous = await db.WorkflowCommands.AsNoTracking().SingleOrDefaultAsync(row => row.ActorId == actor && row.Key == key, ct);
        if (previous is not null)
        {
            if (previous.RequestJson != json) throw WorkflowException.Conflict("IDEMPOTENCY_KEY_REUSED");
            return JsonSerializer.Deserialize<T>(previous.ResponseJson, WorkflowJson.Options)!;
        }
        var result = await execute();
        db.WorkflowCommands.Add(new WorkflowCommand
        {
            Id = Guid.NewGuid(), ActorId = actor, Key = key, RequestJson = json,
            ResponseJson = WorkflowJson.Serialize(result!), OccurredAtUtc = clock.GetUtcNow()
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return result;
    }
}
