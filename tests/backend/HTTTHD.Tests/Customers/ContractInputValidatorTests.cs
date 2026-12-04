using System.Globalization;
using HTTTHD.Api.Contracts;

namespace HTTTHD.Tests.Customers;

public sealed class ContractInputValidatorTests
{
    private static ContractInput Valid(Guid? customer = null, DateOnly? start = null, DateOnly? end = null,
        decimal? value = 1000m, string? currency = "vnd", string? payment = "30 ngày", string? service = "Dịch vụ",
        decimal? periods = 3m) =>
        new(customer ?? Guid.NewGuid(), start ?? new DateOnly(2026, 1, 1), end ?? new DateOnly(2026, 12, 31),
            value, currency, payment, service, periods);

    [Fact]
    public void ValidInputIsNormalised()
    {
        Assert.True(ContractInputValidator.TryNormalize(Valid(currency: " usd ", payment: "  net 30 "), true,
            out var value, out var errors));
        Assert.Empty(errors);
        Assert.Equal("USD", value.CurrencyCode);
        Assert.Equal("net 30", value.PaymentTerms);
        Assert.Equal(1000, value.Value);
        Assert.Equal(3, value.PaymentPeriods);
    }

    [Fact]
    public void EverythingIsRequiredOnCreate()
    {
        Assert.False(ContractInputValidator.TryNormalize(new ContractInput(null, null, null, null, null, null, null, null),
            true, out _, out var errors));
        foreach (var field in new[] { "customerId", "startDate", "endDate", "value", "currencyCode", "paymentTerms",
                     "serviceTerms", "paymentPeriods" })
            Assert.Equal("REQUIRED", errors[field]);
    }

    [Fact]
    public void CustomerIsNotRequiredOnUpdate()
    {
        Assert.True(ContractInputValidator.TryNormalize(Valid() with { CustomerId = null }, false, out _, out _));
    }

    [Fact]
    public void StartAfterEndIsRejectedButSameDayIsAllowed() // CTR-BR-06
    {
        Assert.False(ContractInputValidator.TryNormalize(
            Valid(start: new DateOnly(2026, 5, 2), end: new DateOnly(2026, 5, 1)), true, out _, out var errors));
        Assert.Equal("BEFORE_START", errors["endDate"]);
        Assert.True(ContractInputValidator.TryNormalize(
            Valid(start: new DateOnly(2026, 5, 1), end: new DateOnly(2026, 5, 1)), true, out _, out _));
    }

    [Theory] // CTR-BR-05
    [InlineData("0", "MUST_BE_POSITIVE")]
    [InlineData("-5", "MUST_BE_POSITIVE")]
    [InlineData("10.5", "NOT_INTEGER")]
    [InlineData("9007199254740992", "TOO_LARGE")]
    [InlineData("99999999999999999999", "TOO_LARGE")]
    public void ValueMustBeAPositiveWholeNumber(string raw, string code)
    {
        Assert.False(ContractInputValidator.TryNormalize(
            Valid(value: decimal.Parse(raw, CultureInfo.InvariantCulture)), true, out _, out var errors));
        Assert.Equal(code, errors["value"]);
    }

    [Fact]
    public void LargestJavascriptSafeValueIsAccepted()
    {
        Assert.True(ContractInputValidator.TryNormalize(Valid(value: 9007199254740991m), true,
            out var value, out var errors));
        Assert.Empty(errors);
        Assert.Equal(9007199254740991L, value.Value);
    }

    [Theory]
    [InlineData("0", "MUST_BE_POSITIVE")]
    [InlineData("-1", "MUST_BE_POSITIVE")]
    [InlineData("2.5", "NOT_INTEGER")]
    public void PaymentPeriodsMustBeAPositiveWholeNumber(string raw, string code)
    {
        Assert.False(ContractInputValidator.TryNormalize(
            Valid(periods: decimal.Parse(raw, CultureInfo.InvariantCulture)), true, out _, out var errors));
        Assert.Equal(code, errors["paymentPeriods"]);
    }

    [Fact]
    public void TermsAndCurrencyLengthsAreChecked()
    {
        Assert.False(ContractInputValidator.TryNormalize(
            Valid(currency: "USDD", payment: new string('a', 4001), service: "   "), true, out _, out var errors));
        Assert.Equal("UNSUPPORTED", errors["currencyCode"]);
        Assert.Equal("TOO_LONG", errors["paymentTerms"]);
        Assert.Equal("REQUIRED", errors["serviceTerms"]);
    }

    [Theory]
    [InlineData("Draft", true)]
    [InlineData("RevisionRequested", true)]
    [InlineData("Submitted", false)]
    [InlineData("Rejected", false)]
    [InlineData("Approved", false)]
    [InlineData("Active", false)]
    [InlineData("Cancelled", false)]
    [InlineData("Expired", false)]
    public void OnlyDraftAndRevisionRequestedAreEditable(string status, bool editable) // CTR-01
    {
        Assert.Equal(editable, ContractStatus.IsEditable(status));
    }
}
