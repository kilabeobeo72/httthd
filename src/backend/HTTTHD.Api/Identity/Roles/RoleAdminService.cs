using System.Text.Json;
using System.Text.RegularExpressions;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Identity.Roles;

/// <summary>
/// T08: Role management, permission listing, role permission assignment, and user role assignment.
/// Atomic database transactions, strict Admin protection, and audit logging.
/// </summary>
public sealed class RoleAdminService(AppDbContext db, TimeProvider clock)
{
    private const string AdminRoleCode = "ADMIN";
    private static readonly Regex RoleCodeRegex = new(@"^[A-Z0-9_]{2,50}$", RegexOptions.Compiled);

    public async Task<IReadOnlyList<RoleItem>> ListRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await db.Roles.AsNoTracking().ToListAsync(cancellationToken);
        var roleIds = roles.Select(role => role.Id).ToList();

        var permissionMap = await (
            from rolePermission in db.RolePermissions.AsNoTracking()
            join permission in db.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where roleIds.Contains(rolePermission.RoleId)
            select new { rolePermission.RoleId, permission.Code }
        ).ToListAsync(cancellationToken);

        var permissionsByRole = permissionMap
            .GroupBy(item => item.RoleId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<string>)group.Select(x => x.Code).OrderBy(x => x).ToList());

        var userCountsByRole = await db.UserRoles.AsNoTracking()
            .Where(ur => roleIds.Contains(ur.RoleId))
            .GroupBy(ur => ur.RoleId)
            .Select(group => new { RoleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.RoleId, item => item.Count, cancellationToken);

        return roles
            .OrderByDescending(role => role.Code == AdminRoleCode)
            .ThenByDescending(role => role.IsSystem)
            .ThenBy(role => role.Code)
            .Select(role => new RoleItem(
                role.Id,
                role.Code,
                role.Name,
                role.Description,
                role.IsSystem || role.Code == AdminRoleCode,
                permissionsByRole.GetValueOrDefault(role.Id, Array.Empty<string>()),
                userCountsByRole.GetValueOrDefault(role.Id, 0)))
            .ToList();
    }

    public async Task<RoleAdminResult<RoleItem>> GetRoleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var role = await db.Roles.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (role is null) return RoleAdminResult<RoleItem>.Fail(RoleAdminStatus.NotFound);

        var permissions = await (
            from rolePermission in db.RolePermissions.AsNoTracking()
            join permission in db.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where rolePermission.RoleId == id
            select permission.Code
        ).OrderBy(c => c).ToListAsync(cancellationToken);

        var userCount = await db.UserRoles.AsNoTracking().CountAsync(ur => ur.RoleId == id, cancellationToken);

        return RoleAdminResult<RoleItem>.Ok(new RoleItem(
            role.Id,
            role.Code,
            role.Name,
            role.Description,
            role.IsSystem || role.Code == AdminRoleCode,
            permissions,
            userCount));
    }

    public async Task<IReadOnlyList<PermissionItem>> ListPermissionsAsync(CancellationToken cancellationToken = default)
    {
        var permissions = await db.Permissions.AsNoTracking().ToListAsync(cancellationToken);
        return permissions
            .OrderBy(p => GetModuleSortOrder(p.Code))
            .ThenBy(p => p.Code)
            .Select(p => new PermissionItem(p.Code, p.Name, GetModule(p.Code), p.RequiresContext))
            .ToList();
    }

    public async Task<RoleAdminResult<RoleItem>> CreateRoleAsync(
        Guid actorId,
        CreateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var code = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        var name = request.Name?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(code))
            fields["code"] = "REQUIRED";
        else if (!RoleCodeRegex.IsMatch(code) || code == AdminRoleCode)
            fields["code"] = "INVALID_FORMAT";

        if (string.IsNullOrWhiteSpace(name))
            fields["name"] = "REQUIRED";
        else if (name.Length > 100)
            fields["name"] = "TOO_LONG";

        if (description.Length > 500)
            fields["description"] = "TOO_LONG";

        if (fields.Count > 0)
            return RoleAdminResult<RoleItem>.Fail(RoleAdminStatus.InvalidInput, fields);

        var codeExists = await db.Roles.AnyAsync(r => r.Code == code, cancellationToken);
        if (codeExists)
        {
            fields["code"] = "DUPLICATE";
            return RoleAdminResult<RoleItem>.Fail(RoleAdminStatus.Duplicate, fields);
        }

        var newRole = new Role
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            Description = description,
            IsSystem = false
        };

        var audit = new AuditRecord
        {
            Id = Guid.NewGuid(),
            ActorAccountId = actorId,
            TargetType = "Role",
            TargetId = newRole.Id,
            Action = "ROLE_CREATE",
            OccurredAtUtc = clock.GetUtcNow(),
            AfterJson = JsonSerializer.Serialize(new { newRole.Code, newRole.Name, newRole.Description })
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Roles.Add(newRole);
        db.AuditRecords.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return RoleAdminResult<RoleItem>.Ok(new RoleItem(
            newRole.Id,
            newRole.Code,
            newRole.Name,
            newRole.Description,
            false,
            Array.Empty<string>(),
            0));
    }

    public async Task<RoleAdminResult<RoleItem>> UpdateRoleAsync(
        Guid actorId,
        Guid id,
        UpdateRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var role = await db.Roles.SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (role is null)
            return RoleAdminResult<RoleItem>.Fail(RoleAdminStatus.NotFound);

        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var name = request.Name?.Trim() ?? string.Empty;
        var description = request.Description?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
            fields["name"] = "REQUIRED";
        else if (name.Length > 100)
            fields["name"] = "TOO_LONG";

        if (description.Length > 500)
            fields["description"] = "TOO_LONG";

        if (fields.Count > 0)
            return RoleAdminResult<RoleItem>.Fail(RoleAdminStatus.InvalidInput, fields);

        var beforeJson = JsonSerializer.Serialize(new { role.Name, role.Description });

        role.Name = name;
        role.Description = description;

        var afterJson = JsonSerializer.Serialize(new { role.Name, role.Description });

        var audit = new AuditRecord
        {
            Id = Guid.NewGuid(),
            ActorAccountId = actorId,
            TargetType = "Role",
            TargetId = role.Id,
            Action = "ROLE_UPDATE",
            OccurredAtUtc = clock.GetUtcNow(),
            BeforeJson = beforeJson,
            AfterJson = afterJson
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.AuditRecords.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetRoleAsync(id, cancellationToken);
    }

    public async Task<RoleAdminResult> AssignPermissionsAsync(
        Guid actorId,
        Guid roleId,
        AssignPermissionsRequest request,
        CancellationToken cancellationToken = default)
    {
        var role = await db.Roles.SingleOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        if (role is null)
            return RoleAdminResult.Fail(RoleAdminStatus.NotFound);

        if (role.Code == AdminRoleCode)
            return RoleAdminResult.Fail(RoleAdminStatus.TargetNotAllowed);

        if (request.Permissions is null)
            return RoleAdminResult.Fail(RoleAdminStatus.InvalidInput,
                new Dictionary<string, string> { ["permissions"] = "REQUIRED" });

        if (request.Permissions.Any(code => code is null))
            return RoleAdminResult.Fail(RoleAdminStatus.InvalidInput,
                new Dictionary<string, string> { ["permissions"] = "INVALID_PERMISSION" });

        var requestedCodes = request.Permissions
            .Select(c => c.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var allPermissions = await db.Permissions.AsNoTracking().ToListAsync(cancellationToken);
        var permissionMap = allPermissions.ToDictionary(p => p.Code, p => p.Id, StringComparer.Ordinal);

        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var code in requestedCodes)
        {
            if (!permissionMap.ContainsKey(code))
            {
                fields["permissions"] = "INVALID_PERMISSION";
                return RoleAdminResult.Fail(RoleAdminStatus.InvalidInput, fields);
            }
        }

        var existingGrants = await db.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(cancellationToken);

        var existingCodes = (
            from eg in existingGrants
            join p in allPermissions on eg.PermissionId equals p.Id
            select p.Code
        ).OrderBy(c => c).ToList();

        var beforeJson = JsonSerializer.Serialize(existingCodes);
        var afterJson = JsonSerializer.Serialize(requestedCodes.OrderBy(c => c).ToList());

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.RolePermissions.RemoveRange(existingGrants);

        foreach (var code in requestedCodes)
        {
            db.RolePermissions.Add(new RolePermission
            {
                RoleId = roleId,
                PermissionId = permissionMap[code]
            });
        }

        db.AuditRecords.Add(new AuditRecord
        {
            Id = Guid.NewGuid(),
            ActorAccountId = actorId,
            TargetType = "Role",
            TargetId = role.Id,
            Action = "PERM_ASSIGN",
            OccurredAtUtc = clock.GetUtcNow(),
            BeforeJson = beforeJson,
            AfterJson = afterJson
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return RoleAdminResult.Ok();
    }

    public async Task<RoleAdminResult> AssignUserRolesAsync(
        Guid actorId,
        Guid userId,
        AssignUserRolesRequest request,
        CancellationToken cancellationToken = default)
    {
        if (actorId == userId)
            return RoleAdminResult.Fail(RoleAdminStatus.TargetNotAllowed);

        var targetUser = await db.UserAccounts.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (targetUser is null)
            return RoleAdminResult.Fail(RoleAdminStatus.NotFound);

        if (targetUser.IsBootstrapAdmin)
            return RoleAdminResult.Fail(RoleAdminStatus.TargetNotAllowed);

        var currentRoles = await (
            from userRole in db.UserRoles
            join role in db.Roles on userRole.RoleId equals role.Id
            where userRole.UserAccountId == userId
            select new { userRole, role }
        ).ToListAsync(cancellationToken);

        if (currentRoles.Any(r => r.role.Code == AdminRoleCode))
            return RoleAdminResult.Fail(RoleAdminStatus.TargetNotAllowed);

        if (request.Roles is null)
            return RoleAdminResult.Fail(RoleAdminStatus.InvalidInput,
                new Dictionary<string, string> { ["roles"] = "REQUIRED" });

        if (request.Roles.Any(role => role is null))
            return RoleAdminResult.Fail(RoleAdminStatus.InvalidInput,
                new Dictionary<string, string> { ["roles"] = "INVALID_ROLE" });

        var requestedRoleIdentifiers = request.Roles
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (requestedRoleIdentifiers.Any(r => string.Equals(r, AdminRoleCode, StringComparison.OrdinalIgnoreCase)))
            return RoleAdminResult.Fail(RoleAdminStatus.TargetNotAllowed);

        var allRoles = await db.Roles.AsNoTracking().ToListAsync(cancellationToken);
        var targetRoleEntities = new List<Role>();

        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var identifier in requestedRoleIdentifiers)
        {
            var matched = allRoles.FirstOrDefault(r =>
                string.Equals(r.Code, identifier, StringComparison.OrdinalIgnoreCase) ||
                (Guid.TryParse(identifier, out var parsedId) && r.Id == parsedId));

            if (matched is null)
            {
                fields["roles"] = "INVALID_ROLE";
                return RoleAdminResult.Fail(RoleAdminStatus.InvalidInput, fields);
            }

            if (matched.Code == AdminRoleCode)
                return RoleAdminResult.Fail(RoleAdminStatus.TargetNotAllowed);

            targetRoleEntities.Add(matched);
        }

        var distinctTargetRoles = targetRoleEntities.DistinctBy(role => role.Id).ToList();

        var beforeJson = JsonSerializer.Serialize(currentRoles.Select(r => r.role.Code).OrderBy(c => c).ToList());
        var afterJson = JsonSerializer.Serialize(distinctTargetRoles.Select(r => r.Code).OrderBy(c => c).ToList());

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.UserRoles.RemoveRange(currentRoles.Select(r => r.userRole));

        foreach (var role in distinctTargetRoles)
        {
            db.UserRoles.Add(new UserRole
            {
                UserAccountId = userId,
                RoleId = role.Id
            });
        }

        db.AuditRecords.Add(new AuditRecord
        {
            Id = Guid.NewGuid(),
            ActorAccountId = actorId,
            TargetType = "Account",
            TargetAccountId = targetUser.Id,
            TargetId = targetUser.Id,
            Action = "ROLE_ASSIGN",
            OccurredAtUtc = clock.GetUtcNow(),
            BeforeJson = beforeJson,
            AfterJson = afterJson
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return RoleAdminResult.Ok();
    }

    public static string GetModule(string code) => code switch
    {
        "AUTH_CHANGE_PASSWORD" => "Xác thực cá nhân",
        "NOTIFICATION_VIEW" => "Thông báo",
        "USER_VIEW" or "USER_CREATE" or "USER_RESET_PASSWORD" or "USER_LOCK" or
        "ROLE_VIEW" or "ROLE_MANAGE" or "ROLE_ASSIGN" or "PERM_ASSIGN" or
        "AUDIT_VIEW" or "WORKFLOW_CONFIG" => "Quản trị hệ thống (US)",
        "CUSTOMER_VIEW" or "CUSTOMER_MANAGE" => "Khách hàng",
        "CONTRACT_VIEW" or "CONTRACT_CREATE" or "CONTRACT_UPDATE" or "CONTRACT_SUBMIT" or
        "ANNEX_CREATE" or "CONTRACT_CANCEL" => "Hợp đồng & Phụ lục",
        "PRICELIST_VIEW" or "PRICELIST_CREATE" or "PRICELIST_UPDATE" or "PRICELIST_SUBMIT" => "Bảng giá",
        "VOLUME_VIEW" or "VOLUME_INPUT" or "VOLUME_LOCK" or "VOLUME_UNLOCK" or "VOLUME_CONFIRM_SUBMIT" => "Sản lượng",
        "PAYMENT_VIEW" or "PAYMENT_CREATE" or "PAYMENT_UPDATE" or "PAYMENT_SUBMIT" or "PAYMENT_ADJUST" => "Bảng thanh toán (BTT)",
        "APPROVAL_ACTION" => "Quy trình Phê duyệt",
        "ESIGN_REQUEST" => "Ký điện tử",
        _ => "Khác"
    };

    private static int GetModuleSortOrder(string code) => code switch
    {
        "USER_VIEW" or "USER_CREATE" or "USER_RESET_PASSWORD" or "USER_LOCK" or
        "ROLE_VIEW" or "ROLE_MANAGE" or "ROLE_ASSIGN" or "PERM_ASSIGN" or
        "AUDIT_VIEW" or "WORKFLOW_CONFIG" => 1,
        "CUSTOMER_VIEW" or "CUSTOMER_MANAGE" => 2,
        "CONTRACT_VIEW" or "CONTRACT_CREATE" or "CONTRACT_UPDATE" or "CONTRACT_SUBMIT" or
        "ANNEX_CREATE" or "CONTRACT_CANCEL" => 3,
        "PRICELIST_VIEW" or "PRICELIST_CREATE" or "PRICELIST_UPDATE" or "PRICELIST_SUBMIT" => 4,
        "VOLUME_VIEW" or "VOLUME_INPUT" or "VOLUME_LOCK" or "VOLUME_UNLOCK" or "VOLUME_CONFIRM_SUBMIT" => 5,
        "PAYMENT_VIEW" or "PAYMENT_CREATE" or "PAYMENT_UPDATE" or "PAYMENT_SUBMIT" or "PAYMENT_ADJUST" => 6,
        "APPROVAL_ACTION" => 7,
        "ESIGN_REQUEST" => 8,
        "NOTIFICATION_VIEW" => 9,
        "AUTH_CHANGE_PASSWORD" => 10,
        _ => 99
    };
}
