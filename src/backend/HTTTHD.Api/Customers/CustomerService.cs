using System.Text.Json;
using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HTTTHD.Api.Customers;

/// <summary>
/// US-01 customer management. Every write changes the customer and writes its audit record in one
/// transaction; a failure leaves nothing behind. Rows are locked with SELECT ... FOR UPDATE so that two
/// concurrent updates, suspensions or reactivations are serialised and only one succeeds (CUS-AC-08).
/// Records outside the actor's scope behave exactly like missing records (NotFound, CUS-AC-05).
/// </summary>
public sealed class CustomerService(AppDbContext db, RecordScopeService scopes, CodeSequenceService sequences,
    TimeProvider clock)
{
    private const int MaxPageSize = 100;
    public const string CodePrefix = "KH";

    public async Task<CustomerListResult> ListAsync(Guid actorId, CustomerListQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        string? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            status = ParseStatus(query.Status);
            if (status is null)
                return new(null, new Dictionary<string, string> { ["status"] = "INVALID_VALUE" });
        }

        var scope = await scopes.GetAsync(actorId, cancellationToken);
        var customers = scope.Apply(db.Customers.AsNoTracking());
        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var pattern = "%" + EscapeLike(search) + "%";
            var taxPattern = "%" + EscapeLike(CustomerInputValidator.NormalizeTaxCode(search)) + "%";
            customers = customers.Where(customer => EF.Functions.ILike(customer.Code, pattern) ||
                EF.Functions.ILike(customer.Name, pattern) || EF.Functions.ILike(customer.TaxCode, taxPattern));
        }
        if (status is not null) customers = customers.Where(customer => customer.Status == status);

        var total = await customers.CountAsync(cancellationToken);
        var offset = ((long)page - 1) * pageSize;
        if (offset >= total) return new(new CustomerPage([], page, pageSize, total), null);
        var rows = await customers.OrderByDescending(customer => customer.CreatedAtUtc)
            .ThenByDescending(customer => customer.Code)
            .Skip((int)offset).Take(pageSize).ToListAsync(cancellationToken);
        var owners = await OwnerNamesAsync(rows.Select(row => row.OwnerAccountId), cancellationToken);
        return new(new CustomerPage(rows.Select(row => ToItem(row, owners)).ToList(), page, pageSize, total), null);
    }

    public async Task<CustomerResult> GetAsync(Guid actorId, Guid id, CancellationToken cancellationToken = default)
    {
        var scope = await scopes.GetAsync(actorId, cancellationToken);
        var customer = await scope.Apply(db.Customers.AsNoTracking())
            .SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (customer is null) return new(CustomerOutcome.NotFound);
        var owners = await OwnerNamesAsync([customer.OwnerAccountId], cancellationToken);
        return new(CustomerOutcome.Success, ToItem(customer, owners));
    }

    public async Task<CustomerResult> CreateAsync(Guid actorId, CustomerInput input,
        CancellationToken cancellationToken = default)
    {
        if (!CustomerInputValidator.TryNormalize(input, out var value, out var errors))
            return new(CustomerOutcome.InvalidInput, null, errors);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await db.Customers.AnyAsync(customer => customer.TaxCode == value.TaxCode, cancellationToken))
            return Duplicate();

        var now = clock.GetUtcNow();
        var customer = new Customer
        {
            Id = Guid.NewGuid(), Code = await sequences.NextAsync(CodePrefix, now, cancellationToken),
            Name = value.Name, TaxCode = value.TaxCode, Address = value.Address,
            Representative = value.Representative, ContactEmail = value.ContactEmail,
            ContactPhone = value.ContactPhone, Status = CustomerStatus.Active, OwnerAccountId = actorId,
            CreatedAtUtc = now, UpdatedAtUtc = now, Version = 1
        };
        db.Customers.Add(customer);
        db.AuditRecords.Add(NewAudit(actorId, customer.Id, "CUSTOMER_CREATE", now, null, Snapshot(customer), null));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // A concurrent request stored the same tax code first; this transaction (and its code) is discarded.
            db.ChangeTracker.Clear();
            return Duplicate();
        }

        var owners = await OwnerNamesAsync([actorId], cancellationToken);
        return new(CustomerOutcome.Success, ToItem(customer, owners));
    }

    public async Task<CustomerResult> UpdateAsync(Guid actorId, Guid id, int? version, CustomerInput input,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string>();
        CustomerInputValidator.TryNormalize(input, out var value, out var inputErrors);
        foreach (var (field, code) in inputErrors) errors[field] = code;
        if (version is null) errors["version"] = "REQUIRED";
        if (errors.Count > 0) return new(CustomerOutcome.InvalidInput, null, errors);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var (customer, rejected) = await LockOwnedAsync(actorId, id, cancellationToken);
        if (rejected is not null) return new(rejected.Value);
        if (customer!.Version != version) return new(CustomerOutcome.ConcurrentUpdate);

        if (await db.Customers.AnyAsync(row => row.TaxCode == value.TaxCode && row.Id != id, cancellationToken))
            return Duplicate();

        var before = Snapshot(customer);
        customer.Name = value.Name;
        customer.TaxCode = value.TaxCode;
        customer.Address = value.Address;
        customer.Representative = value.Representative;
        customer.ContactEmail = value.ContactEmail;
        customer.ContactPhone = value.ContactPhone;
        var after = Snapshot(customer);
        if (JsonSerializer.Serialize(before) != JsonSerializer.Serialize(after))
        {
            var now = clock.GetUtcNow();
            customer.UpdatedAtUtc = now;
            customer.Version++;
            db.AuditRecords.Add(NewAudit(actorId, customer.Id, "CUSTOMER_UPDATE", now, before, after, null));
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueViolation(exception))
            {
                db.ChangeTracker.Clear();
                return Duplicate();
            }
        }
        await transaction.CommitAsync(cancellationToken);
        var owners = await OwnerNamesAsync([customer.OwnerAccountId], cancellationToken);
        return new(CustomerOutcome.Success, ToItem(customer, owners));
    }

    public async Task<CustomerResult> SuspendAsync(Guid actorId, Guid id, string? reason,
        CancellationToken cancellationToken = default)
    {
        reason = reason?.Trim();
        if (reason is { Length: > CustomerInputValidator.MaxReason })
            return new(CustomerOutcome.InvalidInput, null, new Dictionary<string, string> { ["reason"] = "TOO_LONG" });
        return await ChangeStatusAsync(actorId, id, CustomerStatus.Active, CustomerStatus.Suspended,
            "CUSTOMER_SUSPEND", string.IsNullOrEmpty(reason) ? null : reason, cancellationToken);
    }

    public async Task<CustomerResult> ReactivateAsync(Guid actorId, Guid id, string? reason,
        CancellationToken cancellationToken = default)
    {
        reason = reason?.Trim();
        if (string.IsNullOrEmpty(reason))
            return new(CustomerOutcome.InvalidInput, null, new Dictionary<string, string> { ["reason"] = "REQUIRED" });
        if (reason.Length > CustomerInputValidator.MaxReason)
            return new(CustomerOutcome.InvalidInput, null, new Dictionary<string, string> { ["reason"] = "TOO_LONG" });
        return await ChangeStatusAsync(actorId, id, CustomerStatus.Suspended, CustomerStatus.Active,
            "CUSTOMER_REACTIVATE", reason, cancellationToken);
    }

    // Contracts of this customer are "on hold" exactly while it is Suspended (derived, nothing stored). The
    // per-contract audit events are written here, in the same transaction as the customer change:
    // CONTRACT_ON_HOLD on suspend, CONTRACT_RESUMED / CONTRACT_NOT_ELIGIBLE on reactivate. A contract's own
    // lifecycle status is never changed here (CUS-BR-04, CUS-BR-07).
    private async Task<CustomerResult> ChangeStatusAsync(Guid actorId, Guid id, string from, string to,
        string action, string? reason, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var (customer, rejected) = await LockOwnedAsync(actorId, id, cancellationToken);
        if (rejected is not null) return new(rejected.Value);
        if (customer!.Status != from) return new(CustomerOutcome.StateConflict);

        var now = clock.GetUtcNow();
        customer.Status = to;
        customer.UpdatedAtUtc = now;
        customer.Version++;
        db.AuditRecords.Add(NewAudit(actorId, customer.Id, action, now, new { status = from }, new { status = to }, reason));
        await AddContractEventsAsync(actorId, customer.Id, to == CustomerStatus.Suspended, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var owners = await OwnerNamesAsync([customer.OwnerAccountId], cancellationToken);
        return new(CustomerOutcome.Success, ToItem(customer, owners));
    }

    private async Task AddContractEventsAsync(Guid actorId, Guid customerId, bool suspending, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var contracts = await db.Contracts.Where(contract => contract.CustomerId == customerId).ToListAsync(cancellationToken);
        var today = EffectiveContractTermsService.BusinessDate(now);
        var approved = suspending ? [] : await db.ContractChanges.AsNoTracking()
            .Where(change => change.Status == ContractStatus.Approved && change.EffectiveDate != null &&
                db.Contracts.Any(contract => contract.Id == change.ContractId && contract.CustomerId == customerId))
            .ToListAsync(cancellationToken);
        var changes = approved.ToLookup(change => change.ContractId);
        foreach (var contract in contracts)
        {
            string action;
            string? reason = null;
            if (suspending)
            {
                if (ContractStatus.IsTerminal(contract.Status)) continue; // not in use, nothing to hold
                action = "CONTRACT_ON_HOLD";
            }
            else if (ContractStatus.IsTerminal(contract.Status))
            {
                action = "CONTRACT_NOT_ELIGIBLE";
                reason = "CONTRACT_" + contract.Status.ToUpperInvariant();
            }
            else if (EffectiveContractTermsService.Resolve(contract, changes[contract.Id].ToList(), today).EffectiveTo < today)
            {
                action = "CONTRACT_NOT_ELIGIBLE";
                reason = "CONTRACT_PAST_END_DATE";
            }
            else
            {
                action = "CONTRACT_RESUMED";
                // A contract that never activated while held starts no earlier than reactivation.
                if (contract.Status == ContractStatus.Approved && EffectiveContractTermsService.Start(contract) < today)
                {
                    contract.EffectiveStartDate = today;
                    contract.UpdatedAtUtc = now;
                    contract.Version++;
                }
            }

            db.AuditRecords.Add(new AuditRecord
            {
                Id = Guid.NewGuid(), ActorAccountId = actorId, TargetType = "Contract", TargetId = contract.Id,
                Action = action, OccurredAtUtc = now, Reason = reason,
                BeforeJson = JsonSerializer.Serialize(new { contractStatus = contract.Status, onHold = !suspending }),
                AfterJson = JsonSerializer.Serialize(new { contractStatus = contract.Status, onHold = suspending })
            });
        }
    }

    // Locks the row, then applies scope (NotFound) and ownership (Forbidden) on the locked state.
    private async Task<(Customer? Customer, CustomerOutcome? Rejected)> LockOwnedAsync(Guid actorId, Guid id,
        CancellationToken cancellationToken)
    {
        var customer = await db.Customers
            .FromSqlInterpolated($"SELECT * FROM \"Customers\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (customer is null) return (null, CustomerOutcome.NotFound);
        var scope = await scopes.GetAsync(actorId, cancellationToken);
        if (!scope.CanSee(customer.OwnerAccountId)) return (null, CustomerOutcome.NotFound);
        if (customer.OwnerAccountId != actorId) return (null, CustomerOutcome.Forbidden);
        return (customer, null);
    }

    private static CustomerResult Duplicate() => new(CustomerOutcome.Duplicate, null,
        new Dictionary<string, string> { ["taxCode"] = "DUPLICATE" });

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static string? ParseStatus(string raw) => raw.Trim().ToLowerInvariant() switch
    {
        "active" => CustomerStatus.Active,
        "suspended" => CustomerStatus.Suspended,
        _ => null
    };

    private sealed record OwnerName(string UserName, string FullName);

    private async Task<Dictionary<Guid, OwnerName>> OwnerNamesAsync(IEnumerable<Guid> ids,
        CancellationToken cancellationToken)
    {
        var distinct = ids.Distinct().ToList();
        return await db.UserAccounts.AsNoTracking().Where(account => distinct.Contains(account.Id))
            .ToDictionaryAsync(account => account.Id, account => new OwnerName(account.UserName, account.FullName), cancellationToken);
    }

    private static object Snapshot(Customer customer) => new
    {
        code = customer.Code, name = customer.Name, taxCode = customer.TaxCode, address = customer.Address,
        representative = customer.Representative, contactEmail = customer.ContactEmail,
        contactPhone = customer.ContactPhone, status = customer.Status
    };

    private static AuditRecord NewAudit(Guid actorId, Guid customerId, string action, DateTimeOffset now,
        object? before, object? after, string? reason) => new()
    {
        Id = Guid.NewGuid(), ActorAccountId = actorId, TargetType = "Customer", TargetId = customerId,
        Action = action, OccurredAtUtc = now,
        BeforeJson = before is null ? null : JsonSerializer.Serialize(before),
        AfterJson = after is null ? null : JsonSerializer.Serialize(after), Reason = reason
    };

    private static CustomerItem ToItem(Customer customer, IReadOnlyDictionary<Guid, OwnerName> owners) => new(
        customer.Id, customer.Code, customer.Name, customer.TaxCode, customer.Address, customer.Representative,
        customer.ContactEmail, customer.ContactPhone, customer.Status, customer.OwnerAccountId,
        owners.TryGetValue(customer.OwnerAccountId, out var owner) ? owner.UserName : null,
        customer.CreatedAtUtc, customer.UpdatedAtUtc, customer.Version, owner?.FullName);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
