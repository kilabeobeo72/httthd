using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Identity.Authorization;

/// <summary>
/// Reads the effective functional permissions of an account from the database on every call.
/// Permissions are the union of the permissions of all roles currently assigned to the account.
/// Nothing is cached or embedded in the session cookie, so role/permission changes apply on the
/// next request (US-PERM-01, AC-13, AC-14). The Locked veto is applied by the session check
/// that runs before this service is called.
/// </summary>
public interface IPermissionService
{
    Task<IReadOnlySet<string>> GetEffectivePermissionsAsync(Guid accountId,
        CancellationToken cancellationToken = default);
    Task<bool> HasPermissionAsync(Guid accountId, string permissionCode,
        CancellationToken cancellationToken = default);
}

public sealed class PermissionService(AppDbContext db) : IPermissionService
{
    public async Task<IReadOnlySet<string>> GetEffectivePermissionsAsync(Guid accountId,
        CancellationToken cancellationToken = default)
    {
        var codes = await (
            from userRole in db.UserRoles.AsNoTracking()
            join rolePermission in db.RolePermissions.AsNoTracking() on userRole.RoleId equals rolePermission.RoleId
            join permission in db.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where userRole.UserAccountId == accountId
            select permission.Code).Distinct().ToListAsync(cancellationToken);
        return codes.ToHashSet(StringComparer.Ordinal);
    }

    public async Task<bool> HasPermissionAsync(Guid accountId, string permissionCode,
        CancellationToken cancellationToken = default) =>
        (await GetEffectivePermissionsAsync(accountId, cancellationToken)).Contains(permissionCode);
}
