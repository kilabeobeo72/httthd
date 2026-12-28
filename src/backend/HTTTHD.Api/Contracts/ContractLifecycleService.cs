// Gói A, mục 5–8: ngày kết thúc tính trọn ngày. Yêu cầu hủy đã duyệt đóng hợp đồng từ ngày áp dụng.
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Signing;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Contracts;

public sealed class ContractLifecycleService(AppDbContext db, EffectiveContractTermsService terms,
    AuditWriter audit, TimeProvider clock, SigningDocumentStore? signing = null)
{
    public async Task AdvanceDueAsync(CancellationToken ct)
    {
        var day = EffectiveContractTermsService.BusinessDate(clock.GetUtcNow());
        var ids = await db.Contracts.AsNoTracking().Where(row =>
                (row.Status == ContractStatus.Approved && (row.EffectiveStartDate ?? row.StartDate) <= day) ||
                (row.Status == ContractStatus.Active && (row.EndDate < day || db.ContractChanges.Any(change =>
                    change.ContractId == row.Id && change.Status == ContractStatus.Approved &&
                    change.EffectiveDate <= day && (change.DocumentType == ContractChange.Cancellation ||
                        (change.DocumentType == ContractChange.Addendum && change.EndDate < day))))))
            .Select(row => row.Id).ToListAsync(ct);
        foreach (var id in ids)
        {
            await AdvanceAsync(id, ct);
            db.ChangeTracker.Clear();
        }
    }

    public async Task AdvanceAsync(Guid id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var (contract, activeCustomer) = await LockAsync(db, id, ct);
        await AdvanceLockedAsync(contract, activeCustomer, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    internal async Task AdvanceLockedAsync(Contract contract, bool activeCustomer, CancellationToken ct)
    {
        if (contract.Status is not (ContractStatus.Approved or ContractStatus.Active)) return;
        var now = clock.GetUtcNow();
        var day = EffectiveContractTermsService.BusinessDate(now);
        var changes = await terms.ApprovedAsync(contract.Id, ct);
        var cancellation = EffectiveContractTermsService.CancellationDate(changes);
        var current = EffectiveContractTermsService.Resolve(contract, changes, day);
        var status = contract.Status;
        if (cancellation <= day) status = ContractStatus.Cancelled;
        else if (current.EffectiveTo < day) status = ContractStatus.Expired;
        else if (status == ContractStatus.Approved && activeCustomer && current.IsEffective) status = ContractStatus.Active;
        if (status == contract.Status) return;

        var before = Snapshot(contract);
        contract.Status = status;
        contract.Version++;
        contract.UpdatedAtUtc = now;
        var transition = status switch
        {
            ContractStatus.Active => (Action: "CONTRACT_ACTIVATED", Event: "ContractActivated", Day: current.EffectiveFrom),
            ContractStatus.Cancelled => (Action: "CONTRACT_CANCELLED", Event: "ContractCancelled", Day: cancellation!.Value),
            _ => (Action: "CONTRACT_EXPIRED", Event: "ContractExpired", Day: current.EffectiveTo.AddDays(1))
        };
        var reason = status == ContractStatus.Cancelled ?
            changes.Single(row => row.DocumentType == ContractChange.Cancellation).Reason : null;
        if (status == ContractStatus.Cancelled && signing is not null)
        {
            await signing.CancelOpenSessionsForDocumentAsync(
                SigningDocumentTypes.Contract, contract.Id, null, reason ?? "Hợp đồng đã hủy.", now, ct);
        }
        await audit.WriteAsync(null, transition.Action, "Contract", contract.Id, before, Snapshot(contract),
            reason, ct, "Contract", contract.Id);
        var eventId = Guid.NewGuid();
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = eventId, EventType = transition.Event, DocumentType = "Contract", DocumentId = contract.Id,
            DocumentVersion = contract.Version, OccurredAtUtc = now, NextAttemptAtUtc = now,
            PayloadJson = WorkflowJson.Serialize(new
            {
                eventId, schemaVersion = 1, eventType = transition.Event, occurredAtUtc = now, documentType = "Contract",
                documentId = contract.Id, documentCode = contract.Code, documentVersion = contract.Version,
                actorId = (Guid?)null, ownerAccountId = contract.OwnerAccountId, contract.Status, effectiveDate = transition.Day
            })
        });
    }

    internal static async Task<(Contract Contract, bool ActiveCustomer)> LockAsync(AppDbContext db, Guid id, CancellationToken ct)
    {
        var customerId = await db.Contracts.AsNoTracking().Where(row => row.Id == id)
            .Select(row => (Guid?)row.CustomerId).SingleOrDefaultAsync(ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        var customer = await db.Customers.FromSqlInterpolated(
            $"SELECT * FROM \"Customers\" WHERE \"Id\" = {customerId} FOR SHARE").AsNoTracking().SingleAsync(ct);
        var contract = await db.Contracts.FromSqlInterpolated(
            $"SELECT * FROM \"Contracts\" WHERE \"Id\" = {id} FOR UPDATE").SingleAsync(ct);
        return (contract, customer.Status == CustomerStatus.Active);
    }

    private static object Snapshot(Contract row) => new { row.Status, row.Version, row.EffectiveStartDate };
}

public sealed class ContractLifecycleWorker(IServiceScopeFactory scopes, ILogger<ContractLifecycleWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ContractLifecycleService>().AdvanceDueAsync(stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(error, "Contract lifecycle processing failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
