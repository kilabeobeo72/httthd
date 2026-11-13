using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HTTTHD.Tests.Identity.Audit;

// T12.2 lookup against PostgreSQL. Set HTTTHD_TEST_POSTGRES to run (CI sets it).
public sealed class AuditLookupPostgresTests
{
    private static readonly IdentityBootstrapOptions Bootstrap =
        new("admin", "admin@example.com", "System Admin", "123456789012", "0123456789", "StrongPass1");
    private static readonly DateTimeOffset Day = new(2026, 11, 10, 8, 0, 0, TimeSpan.Zero);

    private static AuditQuery Q(int page = 1, int size = 20, Guid? actor = null, Guid? target = null,
        string? action = null, DateTimeOffset? from = null, DateTimeOffset? to = null) =>
        new(page, size, actor, target, action, from, to);

    private static AuditRecord Rec(string action, DateTimeOffset at, Guid? actor, Guid? target) => new()
    {
        Id = Guid.NewGuid(), Action = action, OccurredAtUtc = at, ActorAccountId = actor,
        TargetAccountId = target, TargetType = "UserAccount", TargetId = target,
    };

    [PostgresFact]
    public async Task ResultsAreNewestFirstWithUserNamesAndPaging()
    {
        await WithDatabaseAsync(async (db, service, adminId) =>
        {
            db.AuditRecords.RemoveRange(db.AuditRecords);
            for (var i = 0; i < 5; i++) db.AuditRecords.Add(Rec("USER_LOCK", Day.AddMinutes(i), adminId, adminId));
            await db.SaveChangesAsync();

            var first = await service.SearchAsync(Q(page: 1, size: 2));
            var last = await service.SearchAsync(Q(page: 3, size: 2));

            Assert.Equal(5, first.TotalCount);
            Assert.Equal(2, first.Items.Count);
            Assert.Equal(Day.AddMinutes(4), first.Items[0].OccurredAtUtc);
            Assert.Equal(Day.AddMinutes(3), first.Items[1].OccurredAtUtc);
            Assert.Equal("admin", first.Items[0].ActorUserName);
            Assert.Equal("admin", first.Items[0].TargetUserName);
            Assert.Single(last.Items);
            Assert.Equal(Day, last.Items[0].OccurredAtUtc);
        });
    }

    [PostgresFact]
    public async Task FiltersByActorTargetActionAndTimeRangeCombineWithAnd()
    {
        await WithDatabaseAsync(async (db, service, adminId) =>
        {
            var other = Guid.NewGuid();
            db.AuditRecords.RemoveRange(db.AuditRecords);
            db.AuditRecords.AddRange(
                Rec("USER_LOCK", Day, adminId, adminId),
                Rec("USER_UNLOCK", Day.AddHours(1), adminId, adminId),
                Rec("USER_LOCK", Day.AddHours(2), null, adminId));
            await db.SaveChangesAsync();

            Assert.Equal(2, (await service.SearchAsync(Q(actor: adminId))).TotalCount);
            Assert.Equal(3, (await service.SearchAsync(Q(target: adminId))).TotalCount);
            Assert.Equal(0, (await service.SearchAsync(Q(target: other))).TotalCount);
            Assert.Equal(2, (await service.SearchAsync(Q(action: "USER_LOCK"))).TotalCount);
            Assert.Equal(1, (await service.SearchAsync(Q(actor: adminId, action: "USER_LOCK"))).TotalCount);
            var window = await service.SearchAsync(Q(from: Day.AddMinutes(30), to: Day.AddHours(1)));
            Assert.Equal(1, window.TotalCount);
            Assert.Equal("USER_UNLOCK", window.Items[0].Action);
        });
    }

    [PostgresFact]
    public async Task RecordWithoutActorShowsNullNameAndLookupNeverChangesData()
    {
        await WithDatabaseAsync(async (db, service, adminId) =>
        {
            var before = await db.AuditRecords.CountAsync();

            var page = await service.SearchAsync(Q(action: "ADMIN_BOOTSTRAPPED"));

            Assert.Single(page.Items);
            Assert.Null(page.Items[0].ActorAccountId);
            Assert.Null(page.Items[0].ActorUserName);
            Assert.Equal(before, await db.AuditRecords.CountAsync());
        });
    }

    [PostgresFact]
    public async Task PageBeyondResultCountReturnsEmptyWithoutOverflow()
    {
        await WithDatabaseAsync(async (_, service, _) =>
        {
            var page = await service.SearchAsync(Q(page: int.MaxValue, size: 100));

            Assert.Empty(page.Items);
            Assert.Equal(int.MaxValue, page.Page);
            Assert.Equal(1, page.TotalCount);
        });
    }

    private static async Task WithDatabaseAsync(Func<AppDbContext, AuditService, Guid, Task> run)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")) { Database = "postgres" };
        var name = "httthd_audit_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(connection.ConnectionString);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin))
            await create.ExecuteNonQueryAsync();
        try
        {
            connection.Database = name;
            await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(connection.ConnectionString).Options);
            await db.Database.MigrateAsync();
            await new IdentitySeeder(db).SeedAsync(Bootstrap);
            var adminId = (await db.UserAccounts.AsNoTracking().SingleAsync(a => a.IsBootstrapAdmin)).Id;
            await run(db, new AuditService(db), adminId);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
