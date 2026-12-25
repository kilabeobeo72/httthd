// Gói A, mục 2 và 6–10: quyền theo hồ sơ, hiệu lực phụ lục và hủy qua F1.
using HTTTHD.Api.Common;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Contracts;

public sealed class ContractChangeService(AppDbContext db, RecordScopeService scopes, CodeSequenceService sequences,
    IdempotentCommandExecutor commands, EffectiveContractTermsService terms, AuditWriter audit, TimeProvider clock)
{
    public static string Permission(string type) => type == ContractChange.Addendum ? "ANNEX_CREATE" : "CONTRACT_CANCEL";

    public async Task<IReadOnlyList<ContractChangeItem>> ListAsync(Guid actor, Guid contractId, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(actor, ct);
        var parent = await scope.Apply(db.Contracts.AsNoTracking()).SingleOrDefaultAsync(row => row.Id == contractId, ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        var rows = await VisibleQuery(actor, scope.ViewAll).Where(row => row.ContractId == contractId)
            .OrderByDescending(row => row.CreatedAtUtc).ThenBy(row => row.Id).ToListAsync(ct);
        var held = await IsHeldAsync(parent.CustomerId, ct);
        return rows.Select(row => ToItem(row, parent, held)).ToList();
    }

    public async Task<ContractChangeItem> GetAsync(Guid actor, string type, Guid id, CancellationToken ct)
    {
        var row = await VisibleAsync(actor, type, id, ct);
        var parent = await db.Contracts.AsNoTracking().SingleAsync(contract => contract.Id == row.ContractId, ct);
        return ToItem(row, parent, await IsHeldAsync(parent.CustomerId, ct));
    }

    internal async Task<ContractChange> VisibleAsync(Guid actor, string type, Guid id, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(actor, ct);
        return await VisibleQuery(actor, scope.ViewAll).SingleOrDefaultAsync(row => row.Id == id && row.DocumentType == type, ct)
            ?? throw new WorkflowException(404, "CONTRACT_CHANGE_NOT_FOUND");
    }

    internal async Task<(ContractChange Change, Contract Parent)> LockAsync(string type, Guid id, CancellationToken ct)
    {
        var parentId = await db.ContractChanges.AsNoTracking().Where(row => row.Id == id && row.DocumentType == type)
            .Select(row => (Guid?)row.ContractId).SingleOrDefaultAsync(ct)
            ?? throw new WorkflowException(404, "CONTRACT_CHANGE_NOT_FOUND");
        var parent = await LockActiveCustomerAsync(parentId, ct);
        var row = await db.ContractChanges.FromSqlInterpolated(
            $"SELECT * FROM \"ContractChanges\" WHERE \"Id\" = {id} FOR UPDATE").SingleAsync(ct);
        return (row, parent);
    }

    public Task<ContractChangeItem> CreateAsync(Guid actor, Guid contractId, string type, Guid key,
        ContractChangeInput input, CancellationToken ct) =>
        commands.ExecuteAsync(actor, key, new { operation = "createContractChange", type, contractId, input },
            async () =>
            {
                var scope = await scopes.GetAsync(actor, ct);
                var parent = await scope.Apply(db.Contracts.AsNoTracking()).SingleOrDefaultAsync(row => row.Id == contractId, ct)
                    ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
                RequireOwner(actor, parent);
            },
            async () =>
            {
                var parent = await LockActiveCustomerAsync(contractId, ct);
                RequireOwner(actor, parent);
                var now = clock.GetUtcNow();
                var row = new ContractChange
                {
                    Id = Guid.NewGuid(), ContractId = parent.Id, OwnerAccountId = actor, DocumentType = type,
                    Code = await sequences.NextAsync(type == ContractChange.Addendum ? "PLHD" : "YCHD", now, ct),
                    CreatedAtUtc = now, UpdatedAtUtc = now
                };
                SetContent(row, input);
                await ValidateAsync(row, parent, now, false, ct);
                db.ContractChanges.Add(row);
                var item = ToItem(row, parent, false);
                await AuditAsync(actor, "CONTRACT_CHANGE_CREATE", row, null, item, ct);
                return item;
            }, ct);

    public async Task<ContractChangeItem> UpdateAsync(Guid actor, string type, Guid id, ContractChangeInput input,
        CancellationToken ct)
    {
        await VisibleAsync(actor, type, id, ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var (row, parent) = await LockAsync(type, id, ct);
        RequireOwner(actor, parent);
        if (!ContractStatus.IsEditable(row.Status)) throw WorkflowException.Conflict("CONTRACT_CHANGE_NOT_EDITABLE");
        if (input.Version != row.Version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
        var before = ToItem(row, parent, false);
        SetContent(row, input);
        var now = clock.GetUtcNow();
        await ValidateAsync(row, parent, now, false, ct);
        row.Version++;
        row.UpdatedAtUtc = now;
        var after = ToItem(row, parent, false);
        await AuditAsync(actor, "CONTRACT_CHANGE_UPDATE", row, before, after, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return after;
    }

    internal async Task<DateOnly> ValidateAsync(ContractChange row, Contract parent, DateTimeOffset now,
        bool forApproval, CancellationToken ct)
    {
        var today = EffectiveContractTermsService.BusinessDate(now);
        var approved = await terms.ApprovedAsync(parent.Id, ct);
        var current = EffectiveContractTermsService.Resolve(parent, approved, today);
        var proposed = new[] { row.RequestedDate, today.AddDays(1), current.EffectiveFrom }.Max();
        if (parent.Status is not (ContractStatus.Approved or ContractStatus.Active) || current.EffectiveTo < today)
            throw WorkflowException.Conflict("CONTRACT_CHANGE_PARENT_INELIGIBLE");

        var pendingCancellation = await db.ContractChanges.AnyAsync(other => other.ContractId == parent.Id &&
            other.Id != row.Id && other.DocumentType == ContractChange.Cancellation &&
            (other.Status == ContractStatus.Submitted || other.Status == ContractStatus.Approved), ct);
        if (pendingCancellation) throw WorkflowException.Conflict("CONTRACT_CANCELLATION_PENDING");

        if (row.DocumentType == ContractChange.Cancellation)
        {
            if (parent.Status != ContractStatus.Active || !current.IsEffective ||
                !EffectiveContractTermsService.Resolve(parent, approved, proposed).IsEffective)
                throw WorkflowException.Conflict("CONTRACT_CANCELLATION_DATE_INVALID");
            if (await db.ContractChanges.AnyAsync(other => other.ContractId == parent.Id &&
                other.DocumentType == ContractChange.Addendum && other.Status == ContractStatus.Submitted, ct))
                throw WorkflowException.Conflict("CONTRACT_ADDENDUM_PENDING");
            return proposed;
        }

        var atDate = EffectiveContractTermsService.Resolve(parent, approved, proposed);
        var lastDay = EffectiveContractTermsService.Resolve(parent, approved, proposed.AddDays(-1)).EffectiveTo;
        var continuousRenewal = row.EndDate >= proposed && parent.Status == ContractStatus.Active &&
            proposed.DayNumber == lastDay.DayNumber + 1 && today <= lastDay;
        if (!atDate.IsEffective && !continuousRenewal || row.EndDate < proposed)
            throw WorkflowException.Conflict("CONTRACT_ADDENDUM_DATE_INVALID");
        if (row.EndDate > current.EffectiveTo && parent.Status != ContractStatus.Active)
            throw WorkflowException.Conflict("CONTRACT_RENEWAL_REQUIRES_ACTIVE");
        if (forApproval)
        {
            var touched = row.ServiceChanges();
            var prices = touched.Where(service => service.UnitPrice is not null)
                .Select(EffectiveContractTermsService.ServiceKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var added = touched.Where(service => service.AddsService)
                .Select(EffectiveContractTermsService.ServiceKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var other in approved.Where(other => other.DocumentType == ContractChange.Addendum))
            {
                var services = other.ServiceChanges();
                var repeatsAddition = services.Any(service => service.AddsService &&
                    added.Contains(EffectiveContractTermsService.ServiceKey(service)));
                if (repeatsAddition || other.EffectiveDate == proposed &&
                    (row.EndDate is not null && other.EndDate is not null ||
                     row.PaymentTerms is not null && other.PaymentTerms is not null ||
                     services.Any(service => service.UnitPrice is not null &&
                         prices.Contains(EffectiveContractTermsService.ServiceKey(service)))))
                    throw WorkflowException.Conflict("CONTRACT_ADDENDUM_CONFLICT");
            }
        }
        return proposed;
    }

    internal static ContractChangeItem ToItem(ContractChange row, Contract parent, bool held) => new(row.Id,
        parent.Id, parent.Code, row.Code, row.DocumentType, row.OwnerAccountId, row.Status, row.Version, held,
        row.RequestedDate, row.EffectiveDate, row.EndDate, row.PaymentTerms, row.ServiceChanges(), row.Reason,
        parent.CurrencyCode, parent.StartDate, parent.EndDate, parent.PaymentTerms, parent.ServiceTerms);

    private IQueryable<ContractChange> VisibleQuery(Guid actor, bool viewAll) => viewAll
        ? db.ContractChanges.AsNoTracking()
        : db.ContractChanges.AsNoTracking().Where(row => row.OwnerAccountId == actor ||
            db.ApprovalInstances.Any(instance => instance.DocumentId == row.Id && instance.DocumentType == row.DocumentType &&
                instance.Steps.Any(step => step.Assignments.Any(assignment => assignment.AssigneeId == actor))));

    private Task<bool> IsHeldAsync(Guid customerId, CancellationToken ct) =>
        db.Customers.AnyAsync(row => row.Id == customerId && row.Status == CustomerStatus.Suspended, ct);

    private async Task<Contract> LockActiveCustomerAsync(Guid contractId, CancellationToken ct)
    {
        var (parent, active) = await ContractLifecycleService.LockAsync(db, contractId, ct);
        if (!active) throw WorkflowException.Conflict("CUSTOMER_SUSPENDED");
        return parent;
    }

    private static void RequireOwner(Guid actor, Contract parent)
    {
        if (parent.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
    }

    private Task AuditAsync(Guid actor, string action, ContractChange row, object? before, object after, CancellationToken ct) =>
        audit.WriteAsync(actor, action, "Contract", row.ContractId, before, after, row.Reason, ct, row.DocumentType, row.Id);

    private static void SetContent(ContractChange row, ContractChangeInput input)
    {
        if (input.RequestedDate is not { } date || date == DateOnly.MinValue)
            throw WorkflowException.Invalid("requestedDate", "REQUIRED");
        row.RequestedDate = date;
        if (row.DocumentType == ContractChange.Cancellation)
        {
            var reason = input.Reason?.Trim();
            if (string.IsNullOrEmpty(reason) || reason.Length > 1000)
                throw WorkflowException.Invalid("reason", "BETWEEN_1_AND_1000");
            row.Reason = reason;
            return;
        }

        row.EndDate = input.EndDate;
        row.PaymentTerms = string.IsNullOrWhiteSpace(input.PaymentTerms) ? null : input.PaymentTerms.Trim();
        if (row.PaymentTerms?.Length > ContractInputValidator.MaxTerms)
            throw WorkflowException.Invalid("paymentTerms", "TOO_LONG");
        var suppliedServices = input.Services ?? [];
        if (suppliedServices.Count > 200) throw WorkflowException.Invalid("services", "TOO_MANY");
        var services = new List<ContractServiceChange>();
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var supplied in suppliedServices)
        {
            if (supplied is null) throw WorkflowException.Invalid("services", "INVALID_VALUE");
            var code = supplied.ServiceCode?.Trim().ToUpperInvariant() ?? "";
            var unit = supplied.Unit?.Trim() ?? "";
            var name = string.IsNullOrWhiteSpace(supplied.ServiceName) ? null : supplied.ServiceName.Trim();
            if (code.Length is < 1 or > 80 || unit.Length is < 1 or > 40 || code.Contains(':') ||
                name?.Length > 200 || supplied.AddsService && name is null ||
                !supplied.AddsService && supplied.UnitPrice is null ||
                supplied.UnitPrice is { } price && !PaymentCalculator.SupportsOperand(price))
                throw WorkflowException.Invalid("services", "INVALID_VALUE");
            var service = new ContractServiceChange(code, supplied.AddsService ? name : null, unit,
                supplied.UnitPrice, supplied.AddsService);
            if (!keys.Add(EffectiveContractTermsService.ServiceKey(service)))
                throw WorkflowException.Invalid("services", "DUPLICATE_SERVICE");
            services.Add(service);
        }
        if (row.EndDate is null && row.PaymentTerms is null && services.Count == 0)
            throw WorkflowException.Invalid("changes", "REQUIRED");
        row.ServicesJson = WorkflowJson.Serialize(services);
    }
}
