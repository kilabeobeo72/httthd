using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HTTTHD.Tests.Identity;

public sealed class IdentitySeedTests
{
    private static readonly IdentityBootstrapOptions Bootstrap =
        new("admin", "admin@example.com", "System Admin", "123456789012", "0123456789", "StrongPass1");
    private static readonly IdentityDemoSeedOptions Demo = new(true, "DemoPass1");

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task DemoSeedCreatesOneLoginAccountPerBusinessRoleAndLockedFixture()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            await db.Database.MigrateAsync();
            await new IdentitySeeder(db).SeedAsync(Bootstrap, Demo);

            Assert.Equal(7, await db.UserAccounts.CountAsync());
            Assert.Equal(7, await db.AuditRecords.CountAsync());
            foreach (var code in new[] { "SALES", "OPERATIONS", "ACCOUNTING", "LEGAL", "BOD" })
            {
                var account = await db.UserAccounts.SingleAsync(a => a.UserName == $"demo.{code.ToLowerInvariant()}");
                Assert.False(account.IsBootstrapAdmin);
                Assert.False(account.IsLocked);
                Assert.True(account.RequiresPasswordChange);
                Assert.EndsWith("@example.test", account.Email);
                Assert.NotEqual(Demo.Password, account.PasswordHash);
                Assert.NotEqual(PasswordVerificationResult.Failed,
                    new PasswordHasher<object>().VerifyHashedPassword(new object(), account.PasswordHash,
                        Demo.Password!));
                var assigned = await (from link in db.UserRoles
                    join role in db.Roles on link.RoleId equals role.Id
                    where link.UserAccountId == account.Id
                    select role.Code).ToListAsync();
                Assert.Equal(new[] { code }, assigned);
            }

