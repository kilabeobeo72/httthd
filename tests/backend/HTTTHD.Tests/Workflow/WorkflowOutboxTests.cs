using HTTTHD.Api.Data;
using HTTTHD.Api.Workflow;
using HTTTHD.Tests.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace HTTTHD.Tests.Workflow;

public sealed class WorkflowOutboxTests
{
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
}
