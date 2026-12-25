using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Pricing;

public sealed class PriceListService(AppDbContext db, RecordScopeService scopes, CodeSequenceService sequences,
    AuditWriter audit, TimeProvider clock, IPermissionService permissions)
{
    public async Task<PriceListPage> ListAsync(Guid actor, int page, int pageSize, string? search, Guid? contractId,
        Guid? customerId, string? status, CancellationToken ct)
    {
        await RequireAsync(actor, "PRICELIST_VIEW", ct);
        var scope = await scopes.GetAsync(actor, ct);
        var query = db.PriceLists.AsNoTracking();
        if (!scope.ViewAll) query = query.Where(row => row.OwnerAccountId == actor);
        if (contractId is { } contract) query = query.Where(row => row.ContractId == contract);
        if (customerId is { } customer) query = query.Where(row => row.CustomerId == customer);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(row => row.Status == status.Trim());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLike(search.Trim())}%";
            query = query.Where(row => EF.Functions.ILike(row.Code, pattern) ||
                EF.Functions.ILike(row.ServiceCode, pattern) || EF.Functions.ILike(row.ServiceName, pattern));
        }
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await query.CountAsync(ct);
        var offset = ((long)page - 1) * pageSize;
        if (offset >= total) return new([], page, pageSize, total);
        var rows = await query.OrderByDescending(row => row.UpdatedAtUtc).ThenBy(row => row.Code)
            .Skip((int)offset).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(ToItem).ToList(), page, pageSize, total);
    }

    public async Task<PriceListItem> GetAsync(Guid actor, Guid id, CancellationToken ct)
    {
        await RequireAsync(actor, "PRICELIST_VIEW", ct);
        var row = await VisibleAsync(actor, id, ct);
        return ToItem(row);
    }

    public async Task<PriceListItem> CreateAsync(Guid actor, PriceListInput input, CancellationToken ct)
    {
        await RequireAsync(actor, "PRICELIST_CREATE", ct);
        var value = await NormalizeAsync(actor, input, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = clock.GetUtcNow();
        var row = new PriceList
        {
            Id = Guid.NewGuid(), Code = await sequences.NextAsync("BG", now, ct), CustomerId = value.CustomerId,
            ContractId = value.ContractId, ServiceId = value.ServiceId, ServiceCode = value.ServiceCode,
            ServiceName = value.ServiceName, Unit = value.Unit, UnitPrice = value.UnitPrice, TaxRate = value.TaxRate,
            EffectiveFrom = value.EffectiveFrom, EffectiveTo = value.EffectiveTo, Revision = 1,
            SupersedesId = input.SupersedesId, OwnerAccountId = actor, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        await EnsureNoOverlapAsync(row, null, ct);
        db.PriceLists.Add(row);
        await audit.WriteAsync(actor, "PRICELIST_CREATE", "PriceList", row.Id, null, Snapshot(row), null, ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToItem(row);
    }

    public async Task<PriceListItem> UpdateAsync(Guid actor, Guid id, int version, PriceListInput input, CancellationToken ct)
    {
        await RequireAsync(actor, "PRICELIST_UPDATE", ct);
        var value = await NormalizeAsync(actor, input, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await LockOwnedAsync(actor, id, ct);
        if (!PriceListStatus.IsEditable(row.Status)) throw WorkflowException.Conflict("PRICELIST_NOT_EDITABLE");
        if (row.Version != version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
        if (row.UsedInPayment) throw WorkflowException.Conflict("PRICELIST_USED_IN_PAYMENT");
        var before = Snapshot(row);
        row.CustomerId = value.CustomerId; row.ContractId = value.ContractId; row.ServiceId = value.ServiceId;
        row.ServiceCode = value.ServiceCode; row.ServiceName = value.ServiceName; row.Unit = value.Unit;
        row.UnitPrice = value.UnitPrice; row.TaxRate = value.TaxRate; row.EffectiveFrom = value.EffectiveFrom;
        row.EffectiveTo = value.EffectiveTo; row.SupersedesId = input.SupersedesId;
        await EnsureNoOverlapAsync(row, row.Id, ct);
        row.Version++; row.UpdatedAtUtc = clock.GetUtcNow();
        await audit.WriteAsync(actor, "PRICELIST_UPDATE", "PriceList", row.Id, before, Snapshot(row), null, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return ToItem(row);
    }

    internal async Task<PriceList> VisibleAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(actor, ct);
        var row = await db.PriceLists.SingleOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new WorkflowException(404, "PRICELIST_NOT_FOUND");
        if (!scope.ViewAll && row.OwnerAccountId != actor && !await IsAssignedApproverAsync(actor, id, ct))
            throw new WorkflowException(404, "PRICELIST_NOT_FOUND");
        return row;
    }

    private Task<bool> IsAssignedApproverAsync(Guid actor, Guid id, CancellationToken ct) =>
        db.ApprovalInstances.AnyAsync(instance => instance.DocumentType == "PriceList" && instance.DocumentId == id &&
            instance.Steps.Any(step => step.Assignments.Any(assignment => assignment.AssigneeId == actor)), ct);

    internal async Task<PriceList> LockAsync(Guid id, CancellationToken ct) =>
        await db.PriceLists.FromSqlInterpolated($"SELECT * FROM \"PriceLists\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(ct) ?? throw new WorkflowException(404, "PRICELIST_NOT_FOUND");

    internal async Task ValidateForSubmitAsync(PriceList row, CancellationToken ct)
    {
        if (row.UnitPrice < 0 || row.TaxRate is < 0 or > 100 || row.EffectiveFrom > row.EffectiveTo)
            throw WorkflowException.Invalid("priceList", "INVALID_VALUE");
        await EnsureNoOverlapAsync(row, row.Id, ct);
    }

    internal async Task<PriceList> TransitionAsync(Guid id, string status, Guid actor, CancellationToken ct)
    {
        var row = await LockAsync(id, ct);
        row.Status = status switch
        {
            "Submitted" => PriceListStatus.Submitted,
            "Approved" => PriceListStatus.Approved,
            "Rejected" => PriceListStatus.Rejected,
            "RevisionRequested" => PriceListStatus.RevisionRequested,
            _ => throw WorkflowException.Conflict("PRICELIST_INVALID_TRANSITION")
        };
        row.Version++; row.UpdatedAtUtc = clock.GetUtcNow();
        return row;
    }

    internal static object Snapshot(PriceList row) => new
    {
        row.Code, row.CustomerId, row.ContractId, row.ServiceId, row.ServiceCode, row.ServiceName, row.Unit,
        unitPrice = row.UnitPrice.ToString(CultureInfo.InvariantCulture), taxRate = row.TaxRate.ToString(CultureInfo.InvariantCulture),
        row.EffectiveFrom, row.EffectiveTo, row.Revision, row.Status, row.Version
    };

    internal static PriceListItem ToItem(PriceList row) => new(row.Id, row.Code, row.CustomerId, row.ContractId, row.ServiceId,
        row.ServiceCode, row.ServiceName, row.Unit, Text(row.UnitPrice), Text(row.TaxRate), row.EffectiveFrom, row.EffectiveTo,
        row.Revision, row.SupersedesId, row.UsedInPayment, row.Status, row.OwnerAccountId, row.CreatedAtUtc, row.UpdatedAtUtc, row.Version);

    internal static Guid ServiceId(string code) => new(SHA256.HashData(Encoding.UTF8.GetBytes("service:" + code))[..16]);
    internal static string Text(decimal value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    private async Task<(Guid? CustomerId, Guid? ContractId, Guid ServiceId, string ServiceCode, string ServiceName,
        string Unit, decimal UnitPrice, decimal TaxRate, DateOnly EffectiveFrom, DateOnly EffectiveTo)> NormalizeAsync(
        Guid actor, PriceListInput input, CancellationToken ct)
    {
        if (input.CustomerId is null && input.ContractId is null) throw WorkflowException.Invalid("scope", "REQUIRED");
        if (input.EffectiveFrom == default || input.EffectiveTo < input.EffectiveFrom)
            throw WorkflowException.Invalid("effectiveTo", "INVALID_PERIOD");
        var code = input.ServiceCode?.Trim().ToUpperInvariant() ?? "";
        var name = input.ServiceName?.Trim() ?? ""; var unit = input.Unit?.Trim() ?? "";
        if (code.Length is < 1 or > 80) throw WorkflowException.Invalid("serviceCode", "BETWEEN_1_AND_80");
        if (name.Length is < 1 or > 200) throw WorkflowException.Invalid("serviceName", "BETWEEN_1_AND_200");
        if (unit.Length is < 1 or > 40) throw WorkflowException.Invalid("unit", "BETWEEN_1_AND_40");
        if (!decimal.TryParse(input.UnitPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) || price < 0)
            throw WorkflowException.Invalid("unitPrice", "INVALID_DECIMAL");
        if (!decimal.TryParse(input.TaxRate, NumberStyles.Number, CultureInfo.InvariantCulture, out var tax) || tax is < 0 or > 100)
            throw WorkflowException.Invalid("taxRate", "INVALID_PERCENTAGE");
        if (input.ContractId is { } contractId)
        {
            var contract = await db.Contracts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == contractId, ct)
                ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
            if (contract.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
            if (input.CustomerId is { } customerId && customerId != contract.CustomerId)
                throw WorkflowException.Invalid("customerId", "MISMATCH");
            return (contract.CustomerId, contractId, input.ServiceId ?? ServiceId(code), code, name, unit, price, tax,
                input.EffectiveFrom, input.EffectiveTo);
        }
        var customer = await db.Customers.AsNoTracking().SingleOrDefaultAsync(row => row.Id == input.CustomerId, ct)
            ?? throw new WorkflowException(404, "CUSTOMER_NOT_FOUND");
        if (customer.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
        if (customer.Status != CustomerStatus.Active) throw WorkflowException.Conflict("CUSTOMER_SUSPENDED");
        return (customer.Id, null, input.ServiceId ?? ServiceId(code), code, name, unit, price, tax,
            input.EffectiveFrom, input.EffectiveTo);
    }

    private async Task EnsureNoOverlapAsync(PriceList row, Guid? excluding, CancellationToken ct)
    {
        var query = db.PriceLists.Where(item => item.Id != excluding && item.ServiceCode == row.ServiceCode &&
            (item.Status == PriceListStatus.Approved || item.Status == PriceListStatus.Submitted) &&
            item.EffectiveFrom <= row.EffectiveTo && row.EffectiveFrom <= item.EffectiveTo &&
            ((row.ContractId != null && item.ContractId == row.ContractId) ||
             (row.ContractId == null && item.ContractId == null && item.CustomerId == row.CustomerId)));
        if (await query.AnyAsync(ct)) throw WorkflowException.Conflict("PRICELIST_EFFECTIVE_OVERLAP");
    }

    private async Task<PriceList> LockOwnedAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var row = await LockAsync(id, ct);
        if (row.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
        return row;
    }

    private async Task RequireAsync(Guid actor, string permission, CancellationToken ct)
    {
        if (!await permissions.HasPermissionAsync(actor, permission, ct)) throw new WorkflowException(403, "FORBIDDEN");
    }

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
