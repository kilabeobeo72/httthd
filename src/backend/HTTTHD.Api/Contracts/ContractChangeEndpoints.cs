using HTTTHD.Api.Common;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;

namespace HTTTHD.Api.Contracts;

public static class ContractChangeEndpoints
{
    public static IServiceCollection AddContractLifecycle(this IServiceCollection services)
    {
        services.AddScoped<EffectiveContractTermsService>();
        services.AddScoped<ContractLifecycleService>();
        services.AddScoped<ContractChangeService>();
        services.AddScoped<IdempotentCommandExecutor>();
        foreach (var type in new[] { ContractChange.Addendum, ContractChange.Cancellation })
        {
            services.AddScoped<IWorkflowDocumentHandler>(provider => new ContractChangeWorkflowDocument(type,
                provider.GetRequiredService<AppDbContext>(), provider.GetRequiredService<ContractChangeService>(),
                provider.GetRequiredService<AuditWriter>(), provider.GetRequiredService<TimeProvider>()));
        }
        return services;
    }

    public static IEndpointRouteBuilder MapContractChangeEndpoints(this IEndpointRouteBuilder routes)
    {
        var contracts = routes.MapGroup("/api/contracts").AddEndpointFilter<WorkflowErrorFilter>();
        contracts.MapGet("/{id:guid}/changes", async (Guid id, HttpContext http, ContractChangeService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(http.GetActor().AccountId, id, ct))).RequirePermission("CONTRACT_VIEW");
        MapType(routes, contracts, "addenda", ContractChange.Addendum);
        MapType(routes, contracts, "cancellations", ContractChange.Cancellation);
        contracts.MapPost("/{id:guid}/revisions", async (Guid id, HttpContext http, ContractService service, CancellationToken ct) =>
            Results.Ok(await service.ReviseRejectedAsync(http.GetActor().AccountId, id, ct))).RequirePermission("CONTRACT_CREATE");
        return routes;
    }

    private static void MapType(IEndpointRouteBuilder routes, RouteGroupBuilder contracts, string path, string type)
    {
        var permission = ContractChangeService.Permission(type);
        contracts.MapPost($"/{{id:guid}}/{path}", async (Guid id, ContractChangeInput input, HttpContext http,
            ContractChangeService service, CancellationToken ct) =>
            Results.Ok(await service.CreateAsync(http.GetActor().AccountId, id, type, WorkflowEndpoints.Key(http), input, ct)))
            .RequirePermission(permission);
        var documents = routes.MapGroup($"/api/contract-{path}/{{id:guid}}").AddEndpointFilter<WorkflowErrorFilter>();
        documents.MapGet("", async (Guid id, HttpContext http, ContractChangeService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(http.GetActor().AccountId, type, id, ct))).RequirePermission("CONTRACT_VIEW");
        documents.MapPut("", async (Guid id, ContractChangeInput input, HttpContext http,
            ContractChangeService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(http.GetActor().AccountId, type, id, input, ct))).RequirePermission(permission);
        documents.MapPost("/submit", async (Guid id, SubmitInput input, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.SubmitAsync(http.GetActor().AccountId, type, id, WorkflowEndpoints.Key(http), input, ct)))
            .RequirePermission(permission);
        documents.MapGet("/approval-history", async (Guid id, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.HistoryAsync(http.GetActor().AccountId, type, id, ct))).RequirePermission("CONTRACT_VIEW");
    }
}
