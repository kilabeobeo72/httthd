using HTTTHD.Api.Payments;
using HTTTHD.Api.Pricing;
using HTTTHD.Api.Workflow;
using Microsoft.Extensions.DependencyInjection;

namespace HTTTHD.Tests.Payments;

public sealed class BillingSourceTests
{
    [Fact]
    public void Payment_services_default_to_package_b_source_and_allow_development_sample_override()
    {
        var defaultServices = new ServiceCollection();
        defaultServices.AddPaymentServices();
        Assert.Equal(typeof(PricingBillingSource),
            defaultServices.Last(descriptor => descriptor.ServiceType == typeof(IBillingSource)).ImplementationType);

        var enabledServices = new ServiceCollection();
        enabledServices.AddPaymentServices(enableDevelopmentSampleSource: true);
        Assert.Equal(typeof(DevelopmentSampleBillingSource),
            enabledServices.Last(descriptor => descriptor.ServiceType == typeof(IBillingSource)).ImplementationType);
    }

    [Fact]
    public void Development_sample_deterministic_ids_are_stable_and_distinct()
    {
        var a1 = DevelopmentSampleBillingSource.DeterministicId("sample:snapshot:1");
        var a2 = DevelopmentSampleBillingSource.DeterministicId("sample:snapshot:1");
        var b = DevelopmentSampleBillingSource.DeterministicId("sample:snapshot:2");
        Assert.Equal(a1, a2);
        Assert.NotEqual(a1, b);
    }
    [Theory]
    [InlineData("contract-period")]
    [InlineData("price-period")]
    [InlineData("volume-period")]
    [InlineData("unconfirmed")]
    [InlineData("duplicate-line")]
    [InlineData("empty")]
    [InlineData("line-outside-period")]
    public void Invalid_source_revisions_and_periods_are_rejected(string scenario)
    {
        var snapshot = Snapshot();
        var line = snapshot.Lines[0];
        snapshot = scenario switch
        {
            "contract-period" => snapshot with { ContractEffectiveTo = snapshot.PeriodEnd.AddDays(-1) },
            "price-period" => snapshot with { Lines = [line with { PriceFrom = line.ChargeFrom.AddDays(1) }] },
            "volume-period" => snapshot with { Lines = [line with { VolumeTo = line.ChargeTo.AddDays(1) }] },
            "unconfirmed" => snapshot with { Lines = [line with { VolumeConfirmed = false }] },
            "duplicate-line" => snapshot with { Lines = [line, line] },
            "empty" => snapshot with { Lines = [] },
            "line-outside-period" => snapshot with { Lines = [line with { ChargeTo = snapshot.PeriodEnd.AddDays(1) }] },
            _ => throw new InvalidOperationException()
        };
        var error = Assert.Throws<WorkflowException>(() => BillingSourceValidator.Validate(snapshot, snapshot.ContractId, snapshot.PeriodStart, snapshot.PeriodEnd));
        Assert.Equal("BILLING_SOURCE_INVALID", error.Code);
    }

    [Fact]
    public void Confirmed_source_covering_inclusive_period_is_valid()
    {
        var snapshot = Snapshot();
        BillingSourceValidator.Validate(snapshot, snapshot.ContractId, snapshot.PeriodStart, snapshot.PeriodEnd);
    }

    private static BillingSourceSnapshot Snapshot()
    {
        var start = new DateOnly(2026, 1, 1);
        var end = new DateOnly(2026, 1, 31);
        return new()
        {
            Id = Guid.NewGuid(), ContractId = Guid.NewGuid(), ContractVersion = 1,
            ContractEffectiveFrom = start, ContractEffectiveTo = end, PeriodStart = start, PeriodEnd = end,
            CurrencyCode = "VND", Lines = [new()
            {
                Id = Guid.NewGuid(), ServiceId = Guid.NewGuid(), ServiceCode = "KHO", ServiceName = "Lưu kho", Unit = "tấn",
                IsRequired = true, PriceVersionId = Guid.NewGuid(), PriceVersion = "v1", ChargeFrom = start, ChargeTo = end,
                PriceFrom = start, PriceTo = end, VolumeConfirmationId = Guid.NewGuid(), VolumeRevision = "v1",
                VolumeConfirmed = true, VolumeFrom = start, VolumeTo = end, Quantity = 3m, UnitPrice = .05m, TaxRate = 10m
            }]
        };
    }
}
