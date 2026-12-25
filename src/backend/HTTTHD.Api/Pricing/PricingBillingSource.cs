using System.Security.Cryptography;
using System.Text;
using HTTTHD.Api.Data;
using HTTTHD.Api.Contracts;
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
        var changes = await new EffectiveContractTermsService(db).ApprovedAsync(contractId, ct);
        var terms = EffectiveContractTermsService.Resolve(contract, changes, periodEnd);
        if (contract.Status != ContractStatus.Active || terms.EffectiveFrom > periodStart || !terms.IsEffective)
            throw WorkflowException.Conflict("CONTRACT_NOT_ACTIVE");
        var rows = await volumes.BillingRowsAsync(contractId, periodStart, periodEnd, ct);
        if (rows.Count == 0) throw WorkflowException.Conflict("VOLUME_NOT_CONFIRMED");

        if (rows.Any(v => v.PeriodStart < periodStart || v.PeriodEnd > periodEnd))
            throw WorkflowException.Conflict("VOLUME_SPLIT_REQUIRED");
        // Require a separate confirmation (including explicit zero) for each price interval.
        foreach (var group in rows.GroupBy(x => (x.ServiceCode, Unit: x.Unit.ToUpperInvariant())))
        {
            var boundaries = changes.Where(x => x.EffectiveDate > periodStart && x.EffectiveDate <= periodEnd &&
                terms.AppliedAddenda.Contains(x.Id) && x.ServiceChanges().Any(change =>
                    !change.AddsService && change.UnitPrice != null && change.ServiceCode == group.Key.ServiceCode &&
                    change.Unit.ToUpperInvariant() == group.Key.Unit))
                .Select(x => x.EffectiveDate!.Value).Distinct().Order().ToList();
            if (boundaries.Count == 0) continue;
            var from = periodStart;
            foreach (var boundary in boundaries)
            {
                if (!group.Any(v => v.PeriodStart >= from && v.PeriodEnd < boundary))
                    throw WorkflowException.Conflict("VOLUME_SPLIT_REQUIRED");
                from = boundary;
            }
            if (!group.Any(v => v.PeriodStart >= from))
                throw WorkflowException.Conflict("VOLUME_SPLIT_REQUIRED");
        }
        var codes = rows.Select(v => v.ServiceCode).Distinct().ToArray();
        var prices = await db.PriceLists.AsNoTracking().Where(x => codes.Contains(x.ServiceCode) &&
            x.Status == PriceListStatus.Approved && x.EffectiveFrom <= periodEnd && x.EffectiveTo >= periodStart &&
            (x.ContractId == contractId || (x.ContractId == null && x.CustomerId == contract.CustomerId)))
            .OrderByDescending(x => x.ContractId == contractId).ToListAsync(ct);
        var lines = new List<BillingSourceLine>(rows.Count);
        foreach (var volume in rows)
        {
            var candidates = prices.Where(x => x.ServiceCode == volume.ServiceCode &&
                x.EffectiveFrom <= volume.PeriodEnd && x.EffectiveTo >= volume.PeriodStart).ToList();
            if (candidates.Count == 0) throw WorkflowException.Conflict("PRICELIST_NOT_FOUND");
            var matching = candidates.Where(x => string.Equals(x.Unit, volume.Unit, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matching.Count == 0) throw WorkflowException.Conflict("PRICELIST_UNIT_MISMATCH");
            var price = matching[0];
            if (price.EffectiveFrom > volume.PeriodStart || price.EffectiveTo < volume.PeriodEnd)
                throw WorkflowException.Conflict("VOLUME_SPLIT_REQUIRED");

            // A supplies the override. B still supplies the applicable tax rate and base tariff.
            var applicable = EffectiveContractTermsService.Resolve(contract, changes, volume.PeriodStart);
            var services = applicable.Services.Where(x => x.ServiceCode == volume.ServiceCode &&
                string.Equals(x.Unit, volume.Unit, StringComparison.OrdinalIgnoreCase)).ToList();
            if (services.Count > 1) throw WorkflowException.Conflict("PRICELIST_UNIT_MISMATCH");
            var service = services.SingleOrDefault();
            if (changes.Any(x => x.EffectiveDate > volume.PeriodStart && x.EffectiveDate <= volume.PeriodEnd &&
                terms.AppliedAddenda.Contains(x.Id) && x.ServiceChanges().Any(change =>
                    change.ServiceCode == volume.ServiceCode && change.UnitPrice != null &&
                    string.Equals(change.Unit, volume.Unit, StringComparison.OrdinalIgnoreCase))))
                throw WorkflowException.Conflict("VOLUME_SPLIT_REQUIRED");
            var version = service?.PriceSourceId is { } sourceId
                ? $"{price.Code}/{changes.Single(x => x.Id == sourceId).Code}" : price.Code;
            lines.Add(new BillingSourceLine
            {
                Id = volume.Id, ServiceId = volume.ServiceId, ServiceCode = volume.ServiceCode,
                ServiceName = volume.ServiceName, Unit = volume.Unit, IsRequired = false,
                PriceVersionId = price.Id, PriceVersion = version, ChargeFrom = volume.PeriodStart, ChargeTo = volume.PeriodEnd,
                PriceFrom = price.EffectiveFrom, PriceTo = price.EffectiveTo,
                VolumeConfirmationId = volume.Id, VolumeRevision = $"v{volume.Version}", VolumeConfirmed = true,
                VolumeFrom = volume.PeriodStart, VolumeTo = volume.PeriodEnd, Quantity = volume.Quantity,
                UnitPrice = service?.UnitPrice ?? price.UnitPrice, TaxRate = price.TaxRate
            });
        }
        var key = string.Join('|', lines.OrderBy(row => row.Id).Select(row => $"{row.Id:N}:{row.PriceVersionId:N}:{row.PriceVersion}:{row.VolumeRevision}"));
        return new BillingSourceSnapshot
        {
            Id = DeterministicId($"billing:{contractId:N}:{contract.Version}:{periodStart:yyyyMMdd}:{periodEnd:yyyyMMdd}:{key}"),
            ContractId = contractId, ContractVersion = contract.Version, ContractEffectiveFrom = terms.EffectiveFrom,
            ContractEffectiveTo = terms.EffectiveTo, PeriodStart = periodStart, PeriodEnd = periodEnd,
            CurrencyCode = contract.CurrencyCode, Lines = lines
        };
    }

    public async Task ReserveAsync(BillingSourceSnapshot snapshot, Guid paymentId, CancellationToken ct)
    {
        foreach (var line in snapshot.Lines)
        {
            await volumes.ReserveAsync(line.VolumeConfirmationId, line.VolumeRevision, paymentId, ct);
            var price = await db.PriceLists.SingleAsync(row => row.Id == line.PriceVersionId, ct);
            price.UsedInPayment = true;
        }
    }

    private static Guid DeterministicId(string key) => new(SHA256.HashData(Encoding.UTF8.GetBytes(key))[..16]);
}
