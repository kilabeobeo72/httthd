using HTTTHD.Api.Workflow;

namespace HTTTHD.Api.Payments;

public sealed record BillingSourceSnapshot
{
    public required Guid Id { get; init; }
    public required Guid ContractId { get; init; }
    public required int ContractVersion { get; init; }
    public required DateOnly ContractEffectiveFrom { get; init; }
    public required DateOnly ContractEffectiveTo { get; init; }
    public required DateOnly PeriodStart { get; init; }
    public required DateOnly PeriodEnd { get; init; }
    public required string CurrencyCode { get; init; }
    public required IReadOnlyList<BillingSourceLine> Lines { get; init; }
}

public sealed record BillingSourceLine
{
    public required Guid Id { get; init; }
    public required Guid ServiceId { get; init; }
    public required string ServiceCode { get; init; }
    public required string ServiceName { get; init; }
    public required string Unit { get; init; }
    public required bool IsRequired { get; init; }
    public required Guid PriceVersionId { get; init; }
    public required string PriceVersion { get; init; }
    public required DateOnly ChargeFrom { get; init; }
    public required DateOnly ChargeTo { get; init; }
    public required DateOnly PriceFrom { get; init; }
    public required DateOnly PriceTo { get; init; }
    public required Guid VolumeConfirmationId { get; init; }
    public required string VolumeRevision { get; init; }
    public required bool VolumeConfirmed { get; init; }
    public required DateOnly VolumeFrom { get; init; }
    public required DateOnly VolumeTo { get; init; }
    public required decimal Quantity { get; init; }
    public required decimal UnitPrice { get; init; }
    public required decimal TaxRate { get; init; }
}

/// <summary>
/// A/B supply confirmed, immutable price and volume revisions. ReserveAsync joins the caller's database
/// transaction, reserves the confirmed volume allocation against duplicate billing and marks price
/// revisions used (or uses revisions already immutable by design).
/// </summary>
public interface IBillingSource
{
    Task<BillingSourceSnapshot> ReadAsync(Guid contractId, DateOnly periodStart, DateOnly periodEnd, CancellationToken ct);
    Task ReserveAsync(BillingSourceSnapshot snapshot, Guid paymentId, CancellationToken ct);
}

public sealed class UnavailableBillingSource : IBillingSource
{
    public Task<BillingSourceSnapshot> ReadAsync(Guid contractId, DateOnly periodStart, DateOnly periodEnd, CancellationToken ct) =>
        throw WorkflowException.Conflict("BILLING_SOURCE_UNAVAILABLE");
    public Task ReserveAsync(BillingSourceSnapshot snapshot, Guid paymentId, CancellationToken ct) =>
        throw WorkflowException.Conflict("BILLING_SOURCE_UNAVAILABLE");
}

public static class BillingSourceValidator
{
    public static void Validate(BillingSourceSnapshot snapshot, Guid contractId, DateOnly start, DateOnly end)
    {
        if (snapshot.Id == Guid.Empty || snapshot.ContractId != contractId || snapshot.ContractVersion < 1 ||
            snapshot.PeriodStart != start || snapshot.PeriodEnd != end || start > end ||
            snapshot.ContractEffectiveFrom > start || snapshot.ContractEffectiveTo < end)
            throw WorkflowException.Conflict("BILLING_SOURCE_INVALID");
        if (snapshot.Lines.Count is < 1 or > 200 || snapshot.Lines.Select(line => line.Id).Distinct().Count() != snapshot.Lines.Count)
            throw WorkflowException.Conflict("BILLING_SOURCE_INVALID");
        foreach (var line in snapshot.Lines)
        {
            if (line.Id == Guid.Empty || line.ServiceId == Guid.Empty || line.PriceVersionId == Guid.Empty ||
                line.VolumeConfirmationId == Guid.Empty || !line.VolumeConfirmed || line.ChargeFrom > line.ChargeTo ||
                line.ChargeFrom < start || line.ChargeTo > end || line.PriceFrom > line.ChargeFrom ||
                line.PriceTo < line.ChargeTo || line.VolumeFrom != line.ChargeFrom || line.VolumeTo != line.ChargeTo ||
                string.IsNullOrWhiteSpace(line.ServiceCode) || line.ServiceCode.Length > 80 ||
                string.IsNullOrWhiteSpace(line.ServiceName) || line.ServiceName.Length > 200 ||
                string.IsNullOrWhiteSpace(line.Unit) || line.Unit.Length > 40 ||
                string.IsNullOrWhiteSpace(line.PriceVersion) || line.PriceVersion.Length > 100 ||
                string.IsNullOrWhiteSpace(line.VolumeRevision) || line.VolumeRevision.Length > 100)
                throw WorkflowException.Conflict("BILLING_SOURCE_INVALID");
            PaymentCalculator.Calculate(line.Quantity, line.UnitPrice, line.TaxRate);
        }
    }
}
