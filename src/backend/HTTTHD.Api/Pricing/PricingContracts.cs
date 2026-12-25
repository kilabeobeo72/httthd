namespace HTTTHD.Api.Pricing;

public sealed record PriceListInput(Guid? CustomerId, Guid? ContractId, Guid? ServiceId, string? ServiceCode,
    string? ServiceName, string? Unit, string? UnitPrice, string? TaxRate, DateOnly EffectiveFrom,
    DateOnly EffectiveTo, Guid? SupersedesId = null, int Version = 0);

public sealed record PriceListItem(Guid Id, string Code, Guid? CustomerId, Guid? ContractId, Guid ServiceId,
    string ServiceCode, string ServiceName, string Unit, string UnitPrice, string TaxRate, DateOnly EffectiveFrom,
    DateOnly EffectiveTo, int Revision, Guid? SupersedesId, bool UsedInPayment, string Status, Guid OwnerAccountId,
    DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version, string? ScopeCode = null);

public sealed record PriceListPage(IReadOnlyList<PriceListItem> Items, int Page, int PageSize, int TotalCount);

public sealed record VolumeInput(Guid ContractId, Guid? ServiceId, string? ServiceCode, string? ServiceName,
    string? Unit, string? Quantity, DateOnly PeriodStart, DateOnly PeriodEnd, string? SourceDocument, int Version = 0);

public sealed record VolumeItem(Guid Id, string Code, Guid ContractId, Guid CustomerId, Guid ServiceId,
    string ServiceCode, string ServiceName, string Unit, string Quantity, DateOnly PeriodStart, DateOnly PeriodEnd,
    string? SourceDocument, string Status, Guid? ConfirmedBy, DateTimeOffset? ConfirmedAtUtc, Guid? LockedBy,
    DateTimeOffset? LockedAtUtc, Guid? ReservedPaymentId, Guid OwnerAccountId, DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc, int Version, string? ScopeCode = null);

public sealed record VolumePage(IReadOnlyList<VolumeItem> Items, int Page, int PageSize, int TotalCount);

