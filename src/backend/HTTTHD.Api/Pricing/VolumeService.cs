using System.Globalization;
using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Pricing;

public sealed class VolumeService(AppDbContext db, RecordScopeService scopes, CodeSequenceService sequences,
    AuditWriter audit, TimeProvider clock, IPermissionService permissions)
{
    public async Task<VolumePage> ListAsync(Guid actor, int page, int pageSize, Guid? contractId, DateOnly? periodStart,
        DateOnly? periodEnd, string? status, CancellationToken ct)
    {
        await RequireAsync(actor, "VOLUME_VIEW", ct);
        var scope = await scopes.GetAsync(actor, ct);
        var query = db.VolumeEntries.AsNoTracking();
        if (!scope.ViewAll) query = query.Where(row => row.OwnerAccountId == actor);
        if (contractId is { } id) query = query.Where(row => row.ContractId == id);
        if (periodStart is { } start) query = query.Where(row => row.PeriodStart >= start);
        if (periodEnd is { } end) query = query.Where(row => row.PeriodEnd <= end);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(row => row.Status == status.Trim());
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await query.CountAsync(ct); var offset = ((long)page - 1) * pageSize;
        if (offset >= total) return new([], page, pageSize, total);
        var rows = await query.OrderByDescending(row => row.PeriodStart).ThenBy(row => row.Code)
            .Skip((int)offset).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(ToItem).ToList(), page, pageSize, total);
    }

    public async Task<VolumeItem> GetAsync(Guid actor, Guid id, CancellationToken ct)
    {
        await RequireAsync(actor, "VOLUME_VIEW", ct);
        var row = await VisibleAsync(actor, id, ct); return ToItem(row);
    }

    public async Task<VolumeItem> CreateAsync(Guid actor, VolumeInput input, CancellationToken ct)
    {
        await RequireAsync(actor, "VOLUME_INPUT", ct);
        var value = await NormalizeAsync(actor, input, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = clock.GetUtcNow();
        var row = new VolumeEntry
        {
            Id = Guid.NewGuid(), Code = await sequences.NextAsync("SL", now, ct), ContractId = value.ContractId,
            CustomerId = value.CustomerId, ServiceId = value.ServiceId, ServiceCode = value.ServiceCode,
            ServiceName = value.ServiceName, Unit = value.Unit, Quantity = value.Quantity,
            PeriodStart = value.PeriodStart, PeriodEnd = value.PeriodEnd, SourceDocument = value.SourceDocument,
            OwnerAccountId = actor, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.VolumeEntries.Add(row);
        await audit.WriteAsync(actor, "VOLUME_CREATE", "VolumeEntry", row.Id, null, Snapshot(row), null, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return ToItem(row);
    }

    public async Task<VolumeItem> UpdateAsync(Guid actor, Guid id, int version, VolumeInput input, CancellationToken ct)
    {
        await RequireAsync(actor, "VOLUME_INPUT", ct);
        var value = await NormalizeAsync(actor, input, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await LockOwnedAsync(actor, id, ct);
        if (row.Status is not "Draft") throw WorkflowException.Conflict("VOLUME_NOT_EDITABLE");
        if (row.Version != version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
        var before = Snapshot(row);
        row.ServiceId = value.ServiceId; row.ServiceCode = value.ServiceCode; row.ServiceName = value.ServiceName;
        row.Unit = value.Unit; row.Quantity = value.Quantity; row.PeriodStart = value.PeriodStart;
        row.PeriodEnd = value.PeriodEnd; row.SourceDocument = value.SourceDocument;
        row.Version++; row.UpdatedAtUtc = clock.GetUtcNow();
        await audit.WriteAsync(actor, "VOLUME_UPDATE", "VolumeEntry", row.Id, before, Snapshot(row), null, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return ToItem(row);
    }

    public Task<VolumeItem> ConfirmAsync(Guid actor, Guid id, int version, CancellationToken ct) =>
        ChangeStatusAsync(actor, id, version, "Confirmed", "VOLUME_CONFIRM", "VOLUME_CONFIRM_SUBMIT", ct);

    public Task<VolumeItem> LockPeriodAsync(Guid actor, Guid id, int version, CancellationToken ct) =>
        ChangeStatusAsync(actor, id, version, "Locked", "VOLUME_LOCK", "VOLUME_LOCK", ct);

    public Task<VolumeItem> ReopenAsync(Guid actor, Guid id, int version, CancellationToken ct) =>
        ChangeStatusAsync(actor, id, version, "Draft", "VOLUME_REOPEN", "VOLUME_LOCK", ct);

    internal async Task<IReadOnlyList<VolumeEntry>> BillingRowsAsync(Guid contractId, DateOnly start, DateOnly end, CancellationToken ct) =>
        await db.VolumeEntries.Where(row => row.ContractId == contractId && row.PeriodStart == start && row.PeriodEnd == end &&
            (row.Status == "Confirmed" || row.Status == "Locked")).OrderBy(row => row.ServiceCode).ThenBy(row => row.Id).ToListAsync(ct);

    internal async Task<VolumeEntry> ReserveAsync(Guid id, Guid paymentId, CancellationToken ct)
    {
        var row = await db.VolumeEntries.FromSqlInterpolated($"SELECT * FROM \"VolumeEntries\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleAsync(ct);
        if (row.ReservedPaymentId is not null && row.ReservedPaymentId != paymentId)
            throw WorkflowException.Conflict("VOLUME_ALREADY_BILLED");
        row.ReservedPaymentId = paymentId; return row;
    }

    private async Task<VolumeItem> ChangeStatusAsync(Guid actor, Guid id, int version, string target, string action,
        string permission, CancellationToken ct)
    {
        await RequireAsync(actor, permission, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var row = await LockOwnedAsync(actor, id, ct);
        if (row.Version != version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
        if ((target == "Confirmed" && row.Status != "Draft") || (target == "Locked" && row.Status != "Confirmed") ||
            (target == "Draft" && row.Status != "Locked")) throw WorkflowException.Conflict("VOLUME_INVALID_TRANSITION");
        var before = Snapshot(row); var now = clock.GetUtcNow(); row.Status = target; row.Version++; row.UpdatedAtUtc = now;
        if (target == "Confirmed") { row.ConfirmedBy = actor; row.ConfirmedAtUtc = now; }
        if (target == "Locked") { row.LockedBy = actor; row.LockedAtUtc = now; }
        if (target == "Draft") { row.ConfirmedBy = null; row.ConfirmedAtUtc = null; row.LockedBy = null; row.LockedAtUtc = null; }
        await audit.WriteAsync(actor, action, "VolumeEntry", id, before, Snapshot(row), null, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return ToItem(row);
    }

    private async Task<VolumeEntry> VisibleAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(actor, ct);
        var row = await db.VolumeEntries.SingleOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new WorkflowException(404, "VOLUME_NOT_FOUND");
        if (!scope.ViewAll && row.OwnerAccountId != actor) throw new WorkflowException(404, "VOLUME_NOT_FOUND");
        return row;
    }

    private async Task<VolumeEntry> LockOwnedAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var row = await db.VolumeEntries.FromSqlInterpolated($"SELECT * FROM \"VolumeEntries\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(ct) ?? throw new WorkflowException(404, "VOLUME_NOT_FOUND");
        if (row.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN"); return row;
    }

    private async Task<(Guid ContractId, Guid CustomerId, Guid ServiceId, string ServiceCode, string ServiceName,
        string Unit, decimal Quantity, DateOnly PeriodStart, DateOnly PeriodEnd, string? SourceDocument)> NormalizeAsync(
        Guid actor, VolumeInput input, CancellationToken ct)
    {
        if (input.PeriodStart == default || input.PeriodEnd < input.PeriodStart)
            throw WorkflowException.Invalid("periodEnd", "INVALID_PERIOD");
        var contract = await db.Contracts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == input.ContractId, ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        if (contract.Status != "Active") throw WorkflowException.Conflict("CONTRACT_NOT_ACTIVE");
        var code = input.ServiceCode?.Trim().ToUpperInvariant() ?? ""; var name = input.ServiceName?.Trim() ?? "";
        var unit = input.Unit?.Trim() ?? "";
        if (code.Length is < 1 or > 80) throw WorkflowException.Invalid("serviceCode", "BETWEEN_1_AND_80");
        if (name.Length is < 1 or > 200) throw WorkflowException.Invalid("serviceName", "BETWEEN_1_AND_200");
        if (unit.Length is < 1 or > 40) throw WorkflowException.Invalid("unit", "BETWEEN_1_AND_40");
        if (!decimal.TryParse(input.Quantity, NumberStyles.Number, CultureInfo.InvariantCulture, out var quantity) || quantity < 0)
            throw WorkflowException.Invalid("quantity", "INVALID_DECIMAL");
        if (input.PeriodStart < contract.StartDate || input.PeriodEnd > contract.EndDate)
            throw WorkflowException.Conflict("VOLUME_OUTSIDE_CONTRACT");
        return (contract.Id, contract.CustomerId, input.ServiceId ?? PriceListService.ServiceId(code), code, name, unit,
            quantity, input.PeriodStart, input.PeriodEnd, string.IsNullOrWhiteSpace(input.SourceDocument) ? null : input.SourceDocument.Trim());
    }

    private async Task RequireAsync(Guid actor, string permission, CancellationToken ct)
    {
        if (!await permissions.HasPermissionAsync(actor, permission, ct)) throw new WorkflowException(403, "FORBIDDEN");
    }

    internal static object Snapshot(VolumeEntry row) => new
    {
        row.Code, row.ContractId, row.CustomerId, row.ServiceId, row.ServiceCode, row.ServiceName, row.Unit,
        quantity = PriceListService.Text(row.Quantity), row.PeriodStart, row.PeriodEnd, row.SourceDocument, row.Status, row.Version
    };

    internal static VolumeItem ToItem(VolumeEntry row) => new(row.Id, row.Code, row.ContractId, row.CustomerId, row.ServiceId,
        row.ServiceCode, row.ServiceName, row.Unit, PriceListService.Text(row.Quantity), row.PeriodStart, row.PeriodEnd,
        row.SourceDocument, row.Status, row.ConfirmedBy, row.ConfirmedAtUtc, row.LockedBy, row.LockedAtUtc,
        row.ReservedPaymentId, row.OwnerAccountId, row.CreatedAtUtc, row.UpdatedAtUtc, row.Version);
}
