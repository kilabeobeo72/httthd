using System.Text;
using System.Text.Json;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;
using Microsoft.AspNetCore.Http;

namespace HTTTHD.Api.Signing;

public static class SigningEndpoints
{
    public static IServiceCollection AddSigningServices(this IServiceCollection services, IConfiguration? configuration = null)
    {
        var secret = configuration?["Signing:WebhookSecret"];
        services.AddSingleton(new MockESignOptions
        {
            WebhookSecret = string.IsNullOrWhiteSpace(secret) ? MockESignOptions.DefaultSecret : secret
        });
        services.AddScoped<IESignProvider, MockESignProvider>();
        services.AddScoped<SigningDocumentStore>();
        services.AddScoped<SigningService>();
        services.AddScoped<IWorkflowEventConsumer, SigningOutboxConsumer>();
        return services;
    }

    public static IEndpointRouteBuilder MapSigningEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var sessions = endpoints.MapGroup("/api/signing-sessions");
        sessions.AddEndpointFilter<WorkflowErrorFilter>();

        sessions.MapGet("/eligible", async (HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Ok(await service.ListEligibleAsync(http.GetActor().AccountId, ct)))
            .RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW", "ESIGN_REQUEST");

        sessions.MapGet("", async (int? page, int? pageSize, string? documentType, Guid? documentId,
            string? status, string? search, HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Ok(await service.ListSessionsAsync(
                http.GetActor().AccountId, page ?? 1, pageSize ?? 20,
                documentType, documentId, status, search, ct)))
            .RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW", "ESIGN_REQUEST");

        sessions.MapGet("/{id:guid}", async (Guid id, HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Ok(await service.GetSessionAsync(http.GetActor().AccountId, id, ct)))
            .RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW", "ESIGN_REQUEST");

        sessions.MapPost("", async (CreateSigningSessionInput input, HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Json(await service.CreateSessionAsync(
                http.GetActor().AccountId, WorkflowEndpoints.Key(http), input, ct), statusCode: 201))
            .RequirePermission("ESIGN_REQUEST");

        sessions.MapPost("/{id:guid}/dispatch", async (Guid id, HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Ok(await service.DispatchFromApiAsync(http.GetActor().AccountId, id, ct)))
            .RequirePermission("ESIGN_REQUEST");

        sessions.MapPost("/{id:guid}/retry", async (Guid id, RetrySigningSessionInput input, HttpContext http,
            SigningService service, CancellationToken ct) =>
            Results.Ok(await service.RetrySessionAsync(
                http.GetActor().AccountId, id, WorkflowEndpoints.Key(http), input, ct)))
            .RequirePermission("ESIGN_REQUEST");

        sessions.MapPost("/{id:guid}/cancel", async (Guid id, CancelSigningSessionInput input, HttpContext http,
            SigningService service, CancellationToken ct) =>
            Results.Ok(await service.CancelSessionAsync(
                http.GetActor().AccountId, id, WorkflowEndpoints.Key(http), input, ct)))
            .RequirePermission("ESIGN_REQUEST");

        sessions.MapPost("/{id:guid}/simulate-callback", async (Guid id, SimulateSigningCallbackInput input,
            HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Ok(await service.SimulateCallbackAsync(http.GetActor().AccountId, id, input, ct)))
            .RequirePermission("ESIGN_REQUEST");

        // Machine-to-machine e-sign provider webhook authenticated by X-ESign-Signature HMAC.
        var webhook = endpoints.MapGroup("/api/signing");
        webhook.AddEndpointFilter<WorkflowErrorFilter>();
        webhook.MapPost("/webhook", async (HttpRequest request, SigningService service, CancellationToken ct) =>
        {
            using var reader = new StreamReader(request.Body, Encoding.UTF8);
            var rawBody = await reader.ReadToEndAsync(ct);
            SigningWebhookInput? payload;
            try
            {
                payload = JsonSerializer.Deserialize<SigningWebhookInput>(rawBody, WorkflowJson.Options);
            }
            catch (JsonException)
            {
                throw WorkflowException.Invalid("payload", "INVALID_JSON");
            }
            if (payload is null) throw WorkflowException.Invalid("payload", "INVALID_JSON");
            var sig = request.Headers["X-ESign-Signature"].FirstOrDefault();
            return Results.Ok(await service.HandleWebhookAsync(payload, rawBody, sig, ct));
        });

        var issuances = endpoints.MapGroup("/api/issuances");
        issuances.AddEndpointFilter<WorkflowErrorFilter>();

        issuances.MapGet("", async (int? page, int? pageSize, string? documentType, Guid? documentId,
            string? search, HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Ok(await service.ListIssuancesAsync(
                http.GetActor().AccountId, page ?? 1, pageSize ?? 20,
                documentType, documentId, search, ct)))
            .RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW", "ESIGN_REQUEST");

        issuances.MapGet("/{id:guid}", async (Guid id, HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Ok(await service.GetIssuanceAsync(http.GetActor().AccountId, id, ct)))
            .RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW", "ESIGN_REQUEST");

        issuances.MapPost("", async (CreateIssuanceInput input, HttpContext http, SigningService service, CancellationToken ct) =>
            Results.Json(await service.IssueAsync(
                http.GetActor().AccountId, WorkflowEndpoints.Key(http), input, ct), statusCode: 201))
            .RequirePermission("ESIGN_REQUEST");

        issuances.MapGet("/{id:guid}/download", async (Guid id, HttpContext http, SigningService service, CancellationToken ct) =>
        {
            var file = await service.DownloadIssuanceAsync(http.GetActor().AccountId, id, ct);
            http.Response.Headers.CacheControl = "no-store";
            var inline = http.Request.Query["preview"] == "true";
            return Results.File(file.Content, file.ContentType, inline ? null : file.FileName);
        }).RequireAnyPermission("CONTRACT_VIEW", "PAYMENT_VIEW", "ESIGN_REQUEST");

        return endpoints;
    }
}
