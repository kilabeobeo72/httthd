using HTTTHD.Api.Data;
using HTTTHD.Api.Workflow;
using HTTTHD.Tests.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace HTTTHD.Tests.Workflow;

public sealed class WorkflowOutboxTests
{
    [PostgresFact]
    public Task Expired_lease_after_consumer_commit_replays_without_duplicate_durable_effects() => ApiHarness.WithApiAsync(async api =>
    {
        await api.Db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "TestConsumerReceipts" ("ConsumerCode" text, "EventId" uuid, PRIMARY KEY ("ConsumerCode", "EventId"));
            CREATE TABLE "TestConsumerEffects" ("Id" bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY, "EventId" uuid);
            """);
        var clock = new TestClock();
        var message = NewMessage(clock.GetUtcNow());
        message.LeaseId = Guid.NewGuid();
        message.LeaseUntilUtc = clock.GetUtcNow().AddMinutes(5);
        message.Attempts = 1;
        api.Db.OutboxMessages.Add(message);
        await api.Db.SaveChangesAsync();
        var connectionString = api.Db.Database.GetConnectionString()!;
        var originalConsumer = new DurableConsumer(connectionString);
        await originalConsumer.ConsumeAsync(new WorkflowEvent(message.Id, message.EventType, 1, message.OccurredAtUtc,
            message.DocumentType, message.DocumentId, message.DocumentVersion, WorkflowJson.Element("{}")), default);
        // The first process died after committing its effect and before acknowledging the outbox lease.
        await using (var db = Context(api.Db))
            Assert.False(await Dispatcher(db, [new DurableConsumer(connectionString)], clock).DispatchOneAsync(default));
        clock.Advance(TimeSpan.FromMinutes(6));
        await using (var db = Context(api.Db))
            Assert.True(await Dispatcher(db, [new DurableConsumer(connectionString)], clock).DispatchOneAsync(default));
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var count = new NpgsqlCommand("SELECT count(*) FROM \"TestConsumerEffects\"", connection);
        Assert.Equal(1L, await count.ExecuteScalarAsync());
        var delivered = await api.Db.OutboxMessages.AsNoTracking().SingleAsync();
        Assert.Equal(2, delivered.Attempts);
        Assert.NotNull(delivered.ProcessedAtUtc);
    });
    [PostgresFact]
    public Task Missing_consumer_keeps_events_pending_and_failure_retries_after_restart() => ApiHarness.WithApiAsync(async api =>
    {
        var now = new TestClock();
        var message = NewMessage(now.GetUtcNow());
        api.Db.OutboxMessages.Add(message);
        await api.Db.SaveChangesAsync();
        await using (var db = Context(api.Db))
        {
            Assert.False(await Dispatcher(db, [], now).DispatchOneAsync(CancellationToken.None));
        }
        var consumer = new Consumer { FailOnce = true };
        await using (var db = Context(api.Db))
            Assert.True(await Dispatcher(db, [consumer], now).DispatchOneAsync(CancellationToken.None));
        var failed = await api.Db.OutboxMessages.AsNoTracking().SingleAsync();
        Assert.Null(failed.ProcessedAtUtc);
        Assert.Equal(1, failed.Attempts);
        Assert.NotNull(failed.LastError);
        now.Advance(TimeSpan.FromHours(1));
        await using (var db = Context(api.Db))
            Assert.True(await Dispatcher(db, [consumer], now).DispatchOneAsync(CancellationToken.None));
        Assert.NotNull((await api.Db.OutboxMessages.AsNoTracking().SingleAsync()).ProcessedAtUtc);
        Assert.Contains(message.Id, consumer.Effects);
    });

    [PostgresFact]
    public Task Concurrent_workers_claim_one_delivery_and_preserve_the_event_id() => ApiHarness.WithApiAsync(async api =>
    {
        var clock = new TestClock();
        var message = NewMessage(clock.GetUtcNow());
        api.Db.OutboxMessages.Add(message);
        await api.Db.SaveChangesAsync();
        var consumer = new Consumer();
        await using var first = Context(api.Db);
        await using var second = Context(api.Db);
        var results = await Task.WhenAll(Dispatcher(first, [consumer], clock).DispatchOneAsync(CancellationToken.None),
            Dispatcher(second, [consumer], clock).DispatchOneAsync(CancellationToken.None));
        Assert.Single(results, result => result);
        Assert.Equal(message.Id, Assert.Single(consumer.Effects));
    });

    private static WorkflowOutboxDispatcher Dispatcher(AppDbContext db, IEnumerable<IWorkflowEventConsumer> consumers,
        TimeProvider clock) => new(db, consumers, clock, NullLogger<WorkflowOutboxDispatcher>.Instance);

    private static OutboxMessage NewMessage(DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(), EventType = "DocumentApproved", DocumentType = "Contract", DocumentId = Guid.NewGuid(),
        DocumentVersion = 3, PayloadJson = "{}", OccurredAtUtc = now, NextAttemptAtUtc = now
    };

    internal static AppDbContext Context(AppDbContext db) => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(db.Database.GetConnectionString()).Options);

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan elapsed) => now += elapsed;
    }

    private sealed class Consumer : IWorkflowEventConsumer
    {
        public string Code => "test-notifications";
        public IReadOnlySet<string> EventTypes { get; } = new HashSet<string> { "DocumentApproved" };
        public HashSet<Guid> Effects { get; } = [];
        public bool FailOnce { get; set; }
        public Task ConsumeAsync(WorkflowEvent envelope, CancellationToken ct)
        {
            if (FailOnce)
            {
                FailOnce = false;
                throw new InvalidOperationException("Temporary consumer failure");
            }
            lock (Effects) Effects.Add(envelope.EventId);
            return Task.CompletedTask;
        }
    }

    private sealed class DurableConsumer(string connectionString) : IWorkflowEventConsumer
    {
        public string Code => "durable-test";
        public IReadOnlySet<string> EventTypes { get; } = new HashSet<string> { "DocumentApproved" };
        public async Task ConsumeAsync(WorkflowEvent envelope, CancellationToken ct)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = await connection.BeginTransactionAsync(ct);
            await using var receipt = new NpgsqlCommand("""
                INSERT INTO "TestConsumerReceipts" ("ConsumerCode", "EventId") VALUES (@code, @id) ON CONFLICT DO NOTHING
                """, connection, transaction);
            receipt.Parameters.AddWithValue("code", Code);
            receipt.Parameters.AddWithValue("id", envelope.EventId);
            if (await receipt.ExecuteNonQueryAsync(ct) == 1)
            {
                await using var effect = new NpgsqlCommand("INSERT INTO \"TestConsumerEffects\" (\"EventId\") VALUES (@id)", connection, transaction);
                effect.Parameters.AddWithValue("id", envelope.EventId);
                await effect.ExecuteNonQueryAsync(ct);
            }
            await transaction.CommitAsync(ct);
        }
    }
}
