using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;

namespace HTTTHD.Api.Pricing;

public static class PricingEndpoints
{
    public static IServiceCollection AddPricingServices(this IServiceCollection services)
    {
        services.AddScoped<PriceListService>(); services.AddScoped<VolumeService>();
        services.AddScoped<IWorkflowDocumentHandler, PriceListWorkflowDocument>();
        return services;
    }

    public static IEndpointRouteBuilder MapPricingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var prices = endpoints.MapGroup("/api/pricelists"); prices.AddEndpointFilter<WorkflowErrorFilter>();
        prices.MapGet("", async (int? page, int? pageSize, string? search, Guid? contractId, Guid? customerId, string? status,
            HttpContext http, PriceListService service, CancellationToken ct) => Results.Ok(await service.ListAsync(http.GetActor().AccountId,
            page ?? 1, pageSize ?? 20, search, contractId, customerId, status, ct))).RequirePermission("PRICELIST_VIEW");
        prices.MapGet("/{id:guid}", async (Guid id, HttpContext http, PriceListService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(http.GetActor().AccountId, id, ct))).RequirePermission("PRICELIST_VIEW");
        prices.MapPost("", async (PriceListInput input, HttpContext http, PriceListService service, CancellationToken ct) =>
            Results.Json(await service.CreateAsync(http.GetActor().AccountId, input, ct), statusCode: 201)).RequirePermission("PRICELIST_CREATE");
        prices.MapPut("/{id:guid}", async (Guid id, PriceListInput input, HttpContext http, PriceListService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(http.GetActor().AccountId, id, input.Version, input, ct)))
            .RequirePermission("PRICELIST_UPDATE");
        prices.MapPost("/{id:guid}/submit", async (Guid id, VersionInput input, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.SubmitAsync(http.GetActor().AccountId, "PriceList", id, Key(http), new SubmitInput(input.Version), ct)))
            .RequirePermission("PRICELIST_SUBMIT");
        prices.MapGet("/{id:guid}/approval-history", async (Guid id, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.HistoryAsync(http.GetActor().AccountId, "PriceList", id, ct))).RequirePermission("PRICELIST_VIEW");

        var volumes = endpoints.MapGroup("/api/volumes"); volumes.AddEndpointFilter<WorkflowErrorFilter>();
        volumes.MapGet("", async (int? page, int? pageSize, Guid? contractId, DateOnly? periodStart, DateOnly? periodEnd, string? status,
            HttpContext http, VolumeService service, CancellationToken ct) => Results.Ok(await service.ListAsync(http.GetActor().AccountId,
            page ?? 1, pageSize ?? 20, contractId, periodStart, periodEnd, status, ct))).RequirePermission("VOLUME_VIEW");
        volumes.MapGet("/{id:guid}", async (Guid id, HttpContext http, VolumeService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(http.GetActor().AccountId, id, ct))).RequirePermission("VOLUME_VIEW");
        volumes.MapPost("", async (VolumeInput input, HttpContext http, VolumeService service, CancellationToken ct) =>
            Results.Json(await service.CreateAsync(http.GetActor().AccountId, input, ct), statusCode: 201)).RequirePermission("VOLUME_INPUT");
        volumes.MapPut("/{id:guid}", async (Guid id, VolumeInput input, HttpContext http, VolumeService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(http.GetActor().AccountId, id, input.Version, input, ct))).RequirePermission("VOLUME_INPUT");
        volumes.MapPost("/{id:guid}/confirm", async (Guid id, VersionInput input, HttpContext http, VolumeService service, CancellationToken ct) =>
            Results.Ok(await service.ConfirmAsync(http.GetActor().AccountId, id, input.Version, ct))).RequirePermission("VOLUME_CONFIRM_SUBMIT");
        volumes.MapPost("/{id:guid}/lock", async (Guid id, VersionInput input, HttpContext http, VolumeService service, CancellationToken ct) =>
            Results.Ok(await service.LockPeriodAsync(http.GetActor().AccountId, id, input.Version, ct))).RequirePermission("VOLUME_LOCK");
        volumes.MapPost("/{id:guid}/reopen", async (Guid id, VersionInput input, HttpContext http, VolumeService service, CancellationToken ct) =>
            Results.Ok(await service.ReopenAsync(http.GetActor().AccountId, id, input.Version, ct))).RequirePermission("VOLUME_UNLOCK");
        return endpoints;
    }

    private static Guid Key(HttpContext http) => Guid.TryParse(http.Request.Headers["Idempotency-Key"], out var key) && key != Guid.Empty
        ? key : throw WorkflowException.Invalid("idempotencyKey", "REQUIRED_UUID");
}
