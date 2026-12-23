using Microsoft.AspNetCore.Http;
using HTTTHD.Api.Identity.Authorization;

namespace HTTTHD.Api.Identity.Authentication;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth");
        group.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        group.MapPost("/login", async (LoginRequest request, AuthService service, IPermissionService permissions,
            TimeProvider clock, HttpContext context, CancellationToken cancellationToken) =>
        {
            if (!AuthCookie.HasAllowedOrigin(context))
                return Error(StatusCodes.Status403Forbidden, "CSRF_ORIGIN_INVALID");
            var result = await service.LoginAsync(new LoginCommand(request.Identifier ?? string.Empty,
                request.Password ?? string.Empty, request.RememberSession), cancellationToken);
            if (result.Status == LoginStatus.InvalidInput)
                return Error(StatusCodes.Status400BadRequest, "INVALID_INPUT");
            if (result.Status == LoginStatus.InvalidCredentials)
                return Error(StatusCodes.Status401Unauthorized, "INVALID_CREDENTIALS");
            if (result.Status == LoginStatus.Locked)
                return Error(StatusCodes.Status423Locked, "ACCOUNT_LOCKED");
            var response = await ToResponseAsync(result.Session!, permissions, cancellationToken);
            AuthCookie.Append(context, result.Token!, result.Session!, clock);
            return Results.Ok(response);
        });

        group.MapGet("/session", async (AuthService service, IPermissionService permissions, HttpContext context,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetSessionAsync(AuthCookie.Read(context.Request), cancellationToken);
            if (result.Status == SessionStatus.Locked)
                return Error(StatusCodes.Status423Locked, "ACCOUNT_LOCKED");
            if (result.Status != SessionStatus.Valid)
                return Error(StatusCodes.Status401Unauthorized, "SESSION_INVALID");
            return Results.Ok(await ToResponseAsync(result.Session!, permissions, cancellationToken));
        });

        group.MapPost("/change-password", async (ChangePasswordRequest request, AuthService service,
            HttpContext context, CancellationToken cancellationToken) =>
        {
            if (!AuthCookie.HasAllowedOrigin(context))
                return Error(StatusCodes.Status403Forbidden, "CSRF_ORIGIN_INVALID");
            if (string.IsNullOrEmpty(request.CurrentPassword) || string.IsNullOrEmpty(request.NewPassword))
                return Error(StatusCodes.Status400BadRequest, "INVALID_INPUT");
            var result = await service.ChangePasswordAsync(AuthCookie.Read(context.Request),
                request.CurrentPassword, request.NewPassword, cancellationToken);
            if (result == ChangePasswordStatus.InvalidSession)
                return Error(StatusCodes.Status401Unauthorized, "SESSION_INVALID");
            if (result == ChangePasswordStatus.Locked)
                return Error(StatusCodes.Status423Locked, "ACCOUNT_LOCKED");
            if (result == ChangePasswordStatus.InvalidCurrentPassword)
                return Error(StatusCodes.Status400BadRequest, "INVALID_CURRENT_PASSWORD");
            if (result == ChangePasswordStatus.WeakPassword)
                return Error(StatusCodes.Status400BadRequest, "WEAK_PASSWORD");
            if (result == ChangePasswordStatus.SameAsCurrent)
                return Error(StatusCodes.Status400BadRequest, "PASSWORD_UNCHANGED");
            AuthCookie.Clear(context);
            return Results.NoContent();
        });

        group.MapPost("/logout", async (AuthService service, HttpContext context,
            CancellationToken cancellationToken) =>
        {
            if (!AuthCookie.HasAllowedOrigin(context))
                return Error(StatusCodes.Status403Forbidden, "CSRF_ORIGIN_INVALID");
            await service.LogoutAsync(AuthCookie.Read(context.Request), cancellationToken);
            AuthCookie.Clear(context);
            return Results.NoContent();
        });

        return endpoints;
    }

    private static async Task<object> ToResponseAsync(AuthSessionView session, IPermissionService permissions,
        CancellationToken cancellationToken)
    {
        var codes = session.Kind == AuthSessionKind.Normal
            ? (await permissions.GetEffectivePermissionsAsync(session.AccountId, cancellationToken))
                .OrderBy(code => code, StringComparer.Ordinal).ToArray()
            : Array.Empty<string>();
        return new
        {
            kind = session.Kind == AuthSessionKind.Normal ? "normal" : "restricted",
            accountId = session.AccountId,
            displayName = session.DisplayName,
            permissions = codes
        };
    }

    private static IResult Error(int statusCode, string code) =>
        Results.Json(new { code, message = code }, statusCode: statusCode);

    private sealed record LoginRequest(string? Identifier, string? Password, bool RememberSession);
    private sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);
}

public sealed class NormalSessionFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var service = context.HttpContext.RequestServices.GetRequiredService<AuthService>();
        var result = await service.GetSessionAsync(AuthCookie.Read(context.HttpContext.Request),
            context.HttpContext.RequestAborted);
        if (result.Status == SessionStatus.Locked)
            return Results.Json(new { code = "ACCOUNT_LOCKED" }, statusCode: StatusCodes.Status423Locked);
        if (result.Status != SessionStatus.Valid)
            return Results.Json(new { code = "SESSION_INVALID" }, statusCode: StatusCodes.Status401Unauthorized);
        if (result.Session!.Kind != AuthSessionKind.Normal)
            return Results.Json(new { code = "SESSION_RESTRICTED" }, statusCode: StatusCodes.Status403Forbidden);
        context.HttpContext.Items[typeof(AuthSessionView)] = result.Session;
        return await next(context);
    }
}
