namespace HTTTHD.Api.Payments;

public sealed record CreatePaymentInput(Guid ContractId, DateOnly PeriodStart, DateOnly PeriodEnd);
public sealed record PaymentLineEdit(Guid Id, string? Quantity, string? UnitPrice, bool IsIncluded);
public sealed record UpdatePaymentInput(int Version, string? Reason, List<PaymentLineEdit>? Lines);
public sealed record PaymentChangeInput(int Version, string? Reason);
public sealed record PaymentLineItem(Guid Id, int Order, Guid ServiceId, string ServiceCode, string ServiceName,
    string Unit, bool IsRequired, bool IsIncluded, Guid PriceVersionId, string PriceVersion,
    Guid VolumeConfirmationId, string VolumeRevision, string OriginalQuantity, string OriginalUnitPrice,
    string Quantity, string UnitPrice, string TaxRate, string Net, string Tax, string Total);
public sealed record PaymentItem(Guid Id, string Code, Guid ContractId, string ContractCode, string CustomerName,
    Guid OwnerAccountId, string Kind, Guid? OriginalId, Guid? ReplacedById, Guid? OpenChangeId,
    Guid SourceSnapshotId, DateOnly PeriodStart, DateOnly PeriodEnd, string CurrencyCode, int MoneyScale,
    string RoundingMode, string Net, string Tax, string Total, string Status, string SigningStatus,
    int Version, int? ReconciledVersion, Guid? ReconciledBy, DateTimeOffset? ReconciledAtUtc,
    string? Reason, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, IReadOnlyList<PaymentLineItem> Lines,
    IReadOnlyList<PaymentCancellationItem> Cancellations);
public sealed record PaymentCancellationItem(Guid Id, string Code, Guid OriginalPaymentId, Guid OwnerAccountId,
    string Reason, string Status, int Version, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
public sealed record PaymentPage(IReadOnlyList<PaymentItem> Items, int Page, int PageSize, int TotalCount);
public sealed record BillingPreview(Guid SourceSnapshotId, Guid ContractId, int ContractVersion,
    DateOnly PeriodStart, DateOnly PeriodEnd, string CurrencyCode, IReadOnlyList<PaymentLineItem> Lines,
    string Net, string Tax, string Total);
