using System.Text.Json;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Accounts;
using HTTTHD.Api.Identity.Authentication;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Identity.Roles;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HTTTHD.Tests.Identity.Roles;

public sealed class RoleAdminPostgresTests
{
    private static readonly IdentityBootstrapOptions Bootstrap =
        new("admin", "admin@example.com", "System Admin", "123456789012", "0123456789", "StrongPass1");

    [PostgresFact]
    public async Task ListRolesReturnsAllRolesWithPermissionsAndUserCounts()
    {
        await WithDatabaseAsync(async (db, service, _, _) =>
        {
            var roles = await service.ListRolesAsync();

            Assert.NotEmpty(roles);
            var adminRole = roles.First();
            Assert.Equal("ADMIN", adminRole.Code);
            Assert.True(adminRole.IsSystem);
            Assert.NotEmpty(adminRole.Permissions);

            var salesRole = roles.Single(r => r.Code == "SALES");
            Assert.Contains("CONTRACT_CREATE", salesRole.Permissions);
            Assert.Contains("CUSTOMER_VIEW", salesRole.Permissions);
        });
    }

    [PostgresFact]
    public async Task ListPermissionsReturnsAll36CategorizedPermissions()
    {
        await WithDatabaseAsync(async (db, service, _, _) =>
        {
            var permissions = await service.ListPermissionsAsync();

            Assert.Equal(36, permissions.Count);
            Assert.Contains(permissions, p => p.Code == "VOLUME_UNLOCK");
            Assert.All(permissions, p => Assert.False(string.IsNullOrWhiteSpace(p.Module)));
            Assert.Contains(permissions, p => p.Code == "USER_VIEW" && p.Module == "Quản trị hệ thống (US)");
            Assert.Contains(permissions, p => p.Code == "CONTRACT_CREATE" && p.Module == "Hợp đồng & Phụ lục");
            Assert.Contains(permissions, p => p.Code == "CUSTOMER_VIEW" && p.Module == "Khách hàng");
        });
    }

    [PostgresFact]
    public async Task CreateRoleValidatesInputAndAudits()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            // Invalid code format
            var invalid = await service.CreateRoleAsync(actorId, new CreateRoleRequest("invalid-code", "Role Name", ""));
            Assert.Equal(RoleAdminStatus.InvalidInput, invalid.Status);
            Assert.True(invalid.Fields?.ContainsKey("code"));

            // Code cannot be ADMIN
            var adminAttempt = await service.CreateRoleAsync(actorId, new CreateRoleRequest("ADMIN", "Admin Copy", ""));
            Assert.Equal(RoleAdminStatus.InvalidInput, adminAttempt.Status);

            // Valid custom role
            var result = await service.CreateRoleAsync(actorId, new CreateRoleRequest("WAREHOUSE_LEAD", "Điều phối kho bãi", "Quản lý kho"));
            Assert.Equal(RoleAdminStatus.Success, result.Status);
            Assert.NotNull(result.Value);
            Assert.Equal("WAREHOUSE_LEAD", result.Value.Code);
            Assert.False(result.Value.IsSystem);

            // Duplicate code rejected
            var duplicate = await service.CreateRoleAsync(actorId, new CreateRoleRequest("WAREHOUSE_LEAD", "Trùng mã", ""));
            Assert.Equal(RoleAdminStatus.Duplicate, duplicate.Status);

