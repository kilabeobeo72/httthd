using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Authentication;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HTTTHD.Tests.Identity;

public sealed class AuthPostgresIntegrationTests
{
    private static readonly IdentityBootstrapOptions Bootstrap =
        new("admin", "admin@example.com", "System Admin", "123456789012", "0123456789", "StrongPass1");
    private static readonly AuthSessionOptions SessionOptions = new(
        TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromMinutes(30));

    [PostgresFact]
    public async Task SeededAdminUsesUsernameOrEmailAndStoresOnlyTokenHash()
    {
        await WithDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            var clock = new ManualClock(DateTimeOffset.UtcNow);
            var service = CreateService(db, clock);

            var byName = await service.LoginAsync(new LoginCommand(" ADMIN ", "StrongPass1", true));
            Assert.Equal(LoginStatus.Success, byName.Status);
            Assert.Equal(AuthSessionKind.Restricted, byName.Session!.Kind);
            Assert.False(byName.Session.Remembered);
            Assert.Equal(clock.GetUtcNow().AddMinutes(30), byName.Session.ExpiresAtUtc);
            Assert.Equal(SessionStatus.Valid, (await service.GetSessionAsync(byName.Token)).Status);

            var byEmail = await service.LoginAsync(new LoginCommand("ADMIN@EXAMPLE.COM", "StrongPass1", false));
            Assert.Equal(LoginStatus.Success, byEmail.Status);
            Assert.Equal(byName.Session.AccountId, byEmail.Session!.AccountId);
            Assert.Equal(2, await db.AuthSessions.CountAsync());
            var stored = await db.AuthSessions.Select(session => session.TokenHash).ToListAsync();
            Assert.All(stored, hash =>
            {
                Assert.Equal(64, hash.Length);
                Assert.NotEqual(byName.Token, hash);
                Assert.NotEqual(byEmail.Token, hash);
            });
            Assert.Equal(2, await db.AuditRecords.CountAsync(audit => audit.Action == "LOGIN_SUCCEEDED"));
            var audit = await db.AuditRecords.AsNoTracking().ToListAsync();
            var auditDetails = string.Join("|", audit.Select(record =>
                (record.BeforeJson ?? "") + (record.AfterJson ?? "") + (record.Reason ?? "")));
            Assert.DoesNotContain("StrongPass1", auditDetails);
            Assert.DoesNotContain(byName.Token!, auditDetails);
            Assert.DoesNotContain(byEmail.Token!, auditDetails);
            Assert.DoesNotContain(stored[0], auditDetails);

            clock.Advance(TimeSpan.FromMinutes(30));
            Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(byName.Token)).Status);
        });
    }

    [PostgresFact]
    public async Task ChangePasswordRevokesAllSessionsAndEnablesNormalEightHourAndSevenDayLogin()
    {
        await WithDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            var clock = new ManualClock(DateTimeOffset.UtcNow);
            var service = CreateService(db, clock);
            var first = await service.LoginAsync(new LoginCommand("admin", "StrongPass1", false));
            var second = await service.LoginAsync(new LoginCommand("admin@example.com", "StrongPass1", false));

            Assert.Equal(ChangePasswordStatus.Success,
                await service.ChangePasswordAsync(first.Token, "StrongPass1", "NewStrongPass2"));
            Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(first.Token)).Status);
            Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(second.Token)).Status);
            Assert.False((await db.UserAccounts.SingleAsync()).RequiresPasswordChange);
            Assert.Equal(2, await db.AuthSessions.CountAsync(session => session.RevokedAtUtc != null));
            Assert.Equal(1, await db.AuditRecords.CountAsync(audit => audit.Action == "PASSWORD_CHANGED"));
            Assert.Equal(LoginStatus.InvalidCredentials,
                (await service.LoginAsync(new LoginCommand("admin", "StrongPass1", false))).Status);

            var standard = await service.LoginAsync(new LoginCommand("admin", "NewStrongPass2", false));
            var remembered = await service.LoginAsync(new LoginCommand("admin", "NewStrongPass2", true));
            Assert.Equal(AuthSessionKind.Normal, standard.Session!.Kind);
            Assert.Equal(clock.GetUtcNow().AddHours(8), standard.Session.ExpiresAtUtc);
            Assert.Equal(clock.GetUtcNow().AddDays(7), remembered.Session!.ExpiresAtUtc);
            Assert.True(remembered.Session.Remembered);
            Assert.True(await service.LogoutAsync(standard.Token));
            Assert.False(await service.LogoutAsync(standard.Token));
            Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(standard.Token)).Status);
            Assert.Equal(SessionStatus.Valid, (await service.GetSessionAsync(remembered.Token)).Status);
            clock.Advance(TimeSpan.FromDays(7));
            Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(remembered.Token)).Status);
        });
    }

    [PostgresFact]
    public async Task ConcurrentPasswordChangesCommitOnlyOnce()
    {
        await WithDatabaseAsync(async connectionString =>
        {
            var clock = new ManualClock(DateTimeOffset.UtcNow);
            await using var firstDb = CreateContext(connectionString);
            await using var secondDb = CreateContext(connectionString);
            var firstService = CreateService(firstDb, clock);
            var secondService = CreateService(secondDb, clock);
            var login = await firstService.LoginAsync(new LoginCommand("admin", "StrongPass1", false));

            var outcomes = await Task.WhenAll(
                firstService.ChangePasswordAsync(login.Token, "StrongPass1", "ChangedPass1"),
                secondService.ChangePasswordAsync(login.Token, "StrongPass1", "ChangedPass2"));

            Assert.Equal(1, outcomes.Count(outcome => outcome == ChangePasswordStatus.Success));
            Assert.Equal(1, outcomes.Count(outcome => outcome == ChangePasswordStatus.InvalidSession));
            await using var check = CreateContext(connectionString);
            Assert.Equal(1, await check.AuditRecords.CountAsync(audit => audit.Action == "PASSWORD_CHANGED"));
            Assert.True(await check.AuthSessions.AllAsync(session => session.RevokedAtUtc != null));
        });
    }

    [PostgresFact]
    public async Task AuditFailureRollsBackPasswordChangeAndSessionRevocation()
    {
        await WithDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            var clock = new ManualClock(DateTimeOffset.UtcNow);
            var service = CreateService(db, clock);
            var login = await service.LoginAsync(new LoginCommand("admin", "StrongPass1", false));
            var beforeHash = (await db.UserAccounts.SingleAsync()).PasswordHash;
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION reject_password_audit() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NEW."Action" = 'PASSWORD_CHANGED' THEN RAISE EXCEPTION 'audit unavailable'; END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER reject_password_audit BEFORE INSERT ON "AuditRecords"
                FOR EACH ROW EXECUTE FUNCTION reject_password_audit();
                """);

            await Assert.ThrowsAnyAsync<Exception>(() => service.ChangePasswordAsync(
                login.Token, "StrongPass1", "NewStrongPass2"));

            await using var check = CreateContext(connectionString);
            var account = await check.UserAccounts.SingleAsync();
            Assert.Equal(beforeHash, account.PasswordHash);
            Assert.True(account.RequiresPasswordChange);
            Assert.Equal(0, await check.AuditRecords.CountAsync(audit => audit.Action == "PASSWORD_CHANGED"));
            Assert.Equal(0, await check.AuthSessions.CountAsync(session => session.RevokedAtUtc != null));
            Assert.Equal(SessionStatus.Valid, (await CreateService(check, clock).GetSessionAsync(login.Token)).Status);
        });
    }

    [PostgresFact]
    public async Task AuditFailureRollsBackNewLoginSession()
    {
        await WithDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION reject_login_audit() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NEW."Action" = 'LOGIN_SUCCEEDED' THEN RAISE EXCEPTION 'audit unavailable'; END IF;
                    RETURN NEW;
                END $$;
                CREATE TRIGGER reject_login_audit BEFORE INSERT ON "AuditRecords"
                FOR EACH ROW EXECUTE FUNCTION reject_login_audit();
                """);

            var service = CreateService(db, new ManualClock(DateTimeOffset.UtcNow));
            await Assert.ThrowsAnyAsync<Exception>(() =>
                service.LoginAsync(new LoginCommand("admin", "StrongPass1", false)));

            await using var check = CreateContext(connectionString);
            Assert.Equal(0, await check.AuthSessions.CountAsync());
            Assert.Equal(0, await check.AuditRecords.CountAsync(audit => audit.Action == "LOGIN_SUCCEEDED"));
        });
    }

    [PostgresFact]
    public async Task StoreRechecksLockBeforeCreatingSession()
    {
        await WithDatabaseAsync(async connectionString =>
        {
            await using var lookupDb = CreateContext(connectionString);
            var store = new EfAuthStore(lookupDb);
            var account = await store.FindAccountByUserNameAsync("admin");
            await using (var lockDb = CreateContext(connectionString))
            {
                await lockDb.UserAccounts.ExecuteUpdateAsync(setters => setters.SetProperty(user => user.IsLocked, true));
            }

            var now = DateTimeOffset.UtcNow;
            var created = await store.TryCreateSessionAsync(new AuthSessionRecord(
                Guid.NewGuid(), account!.Id, new string('A', 64), AuthSessionKind.Restricted,
                false, now, now.AddMinutes(30)), account.PasswordHash);

            Assert.False(created);
            Assert.Equal(0, await lookupDb.AuthSessions.CountAsync());
            Assert.Equal(0, await lookupDb.AuditRecords.CountAsync(audit => audit.Action == "LOGIN_SUCCEEDED"));
        });
    }

    private static AuthService CreateService(AppDbContext db, TimeProvider clock) =>
        new(new EfAuthStore(db), new PasswordHashService(), clock, SessionOptions);

    private static AppDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);

    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan span) => _now = _now.Add(span);
    }

    private static async Task WithDatabaseAsync(Func<string, Task> run)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")) { Database = "postgres" };
        var name = "httthd_auth_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(connection.ConnectionString);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin))
            await create.ExecuteNonQueryAsync();
        try
        {
            connection.Database = name;
            await using (var db = CreateContext(connection.ConnectionString))
            {
                await db.Database.MigrateAsync();
                await new IdentitySeeder(db).SeedAsync(Bootstrap);
            }
            await run(connection.ConnectionString);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
