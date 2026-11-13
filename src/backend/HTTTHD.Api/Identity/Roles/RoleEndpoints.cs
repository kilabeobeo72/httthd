using HTTTHD.Api.Identity.Authorization;
using Microsoft.AspNetCore.Http;

namespace HTTTHD.Api.Identity.Roles;

public static class RoleEndpoints
{
    public static IEndpointRouteBuilder MapRoleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var rolesGroup = endpoints.MapGroup("/api/roles");
        rolesGroup.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        rolesGroup.MapGet("", async (RoleAdminService service, CancellationToken ct) =>
            Results.Ok(await service.ListRolesAsync(ct))
        ).RequireAnyPermission("ROLE_VIEW", "ROLE_ASSIGN");

        rolesGroup.MapGet("/{id:guid}", async (Guid id, RoleAdminService service, CancellationToken ct) =>
        {
            var result = await service.GetRoleAsync(id, ct);
            return result.Status == RoleAdminStatus.Success
                ? Results.Ok(result.Value)
                : Failure(result.Status, result.Fields);
        }).RequirePermission("ROLE_VIEW");

        rolesGroup.MapPost("", async (CreateRoleRequest request, HttpContext context, RoleAdminService service, CancellationToken ct) =>
        {
            var result = await service.CreateRoleAsync(context.GetActor().AccountId, request, ct);
            return result.Status == RoleAdminStatus.Success
                ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
                : Failure(result.Status, result.Fields);
        }).RequirePermission("ROLE_MANAGE");

        rolesGroup.MapPut("/{id:guid}", async (Guid id, UpdateRoleRequest request, HttpContext context, RoleAdminService service, CancellationToken ct) =>
        {
            var result = await service.UpdateRoleAsync(context.GetActor().AccountId, id, request, ct);
            return result.Status == RoleAdminStatus.Success
                ? Results.Ok(result.Value)
                : Failure(result.Status, result.Fields);
        }).RequirePermission("ROLE_MANAGE");

        rolesGroup.MapPut("/{id:guid}/permissions", async (Guid id, AssignPermissionsRequest request, HttpContext context, RoleAdminService service, CancellationToken ct) =>
        {
            var result = await service.AssignPermissionsAsync(context.GetActor().AccountId, id, request, ct);
            return result.Status == RoleAdminStatus.Success
                ? Results.NoContent()
                : Failure(result.Status, result.Fields);
        }).RequirePermission("PERM_ASSIGN");

        var permissionsGroup = endpoints.MapGroup("/api/permissions");
        permissionsGroup.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        permissionsGroup.MapGet("", async (RoleAdminService service, CancellationToken ct) =>
            Results.Ok(await service.ListPermissionsAsync(ct))
        ).RequirePermission("ROLE_VIEW");

        var usersRoleGroup = endpoints.MapGroup("/api/users");
        usersRoleGroup.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        usersRoleGroup.MapPut("/{id:guid}/roles", async (Guid id, AssignUserRolesRequest request, HttpContext context, RoleAdminService service, CancellationToken ct) =>
        {
            var result = await service.AssignUserRolesAsync(context.GetActor().AccountId, id, request, ct);
            return result.Status == RoleAdminStatus.Success
                ? Results.NoContent()
                : Failure(result.Status, result.Fields);
        }).RequirePermission("ROLE_ASSIGN");

        return endpoints;
    }

    private static IResult Failure(RoleAdminStatus status, IReadOnlyDictionary<string, string>? fields) => status switch
    {
        RoleAdminStatus.InvalidInput => Results.Json(new { code = "INVALID_INPUT", message = "INVALID_INPUT", fields },
            statusCode: StatusCodes.Status400BadRequest),
        RoleAdminStatus.Duplicate => Results.Json(new { code = "DUPLICATE_FIELD", message = "DUPLICATE_FIELD", fields },
            statusCode: StatusCodes.Status409Conflict),
        RoleAdminStatus.NotFound => Error(StatusCodes.Status404NotFound, "NOT_FOUND"),
        RoleAdminStatus.TargetNotAllowed => Error(StatusCodes.Status403Forbidden, "TARGET_NOT_ALLOWED"),
        _ => Error(StatusCodes.Status500InternalServerError, "UNEXPECTED")
    };

    private static IResult Error(int statusCode, string code) =>
        Results.Json(new { code, message = code }, statusCode: statusCode);
}
