using Microsoft.AspNetCore.Http;

namespace HTTTHD.Api.Identity.Authentication;

public static class AuthCookie
{
    public const string Name = "httthd.session";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Append(HttpContext context, string token, AuthSessionView session, TimeProvider clock)
    {
        var options = BaseOptions(context);
        if (session.Remembered)
        {
            options.Expires = session.ExpiresAtUtc;
            options.MaxAge = session.ExpiresAtUtc - clock.GetUtcNow();
        }
        context.Response.Cookies.Append(Name, token, options);
    }

    public static void Clear(HttpContext context)
    {
        var options = BaseOptions(context);
        options.Expires = DateTimeOffset.UnixEpoch;
        options.MaxAge = TimeSpan.Zero;
        context.Response.Cookies.Delete(Name, options);
    }

    public static bool HasAllowedOrigin(HttpContext context)
    {
        var request = context.Request;
        if (!Uri.TryCreate(request.Headers.Origin.ToString(), UriKind.Absolute, out var origin)) return false;
        var supplied = origin.GetLeftPart(UriPartial.Authority);
        var expected = $"{request.Scheme}://{request.Host}";
        if (string.Equals(supplied, expected, StringComparison.OrdinalIgnoreCase)) return true;
        var configuration = context.RequestServices.GetRequiredService<IConfiguration>();
        return configuration.GetSection("Auth:AllowedOrigins").GetChildren().Any(entry =>
            string.Equals(entry.Value, supplied, StringComparison.OrdinalIgnoreCase));
    }

    private static CookieOptions BaseOptions(HttpContext context) => new()
    {
        HttpOnly = true,
        Secure = context.Request.IsHttps || !context.RequestServices
            .GetRequiredService<IHostEnvironment>().IsDevelopment(),
        SameSite = SameSiteMode.Lax,
        Path = "/api"
    };
}
