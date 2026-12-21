using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Workflow;

/// <summary>Contract-specific rules and locking, shared by all approval commands.</summary>
public sealed class ContractWorkflowDocument(AppDbContext db, RecordScopeService scopes)
{
    public async Task<Contract> VisibleAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(actor, ct);
        return await scope.Apply(db.Contracts.AsNoTracking()).SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
    }

    public async Task<Contract> LockAsync(Guid id, CancellationToken ct)
    {
        var known = await db.Contracts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        var customer = await db.Customers.FromSqlInterpolated(
            $"SELECT * FROM \"Customers\" WHERE \"Id\" = {known.CustomerId} FOR SHARE")
            .AsNoTracking().SingleAsync(ct);
        var contract = await db.Contracts.FromSqlInterpolated(
            $"SELECT * FROM \"Contracts\" WHERE \"Id\" = {id} FOR UPDATE").SingleAsync(ct);
        if (customer.Status != CustomerStatus.Active) throw WorkflowException.Conflict("CUSTOMER_SUSPENDED");
        return contract;
    }

    public async Task<string> SnapshotAsync(Contract contract, CancellationToken ct)
    {
        var input = new ContractInput(contract.CustomerId, contract.StartDate, contract.EndDate, contract.Value,
            contract.CurrencyCode, contract.PaymentTerms, contract.ServiceTerms, contract.PaymentPeriods);
        if (!ContractInputValidator.TryNormalize(input, true, out _, out var errors))
            throw new WorkflowException(400, "INVALID_INPUT", errors);
        if (!await db.Currencies.AnyAsync(row => row.Code == contract.CurrencyCode && row.IsActive, ct))
            throw WorkflowException.Invalid("currencyCode", "UNSUPPORTED");
        var customer = await db.Customers.AsNoTracking().Where(row => row.Id == contract.CustomerId)
            .Select(row => new { row.Id, row.Code, row.Name, row.TaxCode }).SingleAsync(ct);
        var attachments = await db.ContractAttachments.AsNoTracking()
            .Where(row => row.ContractId == contract.Id && row.RemovedAtUtc == null)
            .OrderBy(row => row.UploadedAtUtc).ThenBy(row => row.Id)
            .Select(row => new { row.Id, row.FileName, row.ContentType, row.SizeBytes }).ToListAsync(ct);
        return WorkflowJson.Serialize(new
        {
            contract.Id, contract.Code, customer, contract.StartDate, contract.EndDate, contract.Value,
            contract.CurrencyCode, contract.PaymentTerms, contract.ServiceTerms, contract.PaymentPeriods,
            contract.Version, attachments
        });
    }
}
