using HTTTHD.Api.Identity.Authorization;
using Microsoft.AspNetCore.Http;

namespace HTTTHD.Api.Customers;

public static class CustomerEndpoints
{
    public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customers");

        group.MapGet("", async (int? page, int? pageSize, string? search, string? status, HttpContext context,
            CustomerService service, CancellationToken cancellationToken) =>
        {
            var result = await service.ListAsync(context.GetActor().AccountId,
                new CustomerListQuery(page ?? 1, pageSize ?? 20, search, status), cancellationToken);
            return result.Page is not null ? Results.Ok(result.Page) : InvalidInput(result.Errors);
        }).RequirePermission("CUSTOMER_VIEW");

        group.MapGet("/{id:guid}", async (Guid id, HttpContext context, CustomerService service,
            CancellationToken cancellationToken) =>
            ToResponse(await service.GetAsync(context.GetActor().AccountId, id, cancellationToken)))
            .RequirePermission("CUSTOMER_VIEW");

        group.MapPost("", async (CustomerInput request, HttpContext context, CustomerService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.CreateAsync(context.GetActor().AccountId, request, cancellationToken);
            return result.Outcome == CustomerOutcome.Success
                ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
                : ToResponse(result);
        }).RequirePermission("CUSTOMER_MANAGE");

        group.MapPut("/{id:guid}", async (Guid id, UpdateCustomerRequest request, HttpContext context,
            CustomerService service, CancellationToken cancellationToken) =>
            ToResponse(await service.UpdateAsync(context.GetActor().AccountId, id, request.Version,
                new CustomerInput(request.Name, request.TaxCode, request.Address, request.Representative,
                    request.ContactEmail, request.ContactPhone), cancellationToken)))
            .RequirePermission("CUSTOMER_MANAGE");

        group.MapPost("/{id:guid}/suspend", async (Guid id, ReasonRequest? request, HttpContext context,
            CustomerService service, CancellationToken cancellationToken) =>
            ToResponse(await service.SuspendAsync(context.GetActor().AccountId, id, request?.Reason,
                cancellationToken))).RequirePermission("CUSTOMER_MANAGE");

        group.MapPost("/{id:guid}/reactivate", async (Guid id, ReasonRequest? request, HttpContext context,
            CustomerService service, CancellationToken cancellationToken) =>
            ToResponse(await service.ReactivateAsync(context.GetActor().AccountId, id, request?.Reason,
                cancellationToken))).RequirePermission("CUSTOMER_MANAGE");

        return endpoints;
    }

    private static IResult ToResponse(CustomerResult result) => result.Outcome switch
    {
        CustomerOutcome.Success => Results.Ok(result.Value),
        CustomerOutcome.InvalidInput => InvalidInput(result.Fields),
        CustomerOutcome.Duplicate => Results.Json(
            new { code = "DUPLICATE_FIELD", message = "DUPLICATE_FIELD", fields = result.Fields },
            statusCode: StatusCodes.Status409Conflict),
        CustomerOutcome.NotFound => Error(StatusCodes.Status404NotFound, "CUSTOMER_NOT_FOUND"),
        CustomerOutcome.Forbidden => Error(StatusCodes.Status403Forbidden, "FORBIDDEN"),
        CustomerOutcome.StateConflict => Error(StatusCodes.Status409Conflict, "STATE_CONFLICT"),
        CustomerOutcome.ConcurrentUpdate => Error(StatusCodes.Status409Conflict, "CONCURRENT_UPDATE"),
        _ => Error(StatusCodes.Status500InternalServerError, "UNEXPECTED")
    };

    private static IResult InvalidInput(IReadOnlyDictionary<string, string>? fields) =>
        Results.Json(new { code = "INVALID_INPUT", message = "INVALID_INPUT", fields },
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult Error(int statusCode, string code) =>
        Results.Json(new { code, message = code }, statusCode: statusCode);

    public sealed record UpdateCustomerRequest(int? Version, string? Name, string? TaxCode, string? Address,
        string? Representative, string? ContactEmail, string? ContactPhone);
    public sealed record ReasonRequest(string? Reason);
}
