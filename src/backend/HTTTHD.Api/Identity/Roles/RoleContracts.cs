namespace HTTTHD.Api.Identity.Roles;

public enum RoleAdminStatus
{
    Success,
    InvalidInput,
    Duplicate,
    NotFound,
    TargetNotAllowed
}

public sealed record RoleAdminResult<T>(
    RoleAdminStatus Status,
    T? Value = default,
    IReadOnlyDictionary<string, string>? Fields = null)
{
    public static RoleAdminResult<T> Ok(T value) => new(RoleAdminStatus.Success, value);
    public static RoleAdminResult<T> Fail(RoleAdminStatus status, IReadOnlyDictionary<string, string>? fields = null) =>
        new(status, default, fields);
}

public sealed record RoleAdminResult(
    RoleAdminStatus Status,
    IReadOnlyDictionary<string, string>? Fields = null)
{
    public static RoleAdminResult Ok() => new(RoleAdminStatus.Success);
    public static RoleAdminResult Fail(RoleAdminStatus status, IReadOnlyDictionary<string, string>? fields = null) =>
        new(status, fields);
}

public sealed record RoleItem(
    Guid Id,
    string Code,
    string Name,
    string Description,
    bool IsSystem,
    IReadOnlyList<string> Permissions,
    int UserCount);

public sealed record PermissionItem(
    string Code,
    string Name,
    string Module,
    bool RequiresContext);

public sealed record CreateRoleRequest(
    string? Code,
    string? Name,
    string? Description);

public sealed record UpdateRoleRequest(
    string? Name,
    string? Description);

public sealed record AssignPermissionsRequest(
    IReadOnlyList<string>? Permissions);

public sealed record AssignUserRolesRequest(
    IReadOnlyList<string>? Roles);
