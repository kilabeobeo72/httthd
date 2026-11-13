using HTTTHD.Api.Identity.Authentication;
using Microsoft.AspNetCore.Http;

namespace HTTTHD.Api.Identity.Authorization;

/// <summary>
/// Shared guard for protected API routes (T09.1). Order of checks:
/// 1. CSRF: state-changing methods need an allowed Origin (403 CSRF_ORIGIN_INVALID).
/// 2. Session: missing/expired/revoked → 401 SESSION_INVALID; account Locked → 423 ACCOUNT_LOCKED.
/// 3. Restricted session (must change password first) → 403 SESSION_RESTRICTED.
/// 4. Permission read from the database now → 403 FORBIDDEN when the effective set lacks every allowed code.
/// On success the <see cref="AuthSessionView"/> is stored in <c>HttpContext.Items</c>.
/// </summary>
public sealed class RequirePermissionFilter(string[] permissionCodes) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = "no-store";
        if (!HttpMethods.IsGet(http.Request.Method) && !HttpMethods.IsHead(http.Request.Method) &&
            !AuthCookie.HasAllowedOrigin(http))
            return Error(StatusCodes.Status403Forbidden, "CSRF_ORIGIN_INVALID");

        var auth = http.RequestServices.GetRequiredService<AuthService>();
        var result = await auth.GetSessionAsync(AuthCookie.Read(http.Request), http.RequestAborted);
        if (result.Status == SessionStatus.Locked)
            return Error(StatusCodes.Status423Locked, "ACCOUNT_LOCKED");
        if (result.Status != SessionStatus.Valid)
            return Error(StatusCodes.Status401Unauthorized, "SESSION_INVALID");
        if (result.Session!.Kind != AuthSessionKind.Normal)
            return Error(StatusCodes.Status403Forbidden, "SESSION_RESTRICTED");

        var permissions = http.RequestServices.GetRequiredService<IPermissionService>();
        var effective = await permissions.GetEffectivePermissionsAsync(result.Session.AccountId, http.RequestAborted);
        if (!permissionCodes.Any(effective.Contains))
            return Error(StatusCodes.Status403Forbidden, "FORBIDDEN");

        http.Items[typeof(AuthSessionView)] = result.Session;
        return await next(context);
    }

    internal static IResult Error(int statusCode, string code) =>
        Results.Json(new { code, message = code }, statusCode: statusCode);
}

public static class PermissionEndpointExtensions
{
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permissionCode)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(new RequirePermissionFilter([permissionCode]));

    public static TBuilder RequireAnyPermission<TBuilder>(this TBuilder builder, params string[] permissionCodes)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(new RequirePermissionFilter(permissionCodes));

    /// <summary>The authenticated actor stored by <see cref="RequirePermissionFilter"/>.</summary>
    public static AuthSessionView GetActor(this HttpContext context) =>
        (AuthSessionView)(context.Items[typeof(AuthSessionView)]
            ?? throw new InvalidOperationException("RequirePermission must run before GetActor."));
}
