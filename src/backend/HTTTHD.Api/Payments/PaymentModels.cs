namespace HTTTHD.Api.Payments;

public sealed class PaymentStatement
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid ContractId { get; set; }
    public Guid OwnerAccountId { get; set; }
    public string Kind { get; set; } = "Original";
    public Guid? OriginalId { get; set; }
    public Guid? ReplacedById { get; set; }
    public Guid? OpenChangeId { get; set; }
    public Guid SourceSnapshotId { get; set; }
    public string SourceSnapshotJson { get; set; } = "{}";
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public int MoneyScale { get; set; } = PaymentCalculator.Scale;
    public string RoundingMode { get; set; } = "AwayFromZero";
    public decimal Net { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = "Draft";
    public string SigningStatus { get; set; } = "NotRequested";
    public int Version { get; set; } = 1;
    public int? ReconciledVersion { get; set; }
    public Guid? ReconciledBy { get; set; }
    public DateTimeOffset? ReconciledAtUtc { get; set; }
    public string? Reason { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public List<PaymentStatementLine> Lines { get; set; } = [];
}

public sealed class PaymentStatementLine
{
    public Guid Id { get; set; }
    public Guid PaymentId { get; set; }
    public int Order { get; set; }
    public Guid SourceLineId { get; set; }
    public Guid ServiceId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public bool IsIncluded { get; set; } = true;
    public Guid PriceVersionId { get; set; }
    public string PriceVersion { get; set; } = string.Empty;
    public Guid VolumeConfirmationId { get; set; }
    public string VolumeRevision { get; set; } = string.Empty;
    public decimal OriginalQuantity { get; set; }
    public decimal OriginalUnitPrice { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public decimal Net { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
}

public sealed class PaymentCancellationRequest
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid OriginalPaymentId { get; set; }
    public Guid OwnerAccountId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}
