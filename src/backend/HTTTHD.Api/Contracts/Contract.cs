namespace HTTTHD.Api.Contracts;

public static class ContractStatus
{
    public const string Draft = "Draft";
    public const string RevisionRequested = "RevisionRequested";
    public const string Submitted = "Submitted";
    public const string Rejected = "Rejected";
    public const string Approved = "Approved";
    public const string Active = "Active";
    public const string Cancelled = "Cancelled";
    public const string Expired = "Expired";

    public static readonly IReadOnlyList<string> All =
        [Draft, RevisionRequested, Submitted, Rejected, Approved, Active, Cancelled, Expired];

    /// <summary>CTR-01: only these statuses allow editing contract information and files.</summary>
    public static bool IsEditable(string status) => status is Draft or RevisionRequested;

    /// <summary>CTR-BR-01: these never come back to use after a customer is reactivated.</summary>
    public static bool IsTerminal(string status) => status is Cancelled or Expired;
}

/// <summary>US-03 contract. <see cref="Id"/> is the technical key; <see cref="Code"/> is the business code.</summary>
public sealed class Contract
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    /// <summary>Fixed when the draft is created; never changed afterwards (CTR-BR-08).</summary>
    public Guid CustomerId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    /// <summary>Whole units of <see cref="CurrencyCode"/>, no decimals (CTR-BR-05).</summary>
    public long Value { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string PaymentTerms { get; set; } = string.Empty;
    public string ServiceTerms { get; set; } = string.Empty;
    public int PaymentPeriods { get; set; }
    public string Status { get; set; } = ContractStatus.Draft;
    public Guid OwnerAccountId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public int Version { get; set; }
    public Guid? RevisedFromId { get; set; }
    public DateOnly? EffectiveStartDate { get; set; }
}

public sealed class Currency
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
