using System.Text.Json;
using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Workflow;

public sealed record WorkflowEvent(Guid EventId, string EventType, int SchemaVersion, DateTimeOffset OccurredAtUtc,
    string DocumentType, Guid DocumentId, int DocumentVersion, JsonElement Payload);

/// <summary>
/// Consumers persist their effect and the unique (Code, EventId) receipt atomically. Delivery may repeat
/// after a crash or a later consumer failure. Cancellation must be honored within the five-minute lease.
/// </summary>
public interface IWorkflowEventConsumer
{
    string Code { get; }
    IReadOnlySet<string> EventTypes { get; }
    Task ConsumeAsync(WorkflowEvent envelope, CancellationToken ct);
}

public sealed class WorkflowOutboxDispatcher(AppDbContext db, IEnumerable<IWorkflowEventConsumer> registered,
    TimeProvider clock, ILogger<WorkflowOutboxDispatcher> logger)
{
    public async Task<bool> DispatchOneAsync(CancellationToken ct)
    {
        var consumers = registered.ToList();
        if (consumers.Select(consumer => consumer.Code).Distinct(StringComparer.Ordinal).Count() != consumers.Count)
            throw new InvalidOperationException("Workflow consumer codes must be unique.");
        var types = consumers.SelectMany(consumer => consumer.EventTypes).Distinct().ToArray();
        if (types.Length == 0) return false;
        var now = clock.GetUtcNow();
        OutboxMessage? message;
        var leaseId = Guid.NewGuid();
        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            var rows = await db.OutboxMessages.FromSqlInterpolated($"""
                SELECT * FROM "OutboxMessages"
                WHERE "ProcessedAtUtc" IS NULL AND "NextAttemptAtUtc" <= {now}
                  AND ("LeaseUntilUtc" IS NULL OR "LeaseUntilUtc" <= {now})
                  AND "EventType" = ANY({types})
                ORDER BY "OccurredAtUtc", "Id"
                LIMIT 1 FOR UPDATE SKIP LOCKED
                """).ToListAsync(ct);
            message = rows.SingleOrDefault();
            if (message is null) return false;
            message.LeaseId = leaseId;
            message.LeaseUntilUtc = now.AddMinutes(5);
            message.Attempts++;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        try
        {
            var envelope = new WorkflowEvent(message.Id, message.EventType, message.SchemaVersion, message.OccurredAtUtc,
                message.DocumentType, message.DocumentId, message.DocumentVersion, WorkflowJson.Element(message.PayloadJson));
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(4));
            foreach (var consumer in consumers.Where(consumer => consumer.EventTypes.Contains(message.EventType)))
                await consumer.ConsumeAsync(envelope, timeout.Token);
            await db.OutboxMessages.Where(row => row.Id == message.Id && row.LeaseId == leaseId)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.ProcessedAtUtc, clock.GetUtcNow())
                    .SetProperty(row => row.LeaseId, (Guid?)null).SetProperty(row => row.LeaseUntilUtc, (DateTimeOffset?)null)
                    .SetProperty(row => row.LastError, (string?)null), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception error)
        {
            logger.LogWarning(error, "Workflow event {EventId} delivery failed on attempt {Attempt}", message.Id, message.Attempts);
            // Keep credentials and consumer payload details out of the persisted operational error.
            var diagnostic = error.GetType().Name;
            var retryAt = clock.GetUtcNow().AddSeconds(Math.Min(3600, 5 * Math.Pow(2, Math.Min(message.Attempts, 10))));
            await db.OutboxMessages.Where(row => row.Id == message.Id && row.LeaseId == leaseId)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.LastError, diagnostic)
                    .SetProperty(row => row.NextAttemptAtUtc, retryAt).SetProperty(row => row.LeaseId, (Guid?)null)
                    .SetProperty(row => row.LeaseUntilUtc, (DateTimeOffset?)null), ct);
        }
        return true;
    }
}

public sealed class WorkflowOutboxWorker(IServiceScopeFactory scopes, ILogger<WorkflowOutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var dispatched = await scope.ServiceProvider.GetRequiredService<WorkflowOutboxDispatcher>().DispatchOneAsync(stoppingToken);
                if (!dispatched) await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception error)
            {
                logger.LogError(error, "Workflow outbox polling failed");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
