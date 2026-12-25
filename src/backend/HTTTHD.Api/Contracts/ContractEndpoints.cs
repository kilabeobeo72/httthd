using HTTTHD.Api.Identity.Authorization;
using Microsoft.AspNetCore.Http;

namespace HTTTHD.Api.Contracts;

public static class ContractEndpoints
{
    public static IEndpointRouteBuilder MapContractEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/currencies", async (ContractService service, CancellationToken cancellationToken) =>
            Results.Ok(await service.ListCurrenciesAsync(cancellationToken)))
            .RequireAnyPermission("CONTRACT_VIEW", "CONTRACT_CREATE");

        var group = endpoints.MapGroup("/api/contracts");

        group.MapGet("", async (int? page, int? pageSize, string? search, Guid? customerId, string? status,
            HttpContext context, ContractService service, CancellationToken cancellationToken) =>
        {
            var result = await service.ListAsync(context.GetActor().AccountId,
                new ContractListQuery(page ?? 1, pageSize ?? 20, search, customerId, status), cancellationToken);
            return result.Page is not null ? Results.Ok(result.Page) : InvalidInput(result.Errors);
        }).RequirePermission("CONTRACT_VIEW");

        group.MapGet("/{id:guid}", async (Guid id, HttpContext context, ContractService service,
            CancellationToken cancellationToken) =>
            ToResponse(await service.GetAsync(context.GetActor().AccountId, id, cancellationToken)))
            .RequirePermission("CONTRACT_VIEW");

        group.MapPost("", async (ContractInput request, HttpContext context, ContractService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.CreateAsync(context.GetActor().AccountId, request, cancellationToken);
            return result.Outcome == ContractOutcome.Success
                ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
                : ToResponse(result);
        }).RequirePermission("CONTRACT_CREATE");

        group.MapPut("/{id:guid}", async (Guid id, UpdateContractRequest request, HttpContext context,
            ContractService service, CancellationToken cancellationToken) =>
            ToResponse(await service.UpdateAsync(context.GetActor().AccountId, id, request.Version,
                new ContractInput(request.CustomerId, request.StartDate, request.EndDate, request.Value,
                    request.CurrencyCode, request.PaymentTerms, request.ServiceTerms, request.PaymentPeriods),
                cancellationToken))).RequirePermission("CONTRACT_UPDATE");

        MapAttachmentEndpoints(group);
        return endpoints;
    }

    private static void MapAttachmentEndpoints(RouteGroupBuilder group)
    {
        // Multipart routes are exempt from the antiforgery middleware; the session cookie plus the
        // Origin check of RequirePermissionFilter is what protects them from cross-site requests.
        group.MapGet("/{id:guid}/attachments", async (Guid id, HttpContext context,
            ContractAttachmentService service, CancellationToken cancellationToken) =>
        {
            var result = await service.ListAsync(context.GetActor().AccountId, id, cancellationToken);
            return result.NotFound ? Error(StatusCodes.Status404NotFound, "CONTRACT_NOT_FOUND") : Results.Ok(result.Items);
        }).RequirePermission("CONTRACT_VIEW");

        group.MapGet("/{id:guid}/attachments/{fileId:guid}", async (Guid id, Guid fileId, HttpContext context,
            ContractAttachmentService service, CancellationToken cancellationToken) =>
        {
            var (outcome, file) = await service.DownloadAsync(context.GetActor().AccountId, id, fileId, cancellationToken);
            return outcome == AttachmentOutcome.Success
                ? Results.File(file!.Content, file.ContentType, context.Request.Query["preview"] == "true" ? null : file.FileName)
                : AttachmentFailure(new AttachmentResult(outcome));
        }).RequirePermission("CONTRACT_VIEW");

        group.MapPost("/{id:guid}/attachments", async (Guid id, IFormFile? file, int? paperVersion, HttpContext context,
            ContractAttachmentService service, CancellationToken cancellationToken) =>
        {
            var result = await service.AddAsync(context.GetActor().AccountId, id,
                (await ReadAsync(file, cancellationToken)) with { PaperVersion = paperVersion }, cancellationToken);
            return result.Outcome == AttachmentOutcome.Success
                ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
                : AttachmentFailure(result);
        }).DisableAntiforgery().RequirePermission("CONTRACT_UPDATE");

        group.MapPut("/{id:guid}/attachments/{fileId:guid}", async (Guid id, Guid fileId, IFormFile? file,
            HttpContext context, ContractAttachmentService service, CancellationToken cancellationToken) =>
        {
            var result = await service.ReplaceAsync(context.GetActor().AccountId, id, fileId,
                await ReadAsync(file, cancellationToken), cancellationToken);
            return result.Outcome == AttachmentOutcome.Success ? Results.Ok(result.Value) : AttachmentFailure(result);
        }).DisableAntiforgery().RequirePermission("CONTRACT_UPDATE");

        group.MapDelete("/{id:guid}/attachments/{fileId:guid}", async (Guid id, Guid fileId, HttpContext context,
            ContractAttachmentService service, CancellationToken cancellationToken) =>
        {
            var result = await service.RemoveAsync(context.GetActor().AccountId, id, fileId, cancellationToken);
            return result.Outcome == AttachmentOutcome.Success ? Results.NoContent() : AttachmentFailure(result);
        }).RequirePermission("CONTRACT_UPDATE");
    }

    // Reads at most one byte more than the limit, so an oversized upload is never fully buffered.
    private static async Task<AttachmentUpload> ReadAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null) return new AttachmentUpload(null, null, null);
        await using var input = file.OpenReadStream();
        var buffer = new byte[Math.Min(file.Length, AttachmentValidator.MaxBytes + 1L)];
        var read = 0;
        while (read < buffer.Length)
        {
            var count = await input.ReadAsync(buffer.AsMemory(read), cancellationToken);
            if (count == 0) break;
            read += count;
        }
        return new AttachmentUpload(file.FileName, file.ContentType, buffer.AsSpan(0, read).ToArray());
    }

    private static IResult AttachmentFailure(AttachmentResult result) => result.Outcome switch
    {
        AttachmentOutcome.InvalidFile => Results.Json(new
        {
            code = "INVALID_FILE", message = "INVALID_FILE", fields = new Dictionary<string, string?> { ["file"] = result.FileError }
        }, statusCode: StatusCodes.Status400BadRequest),
        AttachmentOutcome.ContractNotFound => Error(StatusCodes.Status404NotFound, "CONTRACT_NOT_FOUND"),
        AttachmentOutcome.AttachmentNotFound => Error(StatusCodes.Status404NotFound, "ATTACHMENT_NOT_FOUND"),
        AttachmentOutcome.Forbidden => Error(StatusCodes.Status403Forbidden, "FORBIDDEN"),
        AttachmentOutcome.CustomerSuspended => Error(StatusCodes.Status409Conflict, "CUSTOMER_SUSPENDED"),
        AttachmentOutcome.NotEditable => Error(StatusCodes.Status409Conflict, "CONTRACT_NOT_EDITABLE"),
        AttachmentOutcome.ConcurrentUpdate => Error(StatusCodes.Status409Conflict, "CONCURRENT_UPDATE"),
        AttachmentOutcome.LimitReached => Error(StatusCodes.Status409Conflict, "ATTACHMENT_LIMIT"),
        _ => Error(StatusCodes.Status500InternalServerError, "UNEXPECTED")
    };

    private static IResult ToResponse(ContractResult result) => result.Outcome switch
    {
        ContractOutcome.Success => Results.Ok(result.Value),
        ContractOutcome.InvalidInput => InvalidInput(result.Fields),
        ContractOutcome.NotFound => Error(StatusCodes.Status404NotFound, "CONTRACT_NOT_FOUND"),
        ContractOutcome.Forbidden => Error(StatusCodes.Status403Forbidden, "FORBIDDEN"),
        ContractOutcome.CustomerSuspended => Error(StatusCodes.Status409Conflict, "CUSTOMER_SUSPENDED"),
        ContractOutcome.NotEditable => Error(StatusCodes.Status409Conflict, "CONTRACT_NOT_EDITABLE"),
        ContractOutcome.ConcurrentUpdate => Error(StatusCodes.Status409Conflict, "CONCURRENT_UPDATE"),
        _ => Error(StatusCodes.Status500InternalServerError, "UNEXPECTED")
    };

    private static IResult InvalidInput(IReadOnlyDictionary<string, string>? fields) =>
        Results.Json(new { code = "INVALID_INPUT", message = "INVALID_INPUT", fields },
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult Error(int statusCode, string code) =>
        Results.Json(new { code, message = code }, statusCode: statusCode);

    public sealed record UpdateContractRequest(int? Version, Guid? CustomerId, DateOnly? StartDate, DateOnly? EndDate,
        decimal? Value, string? CurrencyCode, string? PaymentTerms, string? ServiceTerms, decimal? PaymentPeriods);
}
