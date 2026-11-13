using System.Net;
using System.Net.Http.Json;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Accounts;
using HTTTHD.Api.Identity.Authentication;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Identity.Roles;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace HTTTHD.Tests.Identity;

// T07 + T12.1 + T09.1 against PostgreSQL. Set HTTTHD_TEST_POSTGRES to run (CI sets it).
public sealed class AccountAdminPostgresTests
{
    private static readonly IdentityBootstrapOptions Bootstrap =
        new("admin", "admin@example.com", "System Admin", "123456789012", "0123456789", "StrongPass1");
    private static readonly AuthSessionOptions SessionOptions = new(
        TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromMinutes(30));

    private static CreateUserCommand NewUser(string name = "an.nguyen", string password = "TempPass1") =>
        new(name, $"{name}@example.com", "Nguyễn An", "000000000201", "0000000201", password);

    [PostgresFact]
    public async Task CreateStoresHashRequiresPasswordChangeAndAuditsWithoutSecrets()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var result = await service.CreateAsync(actorId, NewUser());

            Assert.Equal(AccountStatus.Success, result.Status);
            Assert.Equal("Active", result.Value!.Status);
            Assert.True(result.Value.RequiresPasswordChange);
            var stored = await db.UserAccounts.AsNoTracking().SingleAsync(account => account.UserName == "an.nguyen");
            Assert.NotEqual("TempPass1", stored.PasswordHash);
            Assert.True(stored.RequiresPasswordChange);
            Assert.False(stored.IsBootstrapAdmin);