            // Verify audit record created
            var audit = await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "ROLE_CREATE");
            Assert.Equal(actorId, audit.ActorAccountId);
            Assert.Equal(result.Value.Id, audit.TargetId);
            Assert.Contains("WAREHOUSE_LEAD", audit.AfterJson ?? "");
        });
    }

    [PostgresFact]
    public async Task UpdateRoleModifiesNameAndDescriptionAndProtectsCode()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var sales = await db.Roles.SingleAsync(r => r.Code == "SALES");
            var originalCode = sales.Code;

            var updateResult = await service.UpdateRoleAsync(actorId, sales.Id, new UpdateRoleRequest("Phòng Kinh Doanh Mới", "Mô tả mới"));
            Assert.Equal(RoleAdminStatus.Success, updateResult.Status);
            Assert.Equal("Phòng Kinh Doanh Mới", updateResult.Value!.Name);
            Assert.Equal("Mô tả mới", updateResult.Value.Description);
            Assert.Equal(originalCode, updateResult.Value.Code);

            // Verify audit record
            var audit = await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "ROLE_UPDATE");
            Assert.Equal(actorId, audit.ActorAccountId);
            Assert.Equal(sales.Id, audit.TargetId);
            Assert.Contains("Phòng Kinh Doanh Mới", audit.AfterJson ?? "");
        });
    }

    [PostgresFact]
    public async Task AssignPermissionsReplacesGrantsAndTakesImmediateEffect()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var sales = await db.Roles.SingleAsync(r => r.Code == "SALES");
            var admin = await db.Roles.SingleAsync(r => r.Code == "ADMIN");

            // Cannot reconfigure ADMIN role permissions
            var adminAttempt = await service.AssignPermissionsAsync(actorId, admin.Id, new AssignPermissionsRequest(["USER_VIEW"]));
            Assert.Equal(RoleAdminStatus.TargetNotAllowed, adminAttempt.Status);

            // Invalid permission code rejected
            var invalidPerm = await service.AssignPermissionsAsync(actorId, sales.Id, new AssignPermissionsRequest(["NON_EXISTENT_PERMISSION"]));
            Assert.Equal(RoleAdminStatus.InvalidInput, invalidPerm.Status);

            // Assign specific permissions to SALES
            var newPerms = new[] { "CUSTOMER_VIEW", "CONTRACT_VIEW" };
            var result = await service.AssignPermissionsAsync(actorId, sales.Id, new AssignPermissionsRequest(newPerms));
            Assert.Equal(RoleAdminStatus.Success, result.Status);

            // Verify effective permissions updated
            var roleDetails = await service.GetRoleAsync(sales.Id);
            Assert.Equal(newPerms.OrderBy(x => x).ToList(), roleDetails.Value!.Permissions);

            // Verify audit record
            var audit = await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "PERM_ASSIGN");
            Assert.Equal(actorId, audit.ActorAccountId);
            Assert.Equal(sales.Id, audit.TargetId);
            Assert.Contains("CUSTOMER_VIEW", audit.AfterJson ?? "");
        });
    }

    [PostgresFact]
    public async Task AssignPermissionsRejectsNullElementWithoutChangingGrantsOrAudit()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var sales = await db.Roles.SingleAsync(r => r.Code == "SALES");
            var before = (await service.GetRoleAsync(sales.Id)).Value!.Permissions.ToArray();

            var result = await service.AssignPermissionsAsync(actorId, sales.Id,
                new AssignPermissionsRequest([null!]));

            Assert.Equal(RoleAdminStatus.InvalidInput, result.Status);
            Assert.Equal("INVALID_PERMISSION", result.Fields?["permissions"]);
            Assert.Equal(before, (await service.GetRoleAsync(sales.Id)).Value!.Permissions);
            Assert.False(await db.AuditRecords.AnyAsync(a => a.Action == "PERM_ASSIGN"));
        });
    }

    [PostgresFact]
    public async Task AssignPermissionsRejectsMissingCollectionWithoutClearingExistingGrants()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var sales = await db.Roles.SingleAsync(r => r.Code == "SALES");
            var before = (await service.GetRoleAsync(sales.Id)).Value!.Permissions.ToArray();
            Assert.NotEmpty(before);

            var result = await service.AssignPermissionsAsync(actorId, sales.Id,
                new AssignPermissionsRequest(null));

            Assert.Equal(RoleAdminStatus.InvalidInput, result.Status);
            Assert.Equal("REQUIRED", result.Fields?["permissions"]);
            Assert.Equal(before, (await service.GetRoleAsync(sales.Id)).Value!.Permissions);
            Assert.False(await db.AuditRecords.AnyAsync(a => a.Action == "PERM_ASSIGN"));
        });
    }

    [PostgresFact]
    public async Task AssignUserRolesReplacesRolesAndProtectsAdmin()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var passwords = new PasswordHashService();
            var testUser = new UserAccount
            {
                Id = Guid.NewGuid(),
                UserName = "sales.officer",
                Email = "officer@example.com",
                FullName = "Officer One",
                CitizenId = "111122223333",
                PhoneNumber = "0987654321",
                PasswordHash = passwords.Hash("Password123"),
                IsLocked = false,
                IsBootstrapAdmin = false,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            db.UserAccounts.Add(testUser);
            await db.SaveChangesAsync();

            var permService = new PermissionService(db);

            // Actor cannot assign roles to self
            var selfAttempt = await service.AssignUserRolesAsync(actorId, actorId, new AssignUserRolesRequest(["SALES"]));
            Assert.Equal(RoleAdminStatus.TargetNotAllowed, selfAttempt.Status);

            // Cannot assign ADMIN role
            var adminAssignAttempt = await service.AssignUserRolesAsync(actorId, testUser.Id, new AssignUserRolesRequest(["ADMIN"]));
            Assert.Equal(RoleAdminStatus.TargetNotAllowed, adminAssignAttempt.Status);

            // Role identifiers may also be GUIDs; this must not bypass ADMIN protection.
            var adminRoleId = await db.Roles.Where(r => r.Code == "ADMIN").Select(r => r.Id).SingleAsync();
            var adminIdAttempt = await service.AssignUserRolesAsync(actorId, testUser.Id,
                new AssignUserRolesRequest([adminRoleId.ToString()]));
            Assert.Equal(RoleAdminStatus.TargetNotAllowed, adminIdAttempt.Status);
            Assert.Empty(await db.UserRoles.Where(r => r.UserAccountId == testUser.Id).ToListAsync());
            Assert.False(await db.AuditRecords.AnyAsync(a => a.Action == "ROLE_ASSIGN" && a.TargetId == testUser.Id));

            // Assign multiple roles: SALES and OPERATIONS
            var assignResult = await service.AssignUserRolesAsync(actorId, testUser.Id, new AssignUserRolesRequest(["SALES", "OPERATIONS"]));
            Assert.Equal(RoleAdminStatus.Success, assignResult.Status);

            // Dynamic PermissionService reflects union of effective permissions immediately
            var effectivePerms = await permService.GetEffectivePermissionsAsync(testUser.Id);
            Assert.Contains("CONTRACT_CREATE", effectivePerms); // From SALES
            Assert.Contains("VOLUME_INPUT", effectivePerms);   // From OPERATIONS

            // Replace roles with OPERATIONS only
            var replaceResult = await service.AssignUserRolesAsync(actorId, testUser.Id, new AssignUserRolesRequest(["OPERATIONS"]));
            Assert.Equal(RoleAdminStatus.Success, replaceResult.Status);

            var updatedPerms = await permService.GetEffectivePermissionsAsync(testUser.Id);
            Assert.Contains("VOLUME_INPUT", updatedPerms);
            Assert.DoesNotContain("CONTRACT_CREATE", updatedPerms);

            // Verify audit record
            var audit = await db.AuditRecords.AsNoTracking().Where(a => a.Action == "ROLE_ASSIGN").OrderByDescending(a => a.OccurredAtUtc).FirstAsync();
            Assert.Equal(actorId, audit.ActorAccountId);
            Assert.Equal(testUser.Id, audit.TargetId);
            Assert.Contains("OPERATIONS", audit.AfterJson ?? "");
        });
    }

    [PostgresFact]
    public async Task AssignUserRolesRejectsNullElementWithoutChangingRolesOrAudit()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var target = new UserAccount
            {
                Id = Guid.NewGuid(),
                UserName = "role.target",
                Email = "role.target@example.com",
                FullName = "Role Target",
                CitizenId = "111122223333",
                PhoneNumber = "0987654321",
                PasswordHash = new PasswordHashService().Hash("Password123"),
                IsLocked = false,
                IsBootstrapAdmin = false,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            db.UserAccounts.Add(target);
            await db.SaveChangesAsync();

            var result = await service.AssignUserRolesAsync(actorId, target.Id,
                new AssignUserRolesRequest([null!]));

            Assert.Equal(RoleAdminStatus.InvalidInput, result.Status);
            Assert.Equal("INVALID_ROLE", result.Fields?["roles"]);
            Assert.False(await db.UserRoles.AnyAsync(r => r.UserAccountId == target.Id));
            Assert.False(await db.AuditRecords.AnyAsync(a => a.Action == "ROLE_ASSIGN"));
        });
    }

    [PostgresFact]
    public async Task AssignUserRolesRejectsMissingCollectionWithoutClearingExistingRoles()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var target = new UserAccount
            {
                Id = Guid.NewGuid(),
                UserName = "role.existing",
                Email = "role.existing@example.com",
                FullName = "Existing Role",
                CitizenId = "111122223333",
                PhoneNumber = "0987654321",
                PasswordHash = new PasswordHashService().Hash("Password123"),
                IsLocked = false,
                IsBootstrapAdmin = false,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            var salesId = await db.Roles.Where(r => r.Code == "SALES").Select(r => r.Id).SingleAsync();
            db.UserAccounts.Add(target);
            db.UserRoles.Add(new UserRole { UserAccountId = target.Id, RoleId = salesId });
            await db.SaveChangesAsync();

            var result = await service.AssignUserRolesAsync(actorId, target.Id,
                new AssignUserRolesRequest(null));

            Assert.Equal(RoleAdminStatus.InvalidInput, result.Status);
            Assert.Equal("REQUIRED", result.Fields?["roles"]);
            Assert.Equal(salesId, (await db.UserRoles.SingleAsync(r => r.UserAccountId == target.Id)).RoleId);
            Assert.False(await db.AuditRecords.AnyAsync(a => a.Action == "ROLE_ASSIGN"));
        });
    }

    [PostgresFact]
    public async Task AssignUserRolesTreatsCodeAndIdOfSameRoleAsOneAssignment()
    {
        await WithDatabaseAsync(async (db, service, _, actorId) =>
        {
            var target = new UserAccount
            {
                Id = Guid.NewGuid(),
                UserName = "role.alias",
                Email = "role.alias@example.com",
                FullName = "Role Alias",
                CitizenId = "111122223333",
                PhoneNumber = "0987654321",
                PasswordHash = new PasswordHashService().Hash("Password123"),
                IsLocked = false,
                IsBootstrapAdmin = false,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            db.UserAccounts.Add(target);
            await db.SaveChangesAsync();
            var salesId = await db.Roles.Where(r => r.Code == "SALES").Select(r => r.Id).SingleAsync();

            var result = await service.AssignUserRolesAsync(actorId, target.Id,
                new AssignUserRolesRequest(["SALES", salesId.ToString()]));

            Assert.Equal(RoleAdminStatus.Success, result.Status);
            Assert.Equal(salesId, (await db.UserRoles.SingleAsync(r => r.UserAccountId == target.Id)).RoleId);
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action == "ROLE_ASSIGN"));
        });
    }

    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static async Task WithDatabaseAsync(
        Func<AppDbContext, RoleAdminService, TimeProvider, Guid, Task> run)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")) { Database = "postgres" };
        var name = "httthd_role_" + Guid.NewGuid().ToString("N");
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
            await run(db, new RoleAdminService(db, clock), clock, actorId);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