            var locked = await db.UserAccounts.SingleAsync(a => a.UserName == "demo.locked");
            Assert.True(locked.IsLocked);
            Assert.True(locked.RequiresPasswordChange);
            Assert.False(locked.IsBootstrapAdmin);
            Assert.Equal("SALES", await (from link in db.UserRoles
                join role in db.Roles on link.RoleId equals role.Id
                where link.UserAccountId == locked.Id
                select role.Code).SingleAsync());
        });
    }

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task DemoSeedIsOptInAndRerunDoesNotRestoreAccountChanges()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using (var db = CreateContext(connectionString))
            {
                await db.Database.MigrateAsync();
                await new IdentitySeeder(db).SeedAsync(Bootstrap);
                Assert.Equal(1, await db.UserAccounts.CountAsync());
                await new IdentitySeeder(db).SeedAsync(Bootstrap, Demo);
                var sales = await db.UserAccounts.SingleAsync(a => a.UserName == "demo.sales");
                sales.PasswordHash = "changed-hash";
                sales.IsLocked = true;
                var locked = await db.UserAccounts.SingleAsync(a => a.UserName == "demo.locked");
                locked.IsLocked = false;
                var salesRole = await db.Roles.Where(r => r.Code == "SALES").Select(r => r.Id).SingleAsync();
                db.UserRoles.Remove(await db.UserRoles.SingleAsync(link =>
                    link.UserAccountId == sales.Id && link.RoleId == salesRole));
                await db.SaveChangesAsync();
            }

            await using var rerun = CreateContext(connectionString);
            await new IdentitySeeder(rerun).SeedAsync(new IdentityBootstrapOptions(
                null, null, null, null, null, null), new IdentityDemoSeedOptions(true, "DemoPass2"));
            Assert.Equal(7, await rerun.UserAccounts.CountAsync());
            Assert.Equal(7, await rerun.AuditRecords.CountAsync());
            var changed = await rerun.UserAccounts.SingleAsync(a => a.UserName == "demo.sales");
            Assert.Equal("changed-hash", changed.PasswordHash);
            Assert.True(changed.IsLocked);
            Assert.False(await rerun.UserRoles.AnyAsync(link => link.UserAccountId == changed.Id));
            Assert.False((await rerun.UserAccounts.SingleAsync(a => a.UserName == "demo.locked")).IsLocked);
        });
    }

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task DemoSeedRejectsConflictingUsernameWithoutCreatingOtherDemoAccounts()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            await db.Database.MigrateAsync();
            await new IdentitySeeder(db).SeedAsync(Bootstrap);
            db.UserAccounts.Add(Account("demo.sales", "unrelated@example.test", "000000009001", "0000090001"));
            await db.SaveChangesAsync();

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new IdentitySeeder(db).SeedAsync(Bootstrap, Demo));
            Assert.Contains("demo.sales", error.Message);
            Assert.Equal(2, await db.UserAccounts.CountAsync());
        });
    }

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task DemoSeedRejectsIdentifierOwnedByAnotherUsername()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            await db.Database.MigrateAsync();
            await new IdentitySeeder(db).SeedAsync(Bootstrap);
            db.UserAccounts.Add(Account("unrelated", "demo.sales@example.test", "000000009001", "0000090001"));
            await db.SaveChangesAsync();

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new IdentitySeeder(db).SeedAsync(Bootstrap, Demo));
            Assert.Contains("demo.sales", error.Message);
            Assert.Equal(2, await db.UserAccounts.CountAsync());
        });
    }

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task InvalidDemoPasswordDoesNotPartiallySeed()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            await db.Database.MigrateAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new IdentitySeeder(db).SeedAsync(Bootstrap, new IdentityDemoSeedOptions(true, "weak")));
            Assert.Equal(0, await db.Roles.CountAsync());
            Assert.Equal(0, await db.UserAccounts.CountAsync());
        });
    }

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task MigrationRejectsAmbiguousIdentifiersAndRememberedRestrictedSession()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using (var db = CreateContext(connectionString))
            {
                await db.Database.MigrateAsync();
                db.UserAccounts.Add(Account("cuong", "cuong@example.com", "123456789012", "0123456789"));
                await db.SaveChangesAsync();
            }

            await AssertAccountRejectedAsync(connectionString,
                Account("CUONG", "other@example.com", "123456789013", "0123456788"));
            await AssertAccountRejectedAsync(connectionString,
                Account("other", "CUONG@example.com", "123456789014", "0123456787"));
            await AssertAccountRejectedAsync(connectionString,
                Account("bad@name", "new@example.com", "123456789015", "0123456786"));

            await using var sessionDb = CreateContext(connectionString);
            var accountId = await sessionDb.UserAccounts.Select(account => account.Id).SingleAsync();
            sessionDb.AuthSessions.Add(new AuthSession
            {
                Id = Guid.NewGuid(), UserAccountId = accountId, TokenHash = new string('A', 64),
                Kind = "Restricted", Remembered = true, CreatedAtUtc = DateTimeOffset.UtcNow,
                ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(30)
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => sessionDb.SaveChangesAsync());
        });
    }

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task FreshSeedCreatesCatalogAndHashedBootstrapAdmin()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            await db.Database.MigrateAsync();
            await new IdentitySeeder(db).SeedAsync(Bootstrap);

            Assert.Equal(6, await db.Roles.CountAsync());
            Assert.Equal(35, await db.Permissions.CountAsync());
            Assert.Equal(73, await db.RolePermissions.CountAsync());
            Assert.Equal(1, await db.UserAccounts.CountAsync());
            var account = await db.UserAccounts.SingleAsync();
            Assert.True(account.IsBootstrapAdmin);
            Assert.True(account.RequiresPasswordChange);
            Assert.NotEqual(Bootstrap.Password, account.PasswordHash);
            Assert.NotEqual(PasswordVerificationResult.Failed,
                new PasswordHasher<object>().VerifyHashedPassword(new object(), account.PasswordHash,
                    Bootstrap.Password!));
            Assert.Equal("ADMIN_BOOTSTRAPPED", (await db.AuditRecords.SingleAsync()).Action);
            Assert.True(await db.UserRoles.AnyAsync(link => link.UserAccountId == account.Id));
            var salesId = await db.Roles.Where(role => role.Code == "SALES").Select(role => role.Id).SingleAsync();
            var manageCustomerId = await db.Permissions.Where(permission => permission.Code == "CUSTOMER_MANAGE")
                .Select(permission => permission.Id).SingleAsync();
            Assert.True(await db.RolePermissions.AnyAsync(link => link.RoleId == salesId &&
                link.PermissionId == manageCustomerId));
            Assert.True(await db.Permissions.Where(permission => permission.Code == "APPROVAL_ACTION")
                .Select(permission => permission.RequiresContext).SingleAsync());
        });
    }

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task ReseedDoesNotRestoreRemovedGrantOrOverwriteChangedPassword()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using (var db = CreateContext(connectionString))
            {
                await db.Database.MigrateAsync();
                await new IdentitySeeder(db).SeedAsync(Bootstrap);
                var admin = await db.UserAccounts.SingleAsync();
                admin.PasswordHash = "changed-hash";
                var roleId = await db.Roles.Where(role => role.Code == "ADMIN").Select(role => role.Id).SingleAsync();
                var permissionId = await db.Permissions.Where(permission => permission.Code == "PRICELIST_VIEW")
                    .Select(permission => permission.Id).SingleAsync();
                var grant = await db.RolePermissions.SingleAsync(link => link.RoleId == roleId &&
                    link.PermissionId == permissionId);
                db.RolePermissions.Remove(grant);
                await db.SaveChangesAsync();
            }

            await using var rerun = CreateContext(connectionString);
            await new IdentitySeeder(rerun).SeedAsync(new IdentityBootstrapOptions(
                null, null, null, null, null, null));
            Assert.Equal(6, await rerun.Roles.CountAsync());
            Assert.Equal(35, await rerun.Permissions.CountAsync());
            Assert.Equal(1, await rerun.UserAccounts.CountAsync());
            Assert.Equal("changed-hash", (await rerun.UserAccounts.SingleAsync()).PasswordHash);
            Assert.False(await rerun.RolePermissions.AnyAsync(link =>
                rerun.Roles.Any(role => role.Id == link.RoleId && role.Code == "ADMIN") &&
                rerun.Permissions.Any(permission => permission.Id == link.PermissionId &&
                    permission.Code == "PRICELIST_VIEW")));
            Assert.Equal(1, await rerun.AuditRecords.CountAsync());
        });
    }

    [PostgresFact]
    [Trait("Category", "PostgreSQL")]
    public async Task MissingBootstrapConfigurationDoesNotPartiallySeed()
    {
        await WithTemporaryDatabaseAsync(async connectionString =>
        {
            await using var db = CreateContext(connectionString);
            await db.Database.MigrateAsync();
            await Assert.ThrowsAsync<InvalidOperationException>(() => new IdentitySeeder(db).SeedAsync(
                new IdentityBootstrapOptions(null, null, null, null, null, null)));
            Assert.Equal(0, await db.Roles.CountAsync());
            Assert.Equal(0, await db.UserAccounts.CountAsync());
        });
    }

    private static AppDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);

    private static UserAccount Account(string userName, string email, string citizenId, string phoneNumber) =>
        new()
        {
            Id = Guid.NewGuid(), UserName = userName, Email = email, FullName = "Test User",
            CitizenId = citizenId, PhoneNumber = phoneNumber, PasswordHash = "hash",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

    private static async Task AssertAccountRejectedAsync(string connectionString, UserAccount account)
    {
        await using var db = CreateContext(connectionString);
        db.UserAccounts.Add(account);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private static async Task WithTemporaryDatabaseAsync(Func<string, Task> run)
    {
        var connectionString = Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")!;

        var name = "httthd_t05_" + Guid.NewGuid().ToString("N");
        var builder = new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" };
        await using var admin = new NpgsqlConnection(builder.ConnectionString);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin))
            await create.ExecuteNonQueryAsync();

        try
        {
            builder.Database = name;
            await run(builder.ConnectionString);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")))
            Skip = "Set HTTTHD_TEST_POSTGRES to run PostgreSQL migration and seed tests.";
    }
}
