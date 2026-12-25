namespace HTTTHD.Api.Customers;

public sealed record CustomerItem(
    Guid Id, string Code, string Name, string TaxCode, string? Address, string? Representative,
    string? ContactEmail, string? ContactPhone, string Status, Guid OwnerAccountId, string? OwnerUserName,
    DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version, string? OwnerFullName = null);

public sealed record CustomerPage(IReadOnlyList<CustomerItem> Items, int Page, int PageSize, int TotalCount);

public sealed record CustomerListQuery(int Page, int PageSize, string? Search, string? Status);

/// <summary>Editable customer information. Used for both create and update.</summary>
public sealed record CustomerInput(string? Name, string? TaxCode, string? Address, string? Representative,
    string? ContactEmail, string? ContactPhone);

public enum CustomerOutcome
{
    Success, InvalidInput, Duplicate, NotFound, Forbidden, StateConflict, ConcurrentUpdate
}

public sealed record CustomerListResult(CustomerPage? Page, IReadOnlyDictionary<string, string>? Errors);

public sealed record CustomerResult(CustomerOutcome Outcome, CustomerItem? Value = null,
    IReadOnlyDictionary<string, string>? Fields = null);

/// <summary>Pure validation/normalisation of customer input (no database).</summary>
public static class CustomerInputValidator
{
    public const int MaxName = 200, MaxTaxCode = 50, MaxAddress = 500, MaxRepresentative = 200,
        MaxEmail = 254, MaxPhone = 30, MaxReason = 500;

    public sealed record Normalized(string Name, string TaxCode, string? Address, string? Representative,
        string? ContactEmail, string? ContactPhone);

    public static bool TryNormalize(CustomerInput input, out Normalized value,
        out IReadOnlyDictionary<string, string> errors)
    {
        var problems = new Dictionary<string, string>();
        var name = input.Name?.Trim() ?? string.Empty;
        var taxCode = NormalizeTaxCode(input.TaxCode);
        var address = Optional(input.Address);
        var representative = Optional(input.Representative);
        var email = Optional(input.ContactEmail);
        var phone = Optional(input.ContactPhone);

        if (name.Length == 0) problems["name"] = "REQUIRED";
        else if (name.Length > MaxName) problems["name"] = "TOO_LONG";
        if (taxCode.Length == 0) problems["taxCode"] = "REQUIRED";
        else if (taxCode.Length > MaxTaxCode) problems["taxCode"] = "TOO_LONG";
        if (address?.Length > MaxAddress) problems["address"] = "TOO_LONG";
        if (representative?.Length > MaxRepresentative) problems["representative"] = "TOO_LONG";
        if (email is not null)
        {
            if (email.Length > MaxEmail) problems["contactEmail"] = "TOO_LONG";
            else if (!LooksLikeEmail(email)) problems["contactEmail"] = "INVALID_FORMAT";
        }
        if (phone?.Length > MaxPhone) problems["contactPhone"] = "TOO_LONG";

        value = new Normalized(name, taxCode, address, representative, email, phone);
        errors = problems;
        return problems.Count == 0;
    }

    /// <summary>Removes every whitespace character (CUS-BR-01). Text only, so leading zeros survive.</summary>
    public static string NormalizeTaxCode(string? raw) =>
        raw is null ? string.Empty : string.Concat(raw.Where(character => !char.IsWhiteSpace(character)));

    private static string? Optional(string? raw)
    {
        var trimmed = raw?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static bool LooksLikeEmail(string value) =>
        value.Count(character => character == '@') == 1 && value.IndexOf('@') > 0 &&
        value.IndexOf('@') < value.Length - 1 && !value.Any(char.IsWhiteSpace);
}
