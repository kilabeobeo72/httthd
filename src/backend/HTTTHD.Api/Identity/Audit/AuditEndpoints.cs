using HTTTHD.Api.Identity.Authorization;
using Microsoft.AspNetCore.Http;

namespace HTTTHD.Api.Identity.Audit;

public static class AuditEndpoints
{
    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/audit", async (int? page, int? pageSize, string? actor, string? target,
            string? action, string? from, string? to, AuditService service, HttpContext context,
            CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (!AuditQueryParser.TryParse(page, pageSize, actor, target, action, from, to,
                    out var query, out var errors))
                return Results.Json(new { code = "INVALID_INPUT", message = "INVALID_INPUT", fields = errors },
                    statusCode: StatusCodes.Status400BadRequest);
            return Results.Ok(await service.SearchAsync(query, cancellationToken));
        }).RequirePermission("AUDIT_VIEW");

        return endpoints;
    }
}
