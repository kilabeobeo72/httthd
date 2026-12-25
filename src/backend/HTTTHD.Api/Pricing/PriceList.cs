namespace HTTTHD.Api.Pricing;

public static class PriceListStatus
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string RevisionRequested = "RevisionRequested";
    public const string Superseded = "Superseded";

    public static bool IsEditable(string status) => status is Draft or RevisionRequested;
}

public sealed class PriceList
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public Guid? ContractId { get; set; }
    public Guid ServiceId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly EffectiveTo { get; set; }
    public int Revision { get; set; }
    public Guid? SupersedesId { get; set; }
    public bool UsedInPayment { get; set; }
    public string Status { get; set; } = PriceListStatus.Draft;
    public Guid OwnerAccountId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public int Version { get; set; } = 1;
}

public sealed class VolumeAssignment
{
    public Guid ContractId { get; set; }
    public Guid AccountId { get; set; }
}

public sealed class VolumeEntry
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid ContractId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ServiceId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public string? SourceDocument { get; set; }
    public string Status { get; set; } = "Draft";
    public Guid? ConfirmedBy { get; set; }
    public DateTimeOffset? ConfirmedAtUtc { get; set; }
    public Guid? LockedBy { get; set; }
    public DateTimeOffset? LockedAtUtc { get; set; }
    public Guid? ReservedPaymentId { get; set; }
    public Guid OwnerAccountId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public int Version { get; set; } = 1;
}
