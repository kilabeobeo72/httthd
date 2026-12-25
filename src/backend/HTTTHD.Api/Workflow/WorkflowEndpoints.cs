using HTTTHD.Api.Contracts;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using HTTTHD.Api.Pricing;

namespace HTTTHD.Api.Workflow;

public static class WorkflowEndpoints
{
    public static IServiceCollection AddWorkflowServices(this IServiceCollection services)
    {
        services.AddScoped<AuditWriter>();
        services.AddScoped<WorkflowConfigurationService>();
        services.AddScoped<ContractWorkflowDocument>();
        services.AddScoped<IWorkflowDocumentHandler>(provider => provider.GetRequiredService<ContractWorkflowDocument>());
        services.AddScoped<WorkflowDocumentRegistry>();
        services.AddScoped<WorkflowService>();
        services.AddScoped<WorkflowOutboxDispatcher>();
        return services;
    }

    public static IEndpointRouteBuilder MapWorkflowEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var config = endpoints.MapGroup("/api/workflow");
        config.AddEndpointFilter<WorkflowErrorFilter>();
        config.MapGet("/document-types", async (WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.TypesAsync(ct))).RequirePermission("WORKFLOW_CONFIG");
        config.MapPost("/document-types", async (DocumentTypeInput input, HttpContext http, WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Json(await service.SaveTypeAsync(http.GetActor().AccountId, null, input, ct), statusCode: 201))
            .RequirePermission("WORKFLOW_CONFIG");
        config.MapPut("/document-types/{code}", async (string code, DocumentTypeInput input, HttpContext http,
            WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.SaveTypeAsync(http.GetActor().AccountId, code, input, ct))).RequirePermission("WORKFLOW_CONFIG");
        config.MapGet("/roles", async (WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.RolesAsync(ct))).RequirePermission("WORKFLOW_CONFIG");
        config.MapGet("/assignee-options", async (string documentType, Guid roleId, WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.AssigneesAsync(documentType, roleId, ct))).RequirePermission("WORKFLOW_CONFIG");
        config.MapGet("/definitions", async (string? documentType, WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.DefinitionsAsync(documentType, ct))).RequirePermission("WORKFLOW_CONFIG");
        config.MapPost("/definitions", async (DefinitionInput input, HttpContext http, WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Json(await service.SaveAsync(http.GetActor().AccountId, null, input, ct), statusCode: 201)).RequirePermission("WORKFLOW_CONFIG");
        config.MapPut("/definitions/{id:guid}", async (Guid id, DefinitionInput input, HttpContext http,
            WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.SaveAsync(http.GetActor().AccountId, id, input, ct))).RequirePermission("WORKFLOW_CONFIG");
        config.MapPost("/definitions/{id:guid}/publish", async (Guid id, VersionInput input, HttpContext http,
            WorkflowConfigurationService service, CancellationToken ct) =>
            Results.Ok(await service.PublishAsync(http.GetActor().AccountId, id, input.Version, ct))).RequirePermission("WORKFLOW_CONFIG");

        var documents = endpoints.MapGroup("/api/contracts");
        documents.AddEndpointFilter<WorkflowErrorFilter>();
        documents.MapPost("/{id:guid}/submit", async (Guid id, SubmitInput input, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.SubmitAsync(http.GetActor().AccountId, id, Key(http), input, ct)))
            .RequirePermission("CONTRACT_SUBMIT");
        documents.MapGet("/{id:guid}/approval-history", async (Guid id, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.HistoryAsync(http.GetActor().AccountId, id, ct))).RequirePermission("CONTRACT_VIEW");
        documents.MapGet("/{id:guid}/approval-history/{instanceId:guid}/attachments/{fileId:guid}",
            async (Guid id, Guid instanceId, Guid fileId, HttpContext http, WorkflowService service, IContractFileStore store, CancellationToken ct) =>
            {
                var file = await service.HistoricalFileAsync(http.GetActor().AccountId, id, instanceId, fileId, store, ct);
                return Results.File(file.Content, file.ContentType, file.FileName);
            }).RequirePermission("CONTRACT_VIEW");

        endpoints.MapGet("/api/work-items", PersonalWork.ListAsync)
            .RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW", "PRICELIST_VIEW", "VOLUME_VIEW");

        var approvals = endpoints.MapGroup("/api/approvals");
        approvals.AddEndpointFilter<WorkflowErrorFilter>();
        approvals.MapGet("/inbox", async (int? page, int? pageSize, HttpContext http, WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.InboxAsync(http.GetActor().AccountId, page ?? 1, pageSize ?? 20, ct)))
            .RequirePermission("APPROVAL_ACTION");
        approvals.MapPost("/{id:guid}/decisions", async (Guid id, DecisionInput input, HttpContext http,
            WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.DecideAsync(http.GetActor().AccountId, id, Key(http), input, ct)))
            .RequirePermission("APPROVAL_ACTION");
        approvals.MapPost("/{id:guid}/assignments", async (Guid id, AssignmentInput input, HttpContext http,
            WorkflowService service, CancellationToken ct) =>
            Results.Ok(await service.ReassignAsync(http.GetActor().AccountId, id, Key(http), input, ct)))
            .RequirePermission("WORKFLOW_CONFIG");
        return endpoints;
    }

    internal static Guid Key(HttpContext http) => Guid.TryParse(http.Request.Headers["Idempotency-Key"], out var key) && key != Guid.Empty
        ? key : throw WorkflowException.Invalid("idempotencyKey", "REQUIRED_UUID");
}

public sealed class WorkflowErrorFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try { return await next(context); }
        catch (WorkflowException error)
        {
            return Results.Json(new { code = error.Code, message = error.Code, fields = error.Fields }, statusCode: error.Status);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Json(new { code = "CONCURRENT_UPDATE" }, statusCode: 409);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Json(new { code = "CONCURRENT_UPDATE" }, statusCode: 409);
        }
    }
}