            var audit = await db.AuditRecords.AsNoTracking().SingleAsync(record => record.Action == "USER_CREATE");
            Assert.Equal(actorId, audit.ActorAccountId);
            Assert.Equal(stored.Id, audit.TargetId);
            var details = (audit.BeforeJson ?? "") + (audit.AfterJson ?? "") + (audit.Reason ?? "");
            Assert.DoesNotContain("TempPass1", details);
            Assert.DoesNotContain(stored.PasswordHash, details);
        });
    }

    [PostgresFact]
    public async Task CreateResponseDoesNotAdvertiseMissingDetailRoute()
    {
        await WithDatabaseAsync(async (db, service, clock, actorId) =>
        {
            var admin = await db.UserAccounts.SingleAsync(account => account.Id == actorId);
            admin.RequiresPasswordChange = false;
            await db.SaveChangesAsync();
            var login = await CreateAuth(db, clock).LoginAsync(new LoginCommand("admin", "StrongPass1", false));
            Assert.Equal(LoginStatus.Success, login.Status);

            var builder = WebApplication.CreateBuilder();
            builder.Environment.EnvironmentName = "Testing";
            builder.WebHost.UseTestServer();
            builder.Services.AddSingleton(CreateAuth(db, clock));
            builder.Services.AddSingleton<IPermissionService>(new PermissionService(db));
            builder.Services.AddSingleton(service);
            await using var app = builder.Build();
            app.MapAccountEndpoints();
            await app.StartAsync();
            using var client = app.GetTestClient();
            client.BaseAddress = new Uri("https://app.example.test");
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users")
            {
                Content = JsonContent.Create(new AccountEndpoints.CreateUserRequest(
                    "an.nguyen", "an.nguyen@example.com", "Nguyen An", "000000000201", "0000000201", "TempPass1"))
            };
            request.Headers.Add("Origin", "https://app.example.test");
            request.Headers.Add("Cookie", $"httthd.session={login.Token}");

            using var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.Null(response.Headers.Location);
        });
    }

    [PostgresFact]
    public async Task CreateRejectsInvalidAndDuplicateInputWithoutSavingAnything()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var before = await db.UserAccounts.CountAsync();

            var invalid = await service.CreateAsync(actorId, new CreateUserCommand(
                "has@sign", "not-an-email", "", "123", "12", "weak"));
            Assert.Equal(AccountStatus.InvalidInput, invalid.Status);
            Assert.Equal("INVALID_FORMAT", invalid.Fields!["userName"]);
            Assert.Equal("INVALID_FORMAT", invalid.Fields["email"]);
            Assert.Equal("REQUIRED", invalid.Fields["fullName"]);
            Assert.Equal("INVALID_FORMAT", invalid.Fields["citizenId"]);
            Assert.Equal("INVALID_FORMAT", invalid.Fields["phoneNumber"]);
            Assert.Equal("WEAK_PASSWORD", invalid.Fields["password"]);

            Assert.Equal(AccountStatus.Success, (await service.CreateAsync(actorId, NewUser())).Status);
            var duplicate = await service.CreateAsync(actorId, new CreateUserCommand(
                "AN.NGUYEN", "AN.NGUYEN@EXAMPLE.COM", "Khác", "000000000201", "0000000201", "TempPass1"));
            Assert.Equal(AccountStatus.Duplicate, duplicate.Status);
            Assert.Equal("DUPLICATE", duplicate.Fields!["userName"]);
            Assert.Equal("DUPLICATE", duplicate.Fields["email"]);
            Assert.Equal("DUPLICATE", duplicate.Fields["citizenId"]);
            Assert.Equal("DUPLICATE", duplicate.Fields["phoneNumber"]);

            Assert.Equal(before + 1, await db.UserAccounts.CountAsync());
            Assert.Equal(1, await db.AuditRecords.CountAsync(record => record.Action == "USER_CREATE"));
        });
    }

    [PostgresFact]
    public async Task ListSupportsSearchStatusFilterAndPaging()
    {
        await WithDatabaseAsync(async (_, service, _, actorId) =>
        {
            await service.CreateAsync(actorId, NewUser("an.nguyen"));
            await service.CreateAsync(actorId, new CreateUserCommand(
                "binh.tran", "binh@example.com", "Trần Bình", "000000000202", "0000000202", "TempPass1"));

            var all = await service.ListAsync(new UserListQuery());
            Assert.Equal(3, all.TotalCount); // bootstrap admin + 2
            var byName = await service.ListAsync(new UserListQuery(Search: "BINH"));
            Assert.Equal("binh.tran", Assert.Single(byName.Items).UserName);
            var literal = await service.ListAsync(new UserListQuery(Search: "%"));
            Assert.Equal(0, literal.TotalCount);
            var paged = await service.ListAsync(new UserListQuery(Page: 2, PageSize: 2));
            Assert.Single(paged.Items);
            Assert.Equal(3, paged.TotalCount);
            Assert.Equal(0, (await service.ListAsync(new UserListQuery(Status: "locked"))).TotalCount);
            Assert.Contains(all.Items, item => item.UserName == "admin" && item.IsAdmin);
        });
    }

    [PostgresFact]
    public async Task ListWithVeryLargePageReturnsEmptyPage()
    {
        await WithDatabaseAsync(async (_, service, _, _) =>
        {
            var result = await service.ListAsync(new UserListQuery(Page: int.MaxValue, PageSize: 100));

            Assert.Empty(result.Items);
            Assert.Equal(1, result.TotalCount);
        });
    }

    [PostgresFact]
    public async Task LockRequiresReasonRevokesSessionsAndUnlockDoesNotRestoreThem()
    {
        await WithDatabaseAsync(async (db, service, clock, actorId) =>
        {
            var target = (await service.CreateAsync(actorId, NewUser())).Value!;
            var auth = CreateAuth(db, clock);
            var login = await auth.LoginAsync(new LoginCommand("an.nguyen", "TempPass1", false));
            Assert.Equal(LoginStatus.Success, login.Status);

            var noReason = await service.LockAsync(actorId, target.Id, "  ");
            Assert.Equal(AccountStatus.InvalidInput, noReason.Status);
            Assert.Equal(SessionStatus.Valid, (await auth.GetSessionAsync(login.Token)).Status);

            Assert.Equal(AccountStatus.Success, (await service.LockAsync(actorId, target.Id, "Nghỉ việc")).Status);
            Assert.NotEqual(SessionStatus.Valid, (await auth.GetSessionAsync(login.Token)).Status);
            Assert.Equal(LoginStatus.Locked,
                (await auth.LoginAsync(new LoginCommand("an.nguyen", "TempPass1", false))).Status);
            Assert.Equal(AccountStatus.StateConflict, (await service.LockAsync(actorId, target.Id, "Lần hai")).Status);

            Assert.Equal(AccountStatus.Success, (await service.UnlockAsync(actorId, target.Id, null)).Status);
            Assert.NotEqual(SessionStatus.Valid, (await auth.GetSessionAsync(login.Token)).Status);
            Assert.Equal(LoginStatus.Success,
                (await auth.LoginAsync(new LoginCommand("an.nguyen", "TempPass1", false))).Status);
            Assert.Equal(AccountStatus.StateConflict, (await service.UnlockAsync(actorId, target.Id, null)).Status);

            var lockAudit = await db.AuditRecords.AsNoTracking().SingleAsync(record => record.Action == "USER_LOCK");
            Assert.Equal("Nghỉ việc", lockAudit.Reason);
            Assert.Equal(1, await db.AuditRecords.CountAsync(record => record.Action == "USER_UNLOCK"));
        });
    }

    [PostgresFact]
    public async Task ResetUnlocksRevokesSessionsAndForcesPasswordChange()
    {
        await WithDatabaseAsync(async (db, service, clock, actorId) =>
        {
            var target = (await service.CreateAsync(actorId, NewUser())).Value!;
            var auth = CreateAuth(db, clock);
            var login = await auth.LoginAsync(new LoginCommand("an.nguyen", "TempPass1", false));
            await service.LockAsync(actorId, target.Id, "Quên mật khẩu nhiều lần");

            var weak = await service.ResetPasswordAsync(actorId, target.Id, "weak");
            Assert.Equal(AccountStatus.InvalidInput, weak.Status);
            Assert.True((await db.UserAccounts.AsNoTracking().SingleAsync(a => a.Id == target.Id)).IsLocked);

            var reset = await service.ResetPasswordAsync(actorId, target.Id, "NewTemp2x");
            Assert.Equal(AccountStatus.Success, reset.Status);
            var stored = await db.UserAccounts.AsNoTracking().SingleAsync(account => account.Id == target.Id);
            Assert.False(stored.IsLocked);
            Assert.True(stored.RequiresPasswordChange);
            Assert.NotEqual(SessionStatus.Valid, (await auth.GetSessionAsync(login.Token)).Status);
            Assert.Equal(LoginStatus.InvalidCredentials,
                (await auth.LoginAsync(new LoginCommand("an.nguyen", "TempPass1", false))).Status);
            var fresh = await auth.LoginAsync(new LoginCommand("an.nguyen", "NewTemp2x", false));
            Assert.Equal(LoginStatus.Success, fresh.Status);
            Assert.Equal(AuthSessionKind.Restricted, fresh.Session!.Kind);

            var audit = await db.AuditRecords.AsNoTracking().SingleAsync(record => record.Action == "USER_RESET_PASSWORD");
            var details = (audit.BeforeJson ?? "") + (audit.AfterJson ?? "") + (audit.Reason ?? "");
            Assert.DoesNotContain("NewTemp2x", details);
            Assert.DoesNotContain(stored.PasswordHash, details);
            Assert.Contains("Locked", audit.BeforeJson);
            Assert.Contains("Active", audit.AfterJson);
        });
    }

    [PostgresFact]
    public async Task AdminSelfAndUnknownTargetsAreRejectedWithoutChanges()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var admin = await db.UserAccounts.AsNoTracking().SingleAsync(account => account.IsBootstrapAdmin);
            var other = (await service.CreateAsync(actorId, NewUser())).Value!;
            var adminRole = await db.Roles.SingleAsync(role => role.Code == "ADMIN");
            db.UserRoles.Add(new UserRole { UserAccountId = other.Id, RoleId = adminRole.Id });
            await db.SaveChangesAsync();

            Assert.Equal(AccountStatus.TargetNotAllowed, (await service.LockAsync(actorId, admin.Id, "x")).Status);
            Assert.Equal(AccountStatus.TargetNotAllowed, (await service.ResetPasswordAsync(actorId, admin.Id, "NewTemp2x")).Status);
            Assert.Equal(AccountStatus.TargetNotAllowed, (await service.LockAsync(actorId, other.Id, "x")).Status);
            Assert.Equal(AccountStatus.NotFound, (await service.LockAsync(actorId, Guid.NewGuid(), "x")).Status);
            Assert.False((await db.UserAccounts.AsNoTracking().SingleAsync(a => a.Id == other.Id)).IsLocked);
            Assert.Equal(0, await db.AuditRecords.CountAsync(record => record.Action == "USER_LOCK" ||
                record.Action == "USER_RESET_PASSWORD"));
        });
    }

    [PostgresFact]
    public async Task EffectivePermissionsAreTheUnionOfRolesAndChangeImmediately()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var target = (await service.CreateAsync(actorId, NewUser())).Value!;
            var permissions = new PermissionService(db);
            Assert.Empty(await permissions.GetEffectivePermissionsAsync(target.Id));

            var sales = await db.Roles.SingleAsync(role => role.Code == "SALES");
            var operations = await db.Roles.SingleAsync(role => role.Code == "OPERATIONS");
            db.UserRoles.AddRange(new UserRole { UserAccountId = target.Id, RoleId = sales.Id },
                new UserRole { UserAccountId = target.Id, RoleId = operations.Id });
            await db.SaveChangesAsync();

            var both = await permissions.GetEffectivePermissionsAsync(target.Id);
            Assert.Contains("CONTRACT_CREATE", both);
            Assert.Contains("VOLUME_INPUT", both);
            Assert.DoesNotContain("USER_VIEW", both);

            db.UserRoles.Remove(await db.UserRoles.SingleAsync(item =>
                item.UserAccountId == target.Id && item.RoleId == operations.Id));
            await db.SaveChangesAsync();
            Assert.False(await permissions.HasPermissionAsync(target.Id, "VOLUME_INPUT"));
            Assert.True(await permissions.HasPermissionAsync(target.Id, "CONTRACT_CREATE"));

            var permission = await db.Permissions.SingleAsync(item => item.Code == "CONTRACT_CREATE");
            db.RolePermissions.Remove(await db.RolePermissions.SingleAsync(item =>
                item.RoleId == sales.Id && item.PermissionId == permission.Id));
            await db.SaveChangesAsync();
            Assert.False(await permissions.HasPermissionAsync(target.Id, "CONTRACT_CREATE"));
        });
    }

    [PostgresFact]
    public async Task SameHttpCookieSeesRoleAndPermissionChangesThenLockRevokesIt()
    {
        await WithDatabaseAsync(async (db, accounts, clock, actorId) =>
        {
            var target = (await accounts.CreateAsync(actorId, NewUser())).Value!;
            var adminAccount = await db.UserAccounts.SingleAsync(a => a.Id == actorId);
            var targetAccount = await db.UserAccounts.SingleAsync(a => a.Id == target.Id);
            adminAccount.RequiresPasswordChange = false;
            targetAccount.RequiresPasswordChange = false;
            await db.SaveChangesAsync();

            var builder = WebApplication.CreateBuilder();
            builder.Environment.EnvironmentName = "Testing";
            builder.WebHost.UseTestServer();
            builder.Services.AddSingleton(clock);
            builder.Services.AddSingleton(CreateAuth(db, clock));
            builder.Services.AddSingleton<IPermissionService>(new PermissionService(db));
            builder.Services.AddSingleton(accounts);
            builder.Services.AddSingleton(new RoleAdminService(db, clock));
            await using var app = builder.Build();
            app.MapAuthEndpoints();
            app.MapAccountEndpoints();
            app.MapRoleEndpoints();
            await app.StartAsync();
            using var client = app.GetTestClient();
            client.BaseAddress = new Uri("https://app.example.test");

            async Task<HttpResponseMessage> Send(HttpMethod method, string path, string? cookie = null,
                object? body = null)
            {
                using var request = new HttpRequestMessage(method, path);
                if (method != HttpMethod.Get) request.Headers.Add("Origin", "https://app.example.test");
                if (cookie is not null) request.Headers.Add("Cookie", cookie);
                if (body is not null) request.Content = JsonContent.Create(body);
                return await client.SendAsync(request);
            }

            async Task<string> Login(string identifier, string password)
            {
                using var response = await Send(HttpMethod.Post, "/api/auth/login", body:
                    new { identifier, password, rememberSession = false });
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                return Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';')[0];
            }

            var adminCookie = await Login("admin", "StrongPass1");
            var targetCookie = await Login("an.nguyen", "TempPass1");
            using (var before = await Send(HttpMethod.Get, "/api/roles", targetCookie))
                Assert.Equal(HttpStatusCode.Forbidden, before.StatusCode);

            using var createRole = await Send(HttpMethod.Post, "/api/roles", adminCookie,
                new { code = "QA_ROLE_VIEW", name = "QA role view", description = "HTTP permission test" });
            Assert.Equal(HttpStatusCode.Created, createRole.StatusCode);
            var role = await createRole.Content.ReadFromJsonAsync<RoleItem>();
            Assert.NotNull(role);

            using (var assign = await Send(HttpMethod.Put, $"/api/users/{target.Id}/roles", adminCookie,
                new { roles = new[] { "QA_ROLE_VIEW" } }))
                Assert.Equal(HttpStatusCode.NoContent, assign.StatusCode);
            using (var noGrant = await Send(HttpMethod.Get, "/api/roles", targetCookie))
                Assert.Equal(HttpStatusCode.Forbidden, noGrant.StatusCode);

            using (var grant = await Send(HttpMethod.Put, $"/api/roles/{role.Id}/permissions", adminCookie,
                new { permissions = new[] { "ROLE_VIEW" } }))
                Assert.Equal(HttpStatusCode.NoContent, grant.StatusCode);
            using (var allowed = await Send(HttpMethod.Get, "/api/roles", targetCookie))
                Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

            using (var assignTwo = await Send(HttpMethod.Put, $"/api/users/{target.Id}/roles", adminCookie,
                new { roles = new[] { "SALES", "QA_ROLE_VIEW" } }))
                Assert.Equal(HttpStatusCode.NoContent, assignTwo.StatusCode);
            using (var union = await Send(HttpMethod.Get, "/api/auth/session", targetCookie))
            {
                Assert.Equal(HttpStatusCode.OK, union.StatusCode);
                var body = await union.Content.ReadAsStringAsync();
                Assert.Contains("CONTRACT_CREATE", body);
                Assert.Contains("ROLE_VIEW", body);
            }
            using (var removeRole = await Send(HttpMethod.Put, $"/api/users/{target.Id}/roles", adminCookie,
                new { roles = new[] { "SALES" } }))
                Assert.Equal(HttpStatusCode.NoContent, removeRole.StatusCode);
            using (var removed = await Send(HttpMethod.Get, "/api/roles", targetCookie))
                Assert.Equal(HttpStatusCode.Forbidden, removed.StatusCode);
            var assignedRoleCodes = await (from link in db.UserRoles
                                           join assignedRole in db.Roles on link.RoleId equals assignedRole.Id
                                           where link.UserAccountId == target.Id
                                           select assignedRole.Code).ToListAsync();
            Assert.Equal(new[] { "SALES" }, assignedRoleCodes);
            using (var remaining = await Send(HttpMethod.Get, "/api/auth/session", targetCookie))
            {
                var body = await remaining.Content.ReadAsStringAsync();
                Assert.Contains("CONTRACT_CREATE", body);
                Assert.DoesNotContain("ROLE_VIEW", body);
            }

            using (var assignAgain = await Send(HttpMethod.Put, $"/api/users/{target.Id}/roles", adminCookie,
                new { roles = new[] { "SALES", "QA_ROLE_VIEW" } }))
                Assert.Equal(HttpStatusCode.NoContent, assignAgain.StatusCode);
            using (var restored = await Send(HttpMethod.Get, "/api/roles", targetCookie))
                Assert.Equal(HttpStatusCode.OK, restored.StatusCode);

            using (var revoke = await Send(HttpMethod.Put, $"/api/roles/{role.Id}/permissions", adminCookie,
                new { permissions = Array.Empty<string>() }))
                Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
            using (var denied = await Send(HttpMethod.Get, "/api/roles", targetCookie))
            {
                Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
                Assert.Contains("FORBIDDEN", await denied.Content.ReadAsStringAsync());
            }

            using (var lockResponse = await Send(HttpMethod.Post, $"/api/users/{target.Id}/lock", adminCookie,
                new { reason = "QA lock" }))
                Assert.Equal(HttpStatusCode.NoContent, lockResponse.StatusCode);
            using (var lockedSession = await Send(HttpMethod.Get, "/api/auth/session", targetCookie))
                Assert.Equal(HttpStatusCode.Unauthorized, lockedSession.StatusCode);
            using (var unlockResponse = await Send(HttpMethod.Post, $"/api/users/{target.Id}/unlock", adminCookie,
                new { reason = "QA unlock" }))
                Assert.Equal(HttpStatusCode.NoContent, unlockResponse.StatusCode);
            using (var oldSession = await Send(HttpMethod.Get, "/api/auth/session", targetCookie))
                Assert.Equal(HttpStatusCode.Unauthorized, oldSession.StatusCode);

            Assert.Equal(4, await db.AuditRecords.CountAsync(a => a.Action == "ROLE_ASSIGN"));
            var roleRemoval = await db.AuditRecords.SingleAsync(a => a.Action == "ROLE_ASSIGN" &&
                a.AfterJson == "[\"SALES\"]");
            Assert.Contains("QA_ROLE_VIEW", roleRemoval.BeforeJson);
            Assert.Equal(2, await db.AuditRecords.CountAsync(a => a.Action == "PERM_ASSIGN"));
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action == "USER_LOCK"));
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action == "USER_UNLOCK"));
        });
    }

    private static AuthService CreateAuth(AppDbContext db, TimeProvider clock) =>
        new(new EfAuthStore(db), new PasswordHashService(), clock, SessionOptions);

    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static async Task WithDatabaseAsync(
        Func<AppDbContext, AccountAdminService, TimeProvider, Guid, Task> run)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")) { Database = "postgres" };
        var name = "httthd_acct_" + Guid.NewGuid().ToString("N");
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
            var actorId = (await db.UserAccounts.AsNoTracking().SingleAsync(a => a.IsBootstrapAdmin)).Id;
            var clock = new ManualClock(DateTimeOffset.UtcNow);
            await run(db, new AccountAdminService(db, new PasswordHashService(), clock), clock, actorId);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
