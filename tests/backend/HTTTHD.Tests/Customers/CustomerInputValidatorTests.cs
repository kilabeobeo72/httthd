using HTTTHD.Api.Common;
using HTTTHD.Api.Customers;

namespace HTTTHD.Tests.Customers;

public sealed class CustomerInputValidatorTests
{
    private static CustomerInput Input(string? name = "Công ty A", string? tax = "0123456789", string? address = null,
        string? rep = null, string? email = null, string? phone = null) => new(name, tax, address, rep, email, phone);

    [Fact]
    public void TaxCodeKeepsLeadingZerosAndLosesEveryWhitespace()
    {
        Assert.True(CustomerInputValidator.TryNormalize(Input(tax: " 0123 456\t789 \n"), out var value, out _));
        Assert.Equal("0123456789", value.TaxCode);
    }

    [Fact]
    public void NameAndTaxCodeAreRequired()
    {
        Assert.False(CustomerInputValidator.TryNormalize(Input(name: "  ", tax: " \t "), out _, out var errors));
        Assert.Equal("REQUIRED", errors["name"]);
        Assert.Equal("REQUIRED", errors["taxCode"]);
        Assert.False(CustomerInputValidator.TryNormalize(Input(name: null, tax: null), out _, out var nulls));
        Assert.Equal(2, nulls.Count);
    }

    [Fact]
    public void OptionalFieldsAreTrimmedAndBlankBecomesNull()
    {
        Assert.True(CustomerInputValidator.TryNormalize(
            Input(address: "  ", rep: " Nguyễn A ", email: "", phone: " 0901 "), out var value, out _));
        Assert.Null(value.Address);
        Assert.Equal("Nguyễn A", value.Representative);
        Assert.Null(value.ContactEmail);
        Assert.Equal("0901", value.ContactPhone);
    }

    [Theory]
    [InlineData("no-at-sign")]
    [InlineData("a@@b.com")]
    [InlineData("@b.com")]
    [InlineData("a@")]
    [InlineData("a b@c.com")]
    public void BadEmailIsRejectedByField(string email)
    {
        Assert.False(CustomerInputValidator.TryNormalize(Input(email: email), out _, out var errors));
        Assert.Equal("INVALID_FORMAT", errors["contactEmail"]);
    }

    [Fact]
    public void TooLongValuesAreRejectedByField()
    {
        Assert.False(CustomerInputValidator.TryNormalize(
            Input(name: new string('a', 201), tax: new string('1', 51), address: new string('a', 501),
                rep: new string('a', 201), phone: new string('1', 31)), out _, out var errors));
        Assert.Equal("TOO_LONG", errors["name"]);
        Assert.Equal("TOO_LONG", errors["taxCode"]);
        Assert.Equal("TOO_LONG", errors["address"]);
        Assert.Equal("TOO_LONG", errors["representative"]);
        Assert.Equal("TOO_LONG", errors["contactPhone"]);
    }

    [Fact]
    public void BusinessCodeFormatIsPrefixYearAndSixDigits()
    {
        Assert.Equal("KH-2026-000001", CodeSequenceService.Format("KH", 2026, 1));
        Assert.Equal("HD-2027-123456", CodeSequenceService.Format("HD", 2027, 123456));
    }
}
