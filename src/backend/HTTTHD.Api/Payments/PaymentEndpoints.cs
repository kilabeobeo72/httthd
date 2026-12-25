using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;
using Microsoft.Extensions.DependencyInjection.Extensions;
using HTTTHD.Api.Pricing;

namespace HTTTHD.Api.Payments;

public static class PaymentEndpoints
{
    public static IServiceCollection AddPaymentServices(this IServiceCollection services, bool enableDevelopmentSampleSource = false)
    {
        services.TryAddScoped<IBillingSource, PricingBillingSource>();
        if (enableDevelopmentSampleSource) services.AddScoped<IBillingSource, DevelopmentSampleBillingSource>();
        services.AddScoped<PaymentDocumentStore>();
        services.AddScoped<PaymentService>();
        services.AddScoped<IWorkflowDocumentHandler>(provider => new PaymentWorkflowDocument("PaymentStatement",
            provider.GetRequiredService<AppDbContext>(), provider.GetRequiredService<PaymentDocumentStore>(), provider.GetRequiredService<AuditWriter>()));
        services.AddScoped<IWorkflowDocumentHandler>(provider => new PaymentWorkflowDocument("PaymentAdjustment",
            provider.GetRequiredService<AppDbContext>(), provider.GetRequiredService<PaymentDocumentStore>(), provider.GetRequiredService<AuditWriter>()));
        services.AddScoped<IWorkflowDocumentHandler, PaymentCancellationWorkflowDocument>();
        return services;
    }

    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/payments");
        group.AddEndpointFilter<WorkflowErrorFilter>();
        group.MapGet("", async (int? page, int? pageSize, string? search, HttpContext http, PaymentService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(http.GetActor().AccountId, page ?? 1, pageSize ?? 20, search, ct))).RequirePermission("PAYMENT_VIEW");
        group.MapGet("/source", async (Guid contractId, DateOnly periodStart, DateOnly periodEnd, HttpContext http,
            PaymentService service, CancellationToken ct) => Results.Ok(await service.PreviewAsync(http.GetActor().AccountId,
                new(contractId, periodStart, periodEnd), ct))).RequirePermission("PAYMENT_CREATE");
        group.MapGet("/{id:guid}", async (Guid id, HttpContext http, PaymentService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(http.GetActor().AccountId, id, ct))).RequirePermission("PAYMENT_VIEW");
        group.MapPost("", async (CreatePaymentInput input, HttpContext http, PaymentService service, CancellationToken ct) =>
            Results.Json(await service.CreateAsync(http.GetActor().AccountId, Key(http), input, ct), statusCode: 201)).RequirePermission("PAYMENT_CREATE");
        group.MapPut("/{id:guid}/lines", async (Guid id, UpdatePaymentInput input, HttpContext http, PaymentService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(http.GetActor().AccountId, id, Key(http), input, ct))).RequirePermission("PAYMENT_UPDATE");
        group.MapPost("/{id:guid}/reconcile", async (Guid id, VersionInput input, HttpContext http, PaymentService service, CancellationToken ct) =>
            Results.Ok(await service.ReconcileAsync(http.GetActor().AccountId, id, Key(http), input.Version, ct))).RequirePermission("PAYMENT_UPDATE");
        group.MapPost("/{id:guid}/adjustments", async (Guid id, PaymentChangeInput input, HttpContext http, PaymentService service, CancellationToken ct) =>
            Results.Json(await service.AdjustAsync(http.GetActor().AccountId, id, Key(http), input, ct), statusCode: 201)).RequirePermission("PAYMENT_ADJUST");
        group.MapPost("/{id:guid}/cancellations", async (Guid id, PaymentChangeInput input, HttpContext http, PaymentService service, CancellationToken ct) =>
            Results.Json(await service.CancelAsync(http.GetActor().AccountId, id, Key(http), input, ct), statusCode: 201)).RequirePermission("PAYMENT_ADJUST");
        group.MapPost("/{id:guid}/submit", async (Guid id, SubmitInput input, HttpContext http, PaymentDocumentStore store,
            WorkflowService workflow, CancellationToken ct) =>
        {
            var row = await store.VisibleAsync(http.GetActor().AccountId, id, ct);
            var type = row.Kind == "Original" ? "PaymentStatement" : "PaymentAdjustment";
            return Results.Ok(await workflow.SubmitAsync(http.GetActor().AccountId, type, id, Key(http), input, ct));
        }).RequirePermission("PAYMENT_SUBMIT");
        group.MapGet("/{id:guid}/approval-history", async (Guid id, HttpContext http, PaymentDocumentStore store,
            WorkflowService workflow, CancellationToken ct) =>
        {
            var row = await store.VisibleAsync(http.GetActor().AccountId, id, ct);
            return Results.Ok(await workflow.HistoryAsync(http.GetActor().AccountId,
                row.Kind == "Original" ? "PaymentStatement" : "PaymentAdjustment", id, ct));
        }).RequirePermission("PAYMENT_VIEW");

        var cancellations = endpoints.MapGroup("/api/payment-cancellations");
        cancellations.AddEndpointFilter<WorkflowErrorFilter>();
        cancellations.MapGet("/{id:guid}", async (Guid id, HttpContext http, PaymentDocumentStore store, CancellationToken ct) =>
            Results.Ok(PaymentDocumentStore.ToCancellationItem(await store.VisibleCancellationAsync(http.GetActor().AccountId, id, ct))))
            .RequirePermission("PAYMENT_VIEW");
        cancellations.MapPut("/{id:guid}", async (Guid id, PaymentChangeInput input, HttpContext http, PaymentService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateCancellationAsync(http.GetActor().AccountId, id, Key(http), input, ct))).RequirePermission("PAYMENT_ADJUST");
        cancellations.MapPost("/{id:guid}/submit", async (Guid id, SubmitInput input, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.SubmitAsync(http.GetActor().AccountId, "PaymentCancellation", id, Key(http), input, ct))).RequirePermission("PAYMENT_SUBMIT");
        cancellations.MapGet("/{id:guid}/approval-history", async (Guid id, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.HistoryAsync(http.GetActor().AccountId, "PaymentCancellation", id, ct))).RequirePermission("PAYMENT_VIEW");
        return endpoints;
    }

    private static Guid Key(HttpContext http) => Guid.TryParse(http.Request.Headers["Idempotency-Key"], out var value) && value != Guid.Empty
        ? value : throw WorkflowException.Invalid("idempotencyKey", "REQUIRED_UUID");
}
