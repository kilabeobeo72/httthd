using System.Security.Cryptography;
using System.Text;
using HTTTHD.Api.Data;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Pricing;

/// <summary>Production billing adapter supplied by package B to F6.</summary>
public sealed class PricingBillingSource(AppDbContext db, VolumeService volumes) : IBillingSource
{
    public async Task<BillingSourceSnapshot> ReadAsync(Guid contractId, DateOnly periodStart, DateOnly periodEnd,
        CancellationToken ct)
    {
        if (periodStart > periodEnd) throw WorkflowException.Conflict("BILLING_SOURCE_INVALID");
        var contract = await db.Contracts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == contractId, ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        if (contract.Status != "Active" || contract.StartDate > periodStart || contract.EndDate < periodEnd)
            throw WorkflowException.Conflict("CONTRACT_NOT_ACTIVE");
        var rows = await volumes.BillingRowsAsync(contractId, periodStart, periodEnd, ct);
        if (rows.Count == 0) throw WorkflowException.Conflict("VOLUME_NOT_CONFIRMED");

        var lines = new List<BillingSourceLine>(rows.Count);
        foreach (var volume in rows)
        {
            var price = await db.PriceLists.AsNoTracking()
                .Where(item => item.ServiceCode == volume.ServiceCode &&
                    item.Status == PriceListStatus.Approved && item.EffectiveFrom <= periodStart && item.EffectiveTo >= periodEnd &&
                    (item.ContractId == contractId || (item.ContractId == null && item.CustomerId == contract.CustomerId)))
                .OrderByDescending(item => item.ContractId == contractId).ThenByDescending(item => item.EffectiveFrom)
                .ThenByDescending(item => item.Revision).FirstOrDefaultAsync(ct);
            if (price is null) throw WorkflowException.Conflict("PRICELIST_NOT_FOUND");
            if (!string.Equals(price.Unit, volume.Unit, StringComparison.OrdinalIgnoreCase))
                throw WorkflowException.Conflict("PRICELIST_UNIT_MISMATCH");
            lines.Add(new BillingSourceLine
            {
                Id = volume.Id, ServiceId = volume.ServiceId, ServiceCode = volume.ServiceCode,
                ServiceName = volume.ServiceName, Unit = volume.Unit, IsRequired = false,
                PriceVersionId = price.Id, PriceVersion = price.Code, ChargeFrom = periodStart, ChargeTo = periodEnd,
                PriceFrom = price.EffectiveFrom, PriceTo = price.EffectiveTo,
                VolumeConfirmationId = volume.Id, VolumeRevision = $"v{volume.Version}", VolumeConfirmed = true,
                VolumeFrom = volume.PeriodStart, VolumeTo = volume.PeriodEnd, Quantity = volume.Quantity,
                UnitPrice = price.UnitPrice, TaxRate = price.TaxRate
            });
        }
        var key = string.Join('|', lines.OrderBy(row => row.Id).Select(row => $"{row.Id:N}:{row.PriceVersionId:N}:{row.VolumeRevision}"));
        return new BillingSourceSnapshot
        {
            Id = DeterministicId($"billing:{contractId:N}:{contract.Version}:{periodStart:yyyyMMdd}:{periodEnd:yyyyMMdd}:{key}"),
            ContractId = contractId, ContractVersion = contract.Version, ContractEffectiveFrom = contract.StartDate,
            ContractEffectiveTo = contract.EndDate, PeriodStart = periodStart, PeriodEnd = periodEnd,
            CurrencyCode = contract.CurrencyCode, Lines = lines
        };
    }

    public async Task ReserveAsync(BillingSourceSnapshot snapshot, Guid paymentId, CancellationToken ct)
    {
        foreach (var line in snapshot.Lines)
        {
            await volumes.ReserveAsync(line.VolumeConfirmationId, paymentId, ct);
            var price = await db.PriceLists.SingleAsync(row => row.Id == line.PriceVersionId, ct);
            price.UsedInPayment = true;
        }
    }

    private static Guid DeterministicId(string key) => new(SHA256.HashData(Encoding.UTF8.GetBytes(key))[..16]);
}
