using HTTTHD.Api.Payments;
using HTTTHD.Api.Workflow;

namespace HTTTHD.Tests.Payments;

public sealed class PaymentCalculatorTests
{
    [Theory]
    [InlineData("1", "1.005", "10", "1.01", "0.10", "1.11")]
    [InlineData("3", "0.05", "10", "0.15", "0.02", "0.17")]
    [InlineData("2.5", "123.456", "8", "308.64", "24.69", "333.33")]
    [InlineData("0", "10", "10", "0", "0", "0")]
    public void Rounds_each_net_then_tax_away_from_zero(string quantity, string price, string tax,
        string net, string taxAmount, string total)
    {
        decimal D(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        var result = PaymentCalculator.Calculate(D(quantity), D(price), D(tax));
        Assert.Equal(D(net), result.Net);
        Assert.Equal(D(taxAmount), result.Tax);
        Assert.Equal(D(total), result.Total);
    }

    [Fact]
    public void Totals_are_the_sum_of_rounded_lines()
    {
        var result = PaymentCalculator.Sum([PaymentCalculator.Calculate(1, 1.005m, 10), PaymentCalculator.Calculate(3, .05m, 10)]);
        Assert.Equal(1.16m, result.Net);
        Assert.Equal(.12m, result.Tax);
        Assert.Equal(1.28m, result.Total);
    }

    [Theory]
    [InlineData("-1", "1", "10")]
    [InlineData("1", "-1", "10")]
    [InlineData("1", "1", "101")]
    [InlineData("1.0000001", "1", "10")]
    [InlineData("999999999999", "999999999999", "10")]
    public void Rejects_negative_precision_and_out_of_range_inputs(string quantity, string price, string tax)
    {
        decimal D(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Throws<WorkflowException>(() => PaymentCalculator.Calculate(D(quantity), D(price), D(tax)));
    }
}
