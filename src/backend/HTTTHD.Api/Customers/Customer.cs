namespace HTTTHD.Api.Customers;

public static class CustomerStatus
{
    public const string Active = "Active";
    public const string Suspended = "Suspended";
}

/// <summary>US-01 customer record. <see cref="Id"/> is the technical key; <see cref="Code"/> is the business code.</summary>
public sealed class Customer
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    /// <summary>Tax code with every whitespace character removed; kept as text to preserve leading zeros.</summary>
    public string TaxCode { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Representative { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string Status { get; set; } = CustomerStatus.Active;
    public Guid OwnerAccountId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    /// <summary>Incremented on every change; clients send it back so a stale edit is detected (409).</summary>
    public int Version { get; set; }
}

/// <summary>Per-prefix, per-year counter behind business codes such as KH-2026-000001.</summary>
public sealed class CodeSequence
{
    public string Prefix { get; set; } = string.Empty;
    public int Year { get; set; }
    public int LastNumber { get; set; }
}
