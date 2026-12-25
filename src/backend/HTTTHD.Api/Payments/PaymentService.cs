using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Payments;

public sealed class PaymentService(AppDbContext db, PaymentDocumentStore store, IBillingSource source,
    CodeSequenceService sequences, AuditWriter audit, TimeProvider clock, EffectiveContractTermsService contractTerms)
{
    public async Task<PaymentPage> ListAsync(Guid actor, int page, int pageSize, string? search, CancellationToken ct)
    {
        await store.RequireAsync(actor, "PAYMENT_VIEW", ct);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = (await store.ScopeAsync(actor, ct)).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(row => row.Code.Contains(search.Trim()));
        var total = await query.CountAsync(ct);
        var offset = ((long)page - 1) * pageSize;
        if (offset >= total) return new([], page, pageSize, total);
        var rows = await query.Include(row => row.Lines).OrderByDescending(row => row.UpdatedAtUtc).ThenBy(row => row.Id)
            .Skip((int)offset).Take(pageSize).ToListAsync(ct);
        var items = new List<PaymentItem>();
        foreach (var row in rows) items.Add(await store.ToItemAsync(row, ct));
        return new(items, page, pageSize, total);
    }

    public async Task<PaymentItem> GetAsync(Guid actor, Guid id, CancellationToken ct) =>
        await store.ToItemAsync(await store.VisibleAsync(actor, id, ct), ct);

    public async Task<BillingPreview> PreviewAsync(Guid actor, CreatePaymentInput input, CancellationToken ct)
    {
        await store.RequireAsync(actor, "PAYMENT_CREATE", ct);
        var contract = await store.RequireContractOwnerAsync(actor, input.ContractId, ct);
        ValidatePeriod(input);
        if (!await db.Customers.AnyAsync(row => row.Id == contract.CustomerId && row.Status == CustomerStatus.Active, ct))
            throw WorkflowException.Conflict("CUSTOMER_SUSPENDED");
        await RequireEffectiveContractAsync(contract, input, ct);
        var snapshot = await source.ReadAsync(input.ContractId, input.PeriodStart, input.PeriodEnd, ct);
        ValidateSource(snapshot, input, contract.Version, contract.CurrencyCode);
        var lines = snapshot.Lines.Select((line, index) => FromSource(line, Guid.Empty, index + 1)).ToList();
        var amounts = PaymentCalculator.Sum(lines.Select(line => new PaymentAmounts(line.Net, line.Tax, line.Total)));
        return new(snapshot.Id, input.ContractId, snapshot.ContractVersion, input.PeriodStart, input.PeriodEnd,
            snapshot.CurrencyCode, lines.Select(PaymentDocumentStore.ToLineItem).ToList(),
            PaymentCalculator.Text(amounts.Net), PaymentCalculator.Text(amounts.Tax), PaymentCalculator.Text(amounts.Total));
    }

    public Task<PaymentItem> CreateAsync(Guid actor, Guid key, CreatePaymentInput input, CancellationToken ct)
    {
        ValidatePeriod(input);
        return Commands.ExecuteAsync(actor, key, new { operation = "payment:create", input },
            async () => { await store.RequireAsync(actor, "PAYMENT_CREATE", ct); await store.RequireContractOwnerAsync(actor, input.ContractId, ct); },
            async () =>
            {
                var contract = await store.LockContractAsync(input.ContractId, ct);
                if (contract.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
                await RequireEffectiveContractAsync(contract, input, ct);
                var snapshot = await source.ReadAsync(input.ContractId, input.PeriodStart, input.PeriodEnd, ct);
                ValidateSource(snapshot, input, contract.Version, contract.CurrencyCode);
                if (await db.PaymentStatements.AnyAsync(row => row.Kind == "Original" && row.SourceSnapshotId == snapshot.Id, ct))
                    throw WorkflowException.Conflict("PAYMENT_SOURCE_ALREADY_USED");
                var now = clock.GetUtcNow();
                var payment = new PaymentStatement
                {
                    Id = Guid.NewGuid(), Code = await sequences.NextAsync("BTT", now, ct), ContractId = input.ContractId,
                    OwnerAccountId = actor, SourceSnapshotId = snapshot.Id, SourceSnapshotJson = WorkflowJson.Serialize(snapshot),
                    PeriodStart = input.PeriodStart, PeriodEnd = input.PeriodEnd, CurrencyCode = snapshot.CurrencyCode,
                    CreatedAtUtc = now, UpdatedAtUtc = now
                };
                payment.Lines = snapshot.Lines.Select((line, index) => FromSource(line, payment.Id, index + 1)).ToList();
                Recalculate(payment);
                await source.ReserveAsync(snapshot, payment.Id, ct);
                db.PaymentStatements.Add(payment);
                var item = await store.ToItemAsync(payment, ct);
                await WriteAuditAsync(actor, "PAYMENT_CREATE", payment, null, item, null, key, ct);
                return item;
            }, ct);
    }

    public Task<PaymentItem> UpdateAsync(Guid actor, Guid id, Guid key, UpdatePaymentInput input, CancellationToken ct)
    {
        var reason = Reason(input.Reason);
        return Commands.ExecuteAsync(actor, key, new { operation = "payment:update", id, input = input with { Reason = reason } },
            () => AuthorizeOwnerAsync(actor, id, "PAYMENT_UPDATE", ct),
            async () =>
            {
                var payment = await store.LockAsync(id, ct);
                PaymentDocumentStore.RequireEditable(payment, input.Version);
                if (input.Lines is null || input.Lines.Count != payment.Lines.Count ||
                    input.Lines.Select(line => line.Id).Distinct().Count() != input.Lines.Count ||
                    input.Lines.Any(line => payment.Lines.All(known => known.Id != line.Id)))
                    throw WorkflowException.Invalid("lines", "INVALID_SET");
                var before = await store.ToItemAsync(payment, ct);
                foreach (var edit in input.Lines)
                {
                    var line = payment.Lines.Single(row => row.Id == edit.Id);
                    var quantity = PaymentCalculator.Parse(edit.Quantity, "quantity");
                    var price = PaymentCalculator.Parse(edit.UnitPrice, "unitPrice");
                    PaymentCalculator.Calculate(quantity, price, line.TaxRate);
                    line.Quantity = quantity;
                    line.UnitPrice = price;
                    line.IsIncluded = edit.IsIncluded;
                }
                Recalculate(payment);
                payment.Version++;
                payment.UpdatedAtUtc = clock.GetUtcNow();
                payment.ReconciledVersion = null;
                payment.ReconciledBy = null;
                payment.ReconciledAtUtc = null;
                var after = await store.ToItemAsync(payment, ct);
                await WriteAuditAsync(actor, "PAYMENT_UPDATE", payment, before, after, reason, key, ct);
                return after;
            }, ct);
    }

    public Task<PaymentItem> ReconcileAsync(Guid actor, Guid id, Guid key, int version, CancellationToken ct) =>
        Commands.ExecuteAsync(actor, key, new { operation = "payment:reconcile", id, version },
            () => AuthorizeOwnerAsync(actor, id, "PAYMENT_UPDATE", ct),
            async () =>
            {
                var payment = await store.LockAsync(id, ct);
                PaymentDocumentStore.RequireEditable(payment, version);
                PaymentDocumentStore.RequireFinanciallyValid(payment);
                var before = await store.ToItemAsync(payment, ct);
                payment.Version++;
                payment.ReconciledVersion = payment.Version;
                payment.ReconciledBy = actor;
                payment.ReconciledAtUtc = clock.GetUtcNow();
                payment.UpdatedAtUtc = payment.ReconciledAtUtc.Value;
                var after = await store.ToItemAsync(payment, ct);
                await WriteAuditAsync(actor, "PAYMENT_RECONCILE", payment, before, after, null, key, ct);
                return after;
            }, ct);

    public Task<PaymentItem> AdjustAsync(Guid actor, Guid id, Guid key, PaymentChangeInput input, CancellationToken ct)
    {
        var reason = Reason(input.Reason);
        return Commands.ExecuteAsync(actor, key, new { operation = "payment:adjust", id, input = input with { Reason = reason } },
            () => AuthorizeOwnerAsync(actor, id, "PAYMENT_ADJUST", ct),
            async () =>
            {
                var original = await store.LockAsync(id, ct);
                PaymentDocumentStore.RequireChangeable(original);
                if (original.Version != input.Version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
                var now = clock.GetUtcNow();
                var payment = new PaymentStatement
                {
                    Id = Guid.NewGuid(), Code = await sequences.NextAsync("DCBTT", now, ct), ContractId = original.ContractId,
                    OwnerAccountId = actor, Kind = "Adjustment", OriginalId = id, SourceSnapshotId = original.SourceSnapshotId,
                    SourceSnapshotJson = original.SourceSnapshotJson, PeriodStart = original.PeriodStart, PeriodEnd = original.PeriodEnd,
                    CurrencyCode = original.CurrencyCode, MoneyScale = original.MoneyScale, RoundingMode = original.RoundingMode,
                    Reason = reason, CreatedAtUtc = now, UpdatedAtUtc = now
                };
                payment.Lines = original.Lines.OrderBy(line => line.Order).Select(line => CopyLine(line, payment.Id)).ToList();
                Recalculate(payment);
                var originalBefore = PaymentWorkflowDocument.ChangeSnapshot(original);
                original.OpenChangeId = payment.Id;
                original.Version++;
                original.UpdatedAtUtc = now;
                db.PaymentStatements.Add(payment);
                await WriteChangeOpenedAsync(actor, original, originalBefore, reason, key, ct);
                var item = await store.ToItemAsync(payment, ct);
                await WriteAuditAsync(actor, "PAYMENT_ADJUSTMENT_CREATE", payment, null, item, reason, key, ct);
                return item;
            }, ct);
    }

    public Task<PaymentCancellationItem> CancelAsync(Guid actor, Guid id, Guid key, PaymentChangeInput input, CancellationToken ct)
    {
        var reason = Reason(input.Reason);
        return Commands.ExecuteAsync(actor, key, new { operation = "payment:cancel", id, input = input with { Reason = reason } },
            () => AuthorizeOwnerAsync(actor, id, "PAYMENT_ADJUST", ct),
            async () =>
            {
                var original = await store.LockAsync(id, ct);
                PaymentDocumentStore.RequireChangeable(original);
                if (original.Version != input.Version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
                var now = clock.GetUtcNow();
                var request = new PaymentCancellationRequest
                {
                    Id = Guid.NewGuid(), Code = await sequences.NextAsync("HYBTT", now, ct), OriginalPaymentId = id,
                    OwnerAccountId = actor, Reason = reason, CreatedAtUtc = now, UpdatedAtUtc = now
                };
                var originalBefore = PaymentWorkflowDocument.ChangeSnapshot(original);
                original.OpenChangeId = request.Id;
                original.Version++;
                original.UpdatedAtUtc = now;
                db.PaymentCancellationRequests.Add(request);
                await WriteChangeOpenedAsync(actor, original, originalBefore, reason, key, ct);
                var item = PaymentDocumentStore.ToCancellationItem(request);
                await audit.WriteAsync(actor, "PAYMENT_CANCELLATION_CREATE", "PaymentCancellation", request.Id, null, item,
                    reason, ct, "PaymentStatement", id, correlationId: key);
                return item;
            }, ct);
    }

    public Task<PaymentCancellationItem> UpdateCancellationAsync(Guid actor, Guid id, Guid key, PaymentChangeInput input, CancellationToken ct)
    {
        var reason = Reason(input.Reason);
        return Commands.ExecuteAsync(actor, key, new { operation = "payment:cancel-update", id, input = input with { Reason = reason } },
            async () =>
            {
                await store.RequireAsync(actor, "PAYMENT_ADJUST", ct);
                if ((await store.VisibleCancellationAsync(actor, id, ct)).OwnerAccountId != actor)
                    throw new WorkflowException(403, "FORBIDDEN");
            },
            async () =>
            {
                var request = await store.LockCancellationAsync(id, ct);
                if (request.Status is not ("Draft" or "RevisionRequested"))
                    throw WorkflowException.Conflict("PAYMENT_CANCELLATION_NOT_EDITABLE");
                if (request.Version != input.Version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
                var before = PaymentDocumentStore.ToCancellationItem(request);
                request.Reason = reason;
                request.Version++;
                request.UpdatedAtUtc = clock.GetUtcNow();
                var after = PaymentDocumentStore.ToCancellationItem(request);
                await audit.WriteAsync(actor, "PAYMENT_CANCELLATION_UPDATE", "PaymentCancellation", id, before, after,
                    reason, ct, "PaymentStatement", request.OriginalPaymentId, correlationId: key);
                return after;
            }, ct);
    }

    private IdempotentCommandExecutor Commands => new(db, clock);

    private Task WriteChangeOpenedAsync(Guid actor, PaymentStatement original, object before, string reason, Guid key, CancellationToken ct) =>
        audit.WriteAsync(actor, "PAYMENT_CHANGE_OPENED", "PaymentStatement", original.Id, before,
            PaymentWorkflowDocument.ChangeSnapshot(original), reason, ct, "PaymentStatement", original.Id, correlationId: key);

    private async Task AuthorizeOwnerAsync(Guid actor, Guid id, string permission, CancellationToken ct)
    {
        await store.RequireAsync(actor, permission, ct);
        if ((await store.VisibleAsync(actor, id, ct)).OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
    }

    private Task WriteAuditAsync(Guid actor, string action, PaymentStatement payment, object? before, object after,
        string? reason, Guid key, CancellationToken ct) => audit.WriteAsync(actor, action,
            payment.Kind == "Original" ? "PaymentStatement" : "PaymentAdjustment", payment.Id, before, after, reason, ct,
            payment.Kind == "Original" ? "PaymentStatement" : "PaymentAdjustment", payment.Id, correlationId: key);

    // Gói A, mục 5–12: xác thực thời hạn từ hợp đồng và phụ lục, kể cả giữa hai lần quét vòng đời.
    private async Task RequireEffectiveContractAsync(Contract contract, CreatePaymentInput input, CancellationToken ct)
    {
        if (contract.Status != ContractStatus.Active) throw WorkflowException.Conflict("CONTRACT_NOT_ACTIVE");
        var changes = await contractTerms.ApprovedAsync(contract.Id, ct);
        var today = EffectiveContractTermsService.BusinessDate(clock.GetUtcNow());
        if (!EffectiveContractTermsService.Resolve(contract, changes, today).IsEffective)
            throw WorkflowException.Conflict("CONTRACT_NOT_ACTIVE");
        var period = EffectiveContractTermsService.Resolve(contract, changes, input.PeriodEnd);
        if (!period.IsEffective || period.EffectiveFrom > input.PeriodStart)
            throw WorkflowException.Conflict("BILLING_SOURCE_INVALID");
    }

    private static void ValidatePeriod(CreatePaymentInput input)
    {
        if (input.ContractId == Guid.Empty) throw WorkflowException.Invalid("contractId", "REQUIRED");
        if (input.PeriodStart == default || input.PeriodEnd == default || input.PeriodStart > input.PeriodEnd)
            throw WorkflowException.Invalid("periodEnd", "INVALID_PERIOD");
    }

    private static void ValidateSource(BillingSourceSnapshot snapshot, CreatePaymentInput input, int contractVersion, string currency)
    {
        BillingSourceValidator.Validate(snapshot, input.ContractId, input.PeriodStart, input.PeriodEnd);
        if (snapshot.ContractVersion != contractVersion || snapshot.CurrencyCode != currency)
            throw WorkflowException.Conflict("BILLING_SOURCE_STALE");
    }

    public static string Reason(string? value)
    {
        var reason = value?.Trim() ?? "";
        if (reason.Length is < 1 or > 1000) throw WorkflowException.Invalid("reason", "BETWEEN_1_AND_1000");
        return reason;
    }

    public static void Recalculate(PaymentStatement payment)
    {
        foreach (var line in payment.Lines)
        {
            var amounts = PaymentCalculator.Calculate(line.Quantity, line.UnitPrice, line.TaxRate);
            line.Net = line.IsIncluded ? amounts.Net : 0;
            line.Tax = line.IsIncluded ? amounts.Tax : 0;
            line.Total = line.IsIncluded ? amounts.Total : 0;
        }
        var total = PaymentCalculator.Sum(payment.Lines.Select(line => new PaymentAmounts(line.Net, line.Tax, line.Total)));
        payment.Net = total.Net;
        payment.Tax = total.Tax;
        payment.Total = total.Total;
    }

    private static PaymentStatementLine FromSource(BillingSourceLine source, Guid paymentId, int order)
    {
        var amounts = PaymentCalculator.Calculate(source.Quantity, source.UnitPrice, source.TaxRate);
        return new PaymentStatementLine
        {
            Id = Guid.NewGuid(), PaymentId = paymentId, Order = order, SourceLineId = source.Id,
            ServiceId = source.ServiceId, ServiceCode = source.ServiceCode, ServiceName = source.ServiceName, Unit = source.Unit,
            IsRequired = source.IsRequired, PriceVersionId = source.PriceVersionId, PriceVersion = source.PriceVersion,
            VolumeConfirmationId = source.VolumeConfirmationId, VolumeRevision = source.VolumeRevision,
            OriginalQuantity = source.Quantity, OriginalUnitPrice = source.UnitPrice, Quantity = source.Quantity,
            UnitPrice = source.UnitPrice, TaxRate = source.TaxRate, Net = amounts.Net, Tax = amounts.Tax, Total = amounts.Total
        };
    }

    private static PaymentStatementLine CopyLine(PaymentStatementLine source, Guid paymentId) => new()
    {
        Id = Guid.NewGuid(), PaymentId = paymentId, Order = source.Order, SourceLineId = source.SourceLineId,
        ServiceId = source.ServiceId, ServiceCode = source.ServiceCode, ServiceName = source.ServiceName, Unit = source.Unit,
        IsRequired = source.IsRequired, IsIncluded = source.IsIncluded, PriceVersionId = source.PriceVersionId,
        PriceVersion = source.PriceVersion, VolumeConfirmationId = source.VolumeConfirmationId, VolumeRevision = source.VolumeRevision,
        OriginalQuantity = source.OriginalQuantity, OriginalUnitPrice = source.OriginalUnitPrice,
        Quantity = source.Quantity, UnitPrice = source.UnitPrice, TaxRate = source.TaxRate
    };
}
