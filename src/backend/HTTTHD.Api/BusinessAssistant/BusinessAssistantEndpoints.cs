using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;

namespace HTTTHD.Api.BusinessAssistant;

public static class BusinessAssistantEndpoints
{
    public static IServiceCollection AddBusinessAssistantServices(this IServiceCollection services)
    {
        services.AddScoped<BusinessContextReader>();
        services.AddScoped<BusinessAssistantService>();
        return services;
    }

    public static IEndpointRouteBuilder MapBusinessAssistantEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/business-assistant");
        group.AddEndpointFilter<WorkflowErrorFilter>();
        group.MapGet("/context", async (string? documentType, Guid? documentId, string? search, string? filter,
            HttpContext http, BusinessContextReader service, CancellationToken ct) =>
            Results.Ok(await service.ReadAsync(http.GetActor().AccountId, new(documentType, documentId, search, filter), ct)))
            .RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW");
        group.MapPost("/ask", async (AssistantQuestion input, HttpContext http, BusinessAssistantService service, CancellationToken ct) =>
            Results.Ok(await service.AskAsync(http.GetActor().AccountId, input, ct)))
            .RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW");
        return endpoints;
    }
}
