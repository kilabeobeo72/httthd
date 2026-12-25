namespace HTTTHD.Api.Contracts;

public sealed record ContractItem(
    Guid Id, string Code, Guid CustomerId, string CustomerCode, string CustomerName,
    DateOnly StartDate, DateOnly EndDate, long Value, string CurrencyCode, string PaymentTerms,
    string ServiceTerms, int PaymentPeriods, string Status, bool OnHold, Guid OwnerAccountId,
    string? OwnerUserName, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version)
{
    public string? OwnerFullName { get; init; }
    public ContractVersionLink? RevisedFrom { get; init; }
    public ContractVersionLink? RevisedBy { get; init; }
    public DateOnly? EffectiveFrom { get; init; }
    public DateOnly? EffectiveTo { get; init; }
    public string? EffectivePaymentTerms { get; init; }
}

public sealed record ContractVersionLink(Guid Id, string Code);

public sealed record ContractPage(IReadOnlyList<ContractItem> Items, int Page, int PageSize, int TotalCount);

public sealed record ContractListQuery(int Page, int PageSize, string? Search, Guid? CustomerId, string? Status);

public sealed record CurrencyItem(string Code, string Name);

/// <summary>Editable contract data. <c>CustomerId</c> is required on create and must be absent or unchanged on update.</summary>
public sealed record ContractInput(Guid? CustomerId, DateOnly? StartDate, DateOnly? EndDate, decimal? Value,
    string? CurrencyCode, string? PaymentTerms, string? ServiceTerms, decimal? PaymentPeriods);

public enum ContractOutcome
{
    Success, InvalidInput, NotFound, Forbidden, CustomerSuspended, NotEditable, ConcurrentUpdate
}

public sealed record ContractResult(ContractOutcome Outcome, ContractItem? Value = null,
    IReadOnlyDictionary<string, string>? Fields = null);

public sealed record ContractListResult(ContractPage? Page, IReadOnlyDictionary<string, string>? Errors);

/// <summary>Pure validation/normalisation of contract input (no database).</summary>
public static class ContractInputValidator
{
    public const int MaxTerms = 4000;
    public const long MaxSafeValue = 9_007_199_254_740_991L;

    public sealed record Normalized(DateOnly StartDate, DateOnly EndDate, long Value, string CurrencyCode,
        string PaymentTerms, string ServiceTerms, int PaymentPeriods);

    /// <summary>Checks everything that needs no database; the currency list is checked by the service.</summary>
    public static bool TryNormalize(ContractInput input, bool requireCustomer, out Normalized value,
        out Dictionary<string, string> errors)
    {
        errors = new Dictionary<string, string>();
        if (requireCustomer && input.CustomerId is null) errors["customerId"] = "REQUIRED";

        if (input.StartDate is null) errors["startDate"] = "REQUIRED";
        if (input.EndDate is null) errors["endDate"] = "REQUIRED";
        if (input.StartDate is { } start && input.EndDate is { } end && start > end) errors["endDate"] = "BEFORE_START";

        long amount = 0;
        if (input.Value is null) errors["value"] = "REQUIRED";
        else if (input.Value != decimal.Truncate(input.Value.Value)) errors["value"] = "NOT_INTEGER";
        else if (input.Value <= 0) errors["value"] = "MUST_BE_POSITIVE";
        else if (input.Value > MaxSafeValue) errors["value"] = "TOO_LARGE";
        else amount = (long)input.Value.Value;

        var currency = input.CurrencyCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (currency.Length == 0) errors["currencyCode"] = "REQUIRED";
        else if (currency.Length > 3) errors["currencyCode"] = "UNSUPPORTED";

        var payment = input.PaymentTerms?.Trim() ?? string.Empty;
        if (payment.Length == 0) errors["paymentTerms"] = "REQUIRED";
        else if (payment.Length > MaxTerms) errors["paymentTerms"] = "TOO_LONG";
        var service = input.ServiceTerms?.Trim() ?? string.Empty;
        if (service.Length == 0) errors["serviceTerms"] = "REQUIRED";
        else if (service.Length > MaxTerms) errors["serviceTerms"] = "TOO_LONG";

        var periods = 0;
        if (input.PaymentPeriods is null) errors["paymentPeriods"] = "REQUIRED";
        else if (input.PaymentPeriods != decimal.Truncate(input.PaymentPeriods.Value)) errors["paymentPeriods"] = "NOT_INTEGER";
        else if (input.PaymentPeriods <= 0) errors["paymentPeriods"] = "MUST_BE_POSITIVE";
        else if (input.PaymentPeriods > int.MaxValue) errors["paymentPeriods"] = "TOO_LARGE";
        else periods = (int)input.PaymentPeriods.Value;

        value = new Normalized(input.StartDate ?? default, input.EndDate ?? default, amount, currency, payment,
            service, periods);
        return errors.Count == 0;
    }
}
