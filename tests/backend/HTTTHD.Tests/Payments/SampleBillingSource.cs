using HTTTHD.Api.Data;
using HTTTHD.Api.Payments;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;

namespace HTTTHD.Tests.Payments;

internal sealed class SampleBillingState
{
    private readonly ConcurrentDictionary<(Guid ContractId, DateOnly Start, DateOnly End, string Version), Guid> ids = new();
    public decimal UnitPrice { get; set; } = .05m;
    public string PriceVersion { get; set; } = "v1";
    public bool VolumeConfirmed { get; set; } = true;
    public bool FailReservation { get; set; }
    public Guid SnapshotId(Guid contractId, DateOnly start, DateOnly end) => ids.GetOrAdd((contractId, start, end, PriceVersion), _ => Guid.NewGuid());
}

internal sealed class SampleBillingSource(AppDbContext db, SampleBillingState state) : IBillingSource
{
    public async Task<BillingSourceSnapshot> ReadAsync(Guid contractId, DateOnly start, DateOnly end, CancellationToken ct)
    {
        var contract = await db.Contracts.AsNoTracking().SingleAsync(row => row.Id == contractId, ct);
        return new BillingSourceSnapshot
        {
            Id = state.SnapshotId(contractId, start, end), ContractId = contractId, ContractVersion = contract.Version,
            ContractEffectiveFrom = contract.StartDate, ContractEffectiveTo = contract.EndDate,
            PeriodStart = start, PeriodEnd = end, CurrencyCode = contract.CurrencyCode,
            Lines = [new BillingSourceLine
            {
                Id = contractId, ServiceId = Guid.Parse("10000000-0000-0000-0000-000000000001"),
                ServiceCode = "WAREHOUSE", ServiceName = "Lưu kho", Unit = "ngày", IsRequired = true,
                PriceVersionId = Guid.Parse("20000000-0000-0000-0000-000000000001"), PriceVersion = state.PriceVersion,
                ChargeFrom = start, ChargeTo = end, PriceFrom = contract.StartDate, PriceTo = contract.EndDate,
                VolumeConfirmationId = Guid.Parse("30000000-0000-0000-0000-000000000001"), VolumeRevision = "v1",
                VolumeConfirmed = state.VolumeConfirmed, VolumeFrom = start, VolumeTo = end, Quantity = 3, UnitPrice = state.UnitPrice, TaxRate = 10
            }]
        };
    }

    public async Task ReserveAsync(BillingSourceSnapshot snapshot, Guid paymentId, CancellationToken ct)
    {
        if (!state.FailReservation) return;
        db.OutboxMessages.Add(new()
        {
            Id = Guid.NewGuid(), EventType = "TestBillingReservation", DocumentType = "PaymentStatement", DocumentId = paymentId,
            OccurredAtUtc = DateTimeOffset.UtcNow, NextAttemptAtUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        throw HTTTHD.Api.Workflow.WorkflowException.Conflict("TEST_RESERVATION_FAILED");
    }
}
