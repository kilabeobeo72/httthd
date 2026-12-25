using System.Globalization;
using HTTTHD.Api.Workflow;

namespace HTTTHD.Api.Payments;

public sealed record PaymentAmounts(decimal Net, decimal Tax, decimal Total);

public static class PaymentCalculator
{
    public const int Scale = 2;
    public const decimal MaxMoney = 999_999_999_999_999.99m;
    private const decimal MaxOperand = 999_999_999_999.999999m;

    public static PaymentAmounts Calculate(decimal quantity, decimal unitPrice, decimal taxRate)
    {
        ValidateOperand(quantity, "quantity");
        ValidateOperand(unitPrice, "unitPrice");
        if (taxRate is < 0 or > 100 || decimal.Round(taxRate, 4) != taxRate)
            throw WorkflowException.Invalid("taxRate", "INVALID_VALUE");
        try
        {
            var net = Round(checked(quantity * unitPrice));
            var tax = Round(checked(net * taxRate / 100m));
            return Validate(new(net, tax, checked(net + tax)));
        }
        catch (OverflowException) { throw WorkflowException.Invalid("total", "TOO_LARGE"); }
    }

    public static PaymentAmounts Sum(IEnumerable<PaymentAmounts> lines)
    {
        try
        {
            decimal net = 0, tax = 0, total = 0;
            foreach (var line in lines)
            {
                net = checked(net + line.Net);
                tax = checked(tax + line.Tax);
                total = checked(total + line.Total);
            }
            return Validate(new(net, tax, total));
        }
        catch (OverflowException) { throw WorkflowException.Invalid("total", "TOO_LARGE"); }
    }

    public static decimal Parse(string? text, string field)
    {
        if (!decimal.TryParse(text?.Trim(), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var value)) throw WorkflowException.Invalid(field, "INVALID_NUMBER");
        return value;
    }

    public static string Text(decimal value) => value.ToString("0.############################", CultureInfo.InvariantCulture);
    private static decimal Round(decimal value) => decimal.Round(value, Scale, MidpointRounding.AwayFromZero);

    internal static bool SupportsOperand(decimal value) => value is >= 0 and <= MaxOperand &&
        decimal.Round(value, 6) == value;

    private static void ValidateOperand(decimal value, string field)
    {
        if (!SupportsOperand(value))
            throw WorkflowException.Invalid(field, "INVALID_VALUE");
    }

    private static PaymentAmounts Validate(PaymentAmounts amounts)
    {
        if (amounts.Net < 0 || amounts.Tax < 0 || amounts.Total < 0 || amounts.Total > MaxMoney)
            throw WorkflowException.Invalid("total", "OUT_OF_RANGE");
        return amounts;
    }
}
