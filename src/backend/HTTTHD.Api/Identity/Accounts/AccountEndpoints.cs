using HTTTHD.Api.Identity.Authorization;
using Microsoft.AspNetCore.Http;

namespace HTTTHD.Api.Identity.Accounts;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/users");
        group.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        group.MapGet("", async (int? page, int? pageSize, string? search, string? status, string? role,
            AccountAdminService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.ListAsync(new UserListQuery(page ?? 1, pageSize ?? 20, search, status, role),
                cancellationToken))).RequirePermission("USER_VIEW");

        group.MapPost("", async (CreateUserRequest request, HttpContext context, AccountAdminService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.CreateAsync(context.GetActor().AccountId,
                new CreateUserCommand(request.UserName, request.Email, request.FullName, request.CitizenId,
                    request.PhoneNumber, request.Password), cancellationToken);
            return result.Status == AccountStatus.Success
                ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
                : Failure(result.Status, result.Fields);
        }).RequirePermission("USER_CREATE");

        group.MapPost("/{id:guid}/reset-password", async (Guid id, ResetPasswordRequest request,
            HttpContext context, AccountAdminService service, CancellationToken cancellationToken) =>
        {
            var result = await service.ResetPasswordAsync(context.GetActor().AccountId, id,
                request.NewPassword, cancellationToken);
            return result.Status == AccountStatus.Success ? Results.NoContent() : Failure(result.Status, result.Fields);
        }).RequirePermission("USER_RESET_PASSWORD");

        group.MapPost("/{id:guid}/lock", async (Guid id, ReasonRequest request, HttpContext context,
            AccountAdminService service, CancellationToken cancellationToken) =>
        {
            var result = await service.LockAsync(context.GetActor().AccountId, id, request.Reason, cancellationToken);
            return result.Status == AccountStatus.Success ? Results.NoContent() : Failure(result.Status, result.Fields);
        }).RequirePermission("USER_LOCK");

        group.MapPost("/{id:guid}/unlock", async (Guid id, ReasonRequest? request, HttpContext context,
            AccountAdminService service, CancellationToken cancellationToken) =>
        {
            var result = await service.UnlockAsync(context.GetActor().AccountId, id, request?.Reason, cancellationToken);
            return result.Status == AccountStatus.Success ? Results.NoContent() : Failure(result.Status, result.Fields);
        }).RequirePermission("USER_LOCK");

        return endpoints;
    }

    private static IResult Failure(AccountStatus status, IReadOnlyDictionary<string, string>? fields) => status switch
    {
        AccountStatus.InvalidInput => Results.Json(new { code = "INVALID_INPUT", message = "INVALID_INPUT", fields },
            statusCode: StatusCodes.Status400BadRequest),
        AccountStatus.Duplicate => Results.Json(new { code = "DUPLICATE_FIELD", message = "DUPLICATE_FIELD", fields },
            statusCode: StatusCodes.Status409Conflict),
        AccountStatus.NotFound => Error(StatusCodes.Status404NotFound, "USER_NOT_FOUND"),
        AccountStatus.TargetNotAllowed => Error(StatusCodes.Status403Forbidden, "TARGET_NOT_ALLOWED"),
        AccountStatus.StateConflict => Error(StatusCodes.Status409Conflict, "ACCOUNT_STATE_CONFLICT"),
        _ => Error(StatusCodes.Status500InternalServerError, "UNEXPECTED")
    };

    private static IResult Error(int statusCode, string code) =>
        Results.Json(new { code, message = code }, statusCode: statusCode);

    public sealed record CreateUserRequest(string? UserName, string? Email, string? FullName,
        string? CitizenId, string? PhoneNumber, string? Password);
    public sealed record ResetPasswordRequest(string? NewPassword);
    public sealed record ReasonRequest(string? Reason);
}
