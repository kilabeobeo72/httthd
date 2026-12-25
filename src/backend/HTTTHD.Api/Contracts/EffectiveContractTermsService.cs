// Gói A, mục 5–12: tra điều khoản theo ngày nghiệp vụ Việt Nam, giữ nguồn của từng thay đổi.
using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Contracts;

public sealed record EffectiveContractService(string ServiceCode, string? ServiceName, string Unit, decimal? UnitPrice,
    Guid? ServiceSourceId, Guid? PriceSourceId);

public sealed record EffectiveContractTerms(Guid ContractId, int ContractVersion, string CurrencyCode,
    DateOnly EffectiveFrom, DateOnly EffectiveTo, bool IsEffective, string ServiceTerms, string PaymentTerms,
    Guid? EndDateSourceId, Guid? PaymentTermsSourceId, IReadOnlyList<EffectiveContractService> Services,
    IReadOnlyList<Guid> AppliedAddenda);

public sealed class EffectiveContractTermsService(AppDbContext db)
{
    public static DateOnly BusinessDate(DateTimeOffset utc) => DateOnly.FromDateTime(utc.ToOffset(TimeSpan.FromHours(7)).DateTime);
    public static DateOnly Start(Contract row) => row.EffectiveStartDate ?? row.StartDate;

    public async Task<EffectiveContractTerms> ReadAsync(Guid contractId, DateOnly day, CancellationToken ct)
    {
        var contract = await db.Contracts.AsNoTracking().SingleAsync(row => row.Id == contractId, ct);
        return Resolve(contract, await ApprovedAsync(contractId, ct), day);
    }

    public async Task<IReadOnlyList<DateOnly>> ChangeDatesAsync(Guid contractId, DateOnly start, DateOnly end,
        CancellationToken ct)
    {
        var contract = await db.Contracts.AsNoTracking().SingleAsync(row => row.Id == contractId, ct);
        var changes = await ApprovedAsync(contractId, ct);
        return changes.Select(row => row.EffectiveDate!.Value).Distinct().Order()
            .Where(day => day >= start && day <= end &&
                (changes.Any(row => row.DocumentType == ContractChange.Cancellation && row.EffectiveDate == day) ||
                 Resolve(contract, changes, day).AppliedAddenda.Any(id => changes.Any(row => row.Id == id && row.EffectiveDate == day))))
            .ToList();
    }

    internal Task<List<ContractChange>> ApprovedAsync(Guid contractId, CancellationToken ct) =>
        db.ContractChanges.AsNoTracking().Where(row => row.ContractId == contractId &&
            row.Status == ContractStatus.Approved && row.EffectiveDate != null).ToListAsync(ct);

    internal static DateOnly? CancellationDate(IEnumerable<ContractChange> changes) =>
        changes.FirstOrDefault(row => row.DocumentType == ContractChange.Cancellation)?.EffectiveDate;

    public static EffectiveContractTerms Resolve(Contract contract, IReadOnlyList<ContractChange> approved, DateOnly day)
    {
        var startDate = Start(contract);
        var endDate = contract.EndDate;
        var cancellation = CancellationDate(approved);
        var paymentTerms = contract.PaymentTerms;
        Guid? endSource = null;
        Guid? paymentSource = null;
        var services = new Dictionary<string, EffectiveContractService>(StringComparer.OrdinalIgnoreCase);
        var applied = new List<Guid>();
        foreach (var group in approved.Where(row => row.DocumentType == ContractChange.Addendum &&
                     day >= startDate && row.EffectiveDate is { } date && date <= day && date >= contract.StartDate &&
                     (cancellation is null || date < cancellation)).GroupBy(row => row.EffectiveDate!.Value).OrderBy(group => group.Key))
        {
            var date = group.Key;
            var term = group.SingleOrDefault(row => row.EndDate is not null);
            // A previously approved renewal may start on the first day after the old term.
            var contiguousRenewal = term?.EndDate >= date && date.DayNumber == endDate.DayNumber + 1;
            if (date > endDate && !contiguousRenewal) break;
            if (term?.EndDate is { } newEnd)
            {
                endDate = newEnd;
                endSource = term.Id;
            }
            foreach (var addendum in group.OrderBy(row => row.Id))
            {
                applied.Add(addendum.Id);
                if (addendum.PaymentTerms is { } payment)
                {
                    paymentTerms = payment;
                    paymentSource = addendum.Id;
                }
                foreach (var change in addendum.ServiceChanges())
                {
                    var key = ServiceKey(change);
                    services.TryGetValue(key, out var prior);
                    services[key] = new(change.ServiceCode, change.ServiceName ?? prior?.ServiceName, change.Unit,
                        change.UnitPrice ?? prior?.UnitPrice, change.AddsService ? addendum.Id : prior?.ServiceSourceId,
                        change.UnitPrice is null ? prior?.PriceSourceId : addendum.Id);
                }
            }
        }
        if (cancellation is { } cancelledOn && cancelledOn <= endDate)
            endDate = cancelledOn.AddDays(-1);
        var approvedPreviously = contract.Status is ContractStatus.Approved or ContractStatus.Active
            or ContractStatus.Expired or ContractStatus.Cancelled;
        return new(contract.Id, contract.Version, contract.CurrencyCode, startDate, endDate,
            approvedPreviously && day >= startDate && day <= endDate, contract.ServiceTerms, paymentTerms,
            endSource, paymentSource, services.Values.OrderBy(row => row.ServiceCode).ThenBy(row => row.Unit).ToList(), applied);
    }

    internal static string ServiceKey(ContractServiceChange change) => $"{change.ServiceCode}:{change.Unit}";
}
