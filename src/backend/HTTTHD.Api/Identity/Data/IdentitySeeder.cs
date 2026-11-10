using System.Text.RegularExpressions;
using HTTTHD.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Identity.Data;

public sealed class IdentitySeeder(AppDbContext db)
{
    public async Task SeedAsync(IdentityBootstrapOptions bootstrap, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Serialize seed on multi-instance startup; unique indexes remain the final DB guard.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(5005)", cancellationToken);

        var hasBootstrapAdmin = await db.UserAccounts.AnyAsync(account => account.IsBootstrapAdmin, cancellationToken);
        if (!hasBootstrapAdmin) ValidateBootstrap(bootstrap);

        var roles = await db.Roles.ToDictionaryAsync(role => role.Code, StringComparer.Ordinal, cancellationToken);
        var permissions = await db.Permissions.ToDictionaryAsync(permission => permission.Code,
            StringComparer.Ordinal, cancellationToken);
        var newRoleCodes = new List<string>();

        foreach (var specification in IdentitySeedCatalog.Permissions)
        {
            if (permissions.ContainsKey(specification.Code)) continue;
            var permission = new Permission
            {
                Id = Guid.NewGuid(), Code = specification.Code, Name = specification.Name,
                RequiresContext = specification.RequiresContext
            };
            db.Permissions.Add(permission);
            permissions.Add(permission.Code, permission);
        }

        foreach (var specification in IdentitySeedCatalog.Roles)
        {
            if (roles.ContainsKey(specification.Code)) continue;
            var role = new Role
            {
                Id = Guid.NewGuid(), Code = specification.Code, Name = specification.Name,
                Description = specification.Description, IsSystem = true
            };
            db.Roles.Add(role);
            roles.Add(role.Code, role);
            newRoleCodes.Add(role.Code);
        }

        await db.SaveChangesAsync(cancellationToken);

        // Only seed initial grants for a role created in this run. Later reruns must
        // not restore grants that an administrator intentionally removed.
        foreach (var code in newRoleCodes)
        {
            var specification = IdentitySeedCatalog.Roles.Single(role => role.Code == code);
            foreach (var permissionCode in specification.Permissions)
                db.RolePermissions.Add(new RolePermission
                {
                    RoleId = roles[code].Id, PermissionId = permissions[permissionCode].Id
                });
        }

        if (!hasBootstrapAdmin)
        {
            var account = new UserAccount
            {
                Id = Guid.NewGuid(),
                UserName = bootstrap.UserName!.Trim(),
                Email = bootstrap.Email!.Trim(),
                FullName = bootstrap.FullName!.Trim(),
                CitizenId = bootstrap.CitizenId!.Trim(),
                PhoneNumber = bootstrap.PhoneNumber!.Trim(),
                PasswordHash = new PasswordHasher<object>().HashPassword(new object(), bootstrap.Password!),
                RequiresPasswordChange = true,
                IsBootstrapAdmin = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            db.UserAccounts.Add(account);
            db.UserRoles.Add(new UserRole { UserAccountId = account.Id, RoleId = roles["ADMIN"].Id });
            db.AuditRecords.Add(new AuditRecord
            {
                Id = Guid.NewGuid(), Action = "ADMIN_BOOTSTRAPPED", TargetAccountId = account.Id,
                TargetType = "Account", TargetId = account.Id,
                OccurredAtUtc = account.CreatedAtUtc
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static void ValidateBootstrap(IdentityBootstrapOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.UserName) || options.UserName.Trim().Contains('@'))
            throw new InvalidOperationException("Identity:BootstrapAdmin:UserName is required and must not contain '@'.");
        if (string.IsNullOrWhiteSpace(options.Email) ||
            !Regex.IsMatch(options.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw new InvalidOperationException("Identity:BootstrapAdmin:Email must be a valid email address.");
        if (string.IsNullOrWhiteSpace(options.FullName))
            throw new InvalidOperationException("Identity:BootstrapAdmin:FullName is required.");
        if (options.CitizenId is null || !Regex.IsMatch(options.CitizenId.Trim(), @"^[0-9]{12}$"))
            throw new InvalidOperationException("Identity:BootstrapAdmin:CitizenId must have 12 digits.");
        if (options.PhoneNumber is null || !Regex.IsMatch(options.PhoneNumber.Trim(), @"^[0-9]{10}$"))
            throw new InvalidOperationException("Identity:BootstrapAdmin:PhoneNumber must have 10 digits.");
        if (options.Password is null || options.Password.Length < 8 ||
            !options.Password.Any(char.IsUpper) || !options.Password.Any(char.IsLower) ||
            !options.Password.Any(char.IsDigit))
            throw new InvalidOperationException("Identity:BootstrapAdmin:Password must have at least 8 characters, uppercase, lowercase and a digit.");
    }
}
