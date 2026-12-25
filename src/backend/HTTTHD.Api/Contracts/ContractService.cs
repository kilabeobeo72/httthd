// Gói A, mục 4: một bản nháp có mã riêng cho mỗi bản bị từ chối, giữ liên kết và PDF lịch sử.
using System.Text.Json;
using HTTTHD.Api.Common;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Contracts;

/// <summary>
/// US-03 draft contracts. A contract is "on hold" exactly while its customer is Suspended; nothing is stored
/// for that, so the two can never disagree (CTR-BR-01). Every write locks the customer row first (FOR SHARE)
/// and the contract row second (FOR UPDATE) — the same order every other path uses — so a concurrent
/// customer suspension is either fully before or fully after a contract write, never in the middle.
/// Records outside the actor's scope behave exactly like missing records.
/// </summary>
public sealed class ContractService(AppDbContext db, RecordScopeService scopes, CodeSequenceService sequences,
    TimeProvider clock)
{
    private const int MaxPageSize = 100;
    public const string CodePrefix = "HD";

    public async Task<IReadOnlyList<CurrencyItem>> ListCurrenciesAsync(CancellationToken cancellationToken = default) =>
        await db.Currencies.AsNoTracking().Where(currency => currency.IsActive).OrderBy(currency => currency.Code)
            .Select(currency => new CurrencyItem(currency.Code, currency.Name)).ToListAsync(cancellationToken);

    public async Task<ContractListResult> ListAsync(Guid actorId, ContractListQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        string? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            status = ContractStatus.All.FirstOrDefault(known =>
                string.Equals(known, query.Status.Trim(), StringComparison.OrdinalIgnoreCase));
            if (status is null)
                return new(null, new Dictionary<string, string> { ["status"] = "INVALID_VALUE" });
        }

        var scope = await scopes.GetAsync(actorId, cancellationToken);
        var contracts = scope.Apply(db.Contracts.AsNoTracking());
        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var pattern = "%" + EscapeLike(search) + "%";
            contracts = contracts.Where(contract => EF.Functions.ILike(contract.Code, pattern));
        }
        if (query.CustomerId is { } customerId) contracts = contracts.Where(contract => contract.CustomerId == customerId);
        if (status is not null) contracts = contracts.Where(contract => contract.Status == status);

        var total = await contracts.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset >= total) return new(new ContractPage([], page, pageSize, total), null);
        var rows = await contracts.OrderByDescending(contract => contract.CreatedAtUtc)
            .ThenByDescending(contract => contract.Code)
            .Skip((int)offset).Take(pageSize).ToListAsync(cancellationToken);
        var items = await ToItemsAsync(rows, cancellationToken);
        return new(new ContractPage(items, page, pageSize, total), null);
    }

    public async Task<ContractResult> GetAsync(Guid actorId, Guid id, CancellationToken cancellationToken = default)
    {
        var scope = await scopes.GetAsync(actorId, cancellationToken);
        var contract = await scope.Apply(db.Contracts.AsNoTracking())
            .SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (contract is null) return new(ContractOutcome.NotFound);
        return new(ContractOutcome.Success, await DetailAsync(contract, scope, cancellationToken));
    }

    public async Task<ContractItem> ReviseRejectedAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(actor, ct);
        var visible = await scope.Apply(db.Contracts.AsNoTracking()).SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        if (visible.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var (source, active) = await ContractLifecycleService.LockAsync(db, id, ct);
        var existing = await db.Contracts.AsNoTracking().SingleOrDefaultAsync(row => row.RevisedFromId == id, ct);
        if (existing is not null) return await DetailAsync(existing, scope, ct);
        if (!active) throw WorkflowException.Conflict("CUSTOMER_SUSPENDED");
        if (source.Status != ContractStatus.Rejected) throw WorkflowException.Conflict("CONTRACT_REVISION_REQUIRES_REJECTED");
        var now = clock.GetUtcNow();
        var draft = new Contract
        {
            Id = Guid.NewGuid(), Code = await sequences.NextAsync(CodePrefix, now, ct), RevisedFromId = source.Id,
            CustomerId = source.CustomerId, StartDate = source.StartDate, EndDate = source.EndDate, Value = source.Value,
            CurrencyCode = source.CurrencyCode, PaymentTerms = source.PaymentTerms, ServiceTerms = source.ServiceTerms,
            PaymentPeriods = source.PaymentPeriods, OwnerAccountId = actor, CreatedAtUtc = now, UpdatedAtUtc = now, Version = 1
        };
        db.Contracts.Add(draft);
        var originals = await db.ContractAttachments.AsNoTracking()
            .Where(file => file.ContractId == id && file.RemovedAtUtc == null).ToListAsync(ct);
        db.ContractAttachments.AddRange(originals.Select(file => new ContractAttachment
        {
            Id = Guid.NewGuid(), ContractId = draft.Id, FileName = file.FileName, ContentType = file.ContentType,
            SizeBytes = file.SizeBytes, StorageKey = file.StorageKey, UploadedAtUtc = now, UploadedByAccountId = actor
        }));
        await new AuditWriter(db, clock).WriteAsync(actor, "CONTRACT_REVISION_CREATED", "Contract", draft.Id,
            new { source.Id, source.Code, source.Status }, new { draft.Id, draft.Code, draft.Status, draft.RevisedFromId },
            null, ct, "Contract", draft.Id);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await DetailAsync(draft, scope, ct);
    }

    public async Task<ContractResult> CreateAsync(Guid actorId, ContractInput input,
        CancellationToken cancellationToken = default)
    {
        ContractInputValidator.TryNormalize(input, requireCustomer: true, out var value, out var errors);
        await CheckCurrencyAsync(value.CurrencyCode, errors, cancellationToken);
        if (errors.Count > 0) return new(ContractOutcome.InvalidInput, null, errors);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var customer = await LockCustomerSharedAsync(input.CustomerId!.Value, cancellationToken);
        var scope = await scopes.GetAsync(actorId, cancellationToken);
        if (customer is null || !scope.CanSee(customer.OwnerAccountId) || customer.OwnerAccountId != actorId)
            return Invalid("customerId", "NOT_FOUND");
        if (customer.Status != CustomerStatus.Active) return Invalid("customerId", "CUSTOMER_SUSPENDED");

        var now = clock.GetUtcNow();
        var contract = new Contract
        {
            Id = Guid.NewGuid(), Code = await sequences.NextAsync(CodePrefix, now, cancellationToken),
            CustomerId = customer.Id, StartDate = value.StartDate, EndDate = value.EndDate, Value = value.Value,
            CurrencyCode = value.CurrencyCode, PaymentTerms = value.PaymentTerms, ServiceTerms = value.ServiceTerms,
            PaymentPeriods = value.PaymentPeriods, Status = ContractStatus.Draft, OwnerAccountId = actorId,
            CreatedAtUtc = now, UpdatedAtUtc = now, Version = 1
        };
        db.Contracts.Add(contract);
        db.AuditRecords.Add(NewAudit(actorId, contract.Id, "CONTRACT_CREATE", now, null, Snapshot(contract), null));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(ContractOutcome.Success, (await ToItemsAsync([contract], cancellationToken)).Single());
    }

    public async Task<ContractResult> UpdateAsync(Guid actorId, Guid id, int? version, ContractInput input,
        CancellationToken cancellationToken = default)
    {
        ContractInputValidator.TryNormalize(input, requireCustomer: false, out var value, out var errors);
        if (version is null) errors["version"] = "REQUIRED";
        await CheckCurrencyAsync(value.CurrencyCode, errors, cancellationToken);
        if (errors.Count > 0) return new(ContractOutcome.InvalidInput, null, errors);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var scope = await scopes.GetAsync(actorId, cancellationToken);
        var known = await scope.Apply(db.Contracts.AsNoTracking()).SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (known is null) return new(ContractOutcome.NotFound);
        if (known.OwnerAccountId != actorId) return new(ContractOutcome.Forbidden);
        if (input.CustomerId is { } requested && requested != known.CustomerId)
            return Invalid("customerId", "IMMUTABLE");

        var customer = await LockCustomerSharedAsync(known.CustomerId, cancellationToken);
        var contract = await db.Contracts
            .FromSqlInterpolated($"SELECT * FROM \"Contracts\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleAsync(cancellationToken);
        if (customer!.Status != CustomerStatus.Active) return new(ContractOutcome.CustomerSuspended);
        if (!ContractStatus.IsEditable(contract.Status)) return new(ContractOutcome.NotEditable);
        if (contract.Version != version) return new(ContractOutcome.ConcurrentUpdate);

        var before = Snapshot(contract);
        contract.StartDate = value.StartDate;
        contract.EndDate = value.EndDate;
        contract.Value = value.Value;
        contract.CurrencyCode = value.CurrencyCode;
        contract.PaymentTerms = value.PaymentTerms;
        contract.ServiceTerms = value.ServiceTerms;
        contract.PaymentPeriods = value.PaymentPeriods;
        var after = Snapshot(contract);
        if (JsonSerializer.Serialize(before) != JsonSerializer.Serialize(after))
        {
            var now = clock.GetUtcNow();
            contract.UpdatedAtUtc = now;
            contract.Version++;
            // Keep past submission files, but never present an outdated printout as the current agreement.
            await db.ContractAttachments.Where(f => f.ContractId == id && f.PaperVersion != null && f.RemovedAtUtc == null)
                .ExecuteUpdateAsync(set => set.SetProperty(f => f.RemovedAtUtc, now)
                    .SetProperty(f => f.RemovedByAccountId, actorId), cancellationToken);
            db.AuditRecords.Add(NewAudit(actorId, contract.Id, "CONTRACT_UPDATE", now, before, after, null));
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return new(ContractOutcome.Success, (await ToItemsAsync([contract], cancellationToken)).Single());
    }

    // Shared lock: many contract writes may run together, but a customer suspension (FOR UPDATE) waits for them.
    private Task<Customer?> LockCustomerSharedAsync(Guid customerId, CancellationToken cancellationToken) =>
        db.Customers.FromSqlInterpolated($"SELECT * FROM \"Customers\" WHERE \"Id\" = {customerId} FOR SHARE")
            .AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    private async Task CheckCurrencyAsync(string code, Dictionary<string, string> errors,
        CancellationToken cancellationToken)
    {
        if (code.Length == 0 || errors.ContainsKey("currencyCode")) return;
        if (!await db.Currencies.AnyAsync(currency => currency.Code == code && currency.IsActive, cancellationToken))
            errors["currencyCode"] = "UNSUPPORTED";
    }

    private static ContractResult Invalid(string field, string code) =>
        new(ContractOutcome.InvalidInput, null, new Dictionary<string, string> { [field] = code });

    private async Task<ContractItem> DetailAsync(Contract contract, RecordScope scope, CancellationToken ct)
    {
        var item = (await ToItemsAsync([contract], ct)).Single();
        var related = await scope.Apply(db.Contracts.AsNoTracking())
            .Where(row => row.RevisedFromId == contract.Id || row.Id == contract.RevisedFromId)
            .Select(row => new { row.Id, row.Code, row.RevisedFromId }).ToListAsync(ct);
        var source = related.SingleOrDefault(row => row.Id == contract.RevisedFromId);
        var revision = related.SingleOrDefault(row => row.RevisedFromId == contract.Id);
        var service = new EffectiveContractTermsService(db);
        var terms = EffectiveContractTermsService.Resolve(contract, await service.ApprovedAsync(contract.Id, ct),
            EffectiveContractTermsService.BusinessDate(clock.GetUtcNow()));
        var hasTerm = contract.Status is ContractStatus.Approved or ContractStatus.Active or ContractStatus.Expired or ContractStatus.Cancelled;
        return item with
        {
            RevisedFrom = source is null ? null : new(source.Id, source.Code),
            RevisedBy = revision is null ? null : new(revision.Id, revision.Code),
            EffectiveFrom = hasTerm ? terms.EffectiveFrom : null,
            EffectiveTo = hasTerm ? terms.EffectiveTo : null,
            EffectivePaymentTerms = contract.Status == ContractStatus.Active && !item.OnHold && terms.IsEffective
                ? terms.PaymentTerms : null
        };
    }

    private async Task<List<ContractItem>> ToItemsAsync(IReadOnlyList<Contract> contracts,
        CancellationToken cancellationToken)
    {
        var customerIds = contracts.Select(contract => contract.CustomerId).Distinct().ToList();
        var customers = await db.Customers.AsNoTracking().Where(customer => customerIds.Contains(customer.Id))
            .Select(customer => new { customer.Id, customer.Code, customer.Name, customer.Status })
            .ToDictionaryAsync(customer => customer.Id, cancellationToken);
        var ownerIds = contracts.Select(contract => contract.OwnerAccountId).Distinct().ToList();
        var owners = await db.UserAccounts.AsNoTracking().Where(account => ownerIds.Contains(account.Id))
            .ToDictionaryAsync(account => account.Id, account => new { account.UserName, account.FullName }, cancellationToken);
        return contracts.Select(contract =>
        {
            var customer = customers[contract.CustomerId];
            return new ContractItem(contract.Id, contract.Code, contract.CustomerId, customer.Code, customer.Name,
                contract.StartDate, contract.EndDate, contract.Value, contract.CurrencyCode, contract.PaymentTerms,
                contract.ServiceTerms, contract.PaymentPeriods, contract.Status,
                customer.Status == CustomerStatus.Suspended && !ContractStatus.IsTerminal(contract.Status),
                contract.OwnerAccountId, owners.TryGetValue(contract.OwnerAccountId, out var owner) ? owner.UserName : null,
                contract.CreatedAtUtc, contract.UpdatedAtUtc, contract.Version) { OwnerFullName = owner?.FullName };
        }).ToList();
    }

    private static object Snapshot(Contract contract) => new
    {
        customerId = contract.CustomerId, startDate = contract.StartDate, endDate = contract.EndDate,
        value = contract.Value, currencyCode = contract.CurrencyCode, paymentTerms = contract.PaymentTerms,
        serviceTerms = contract.ServiceTerms, paymentPeriods = contract.PaymentPeriods, status = contract.Status
    };

    private static AuditRecord NewAudit(Guid actorId, Guid contractId, string action, DateTimeOffset now,
        object? before, object? after, string? reason) => new()
    {
        Id = Guid.NewGuid(), ActorAccountId = actorId, TargetType = "Contract", TargetId = contractId,
        Action = action, OccurredAtUtc = now,
        BeforeJson = before is null ? null : JsonSerializer.Serialize(before),
        AfterJson = after is null ? null : JsonSerializer.Serialize(after), Reason = reason
    };

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
