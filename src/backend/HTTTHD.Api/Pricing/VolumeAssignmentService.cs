using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Pricing;

public sealed record PricingOption(Guid Id, string Code, string Name);
public sealed record AssignmentChange(Guid AccountId, bool Assigned);

public sealed class VolumeAssignmentService(AppDbContext db, AuditWriter audit)
{
    public async Task<List<PricingOption>> OptionsAsync(Guid actor, string kind, string? search, CancellationToken ct)
    {
        var text = search?.Trim().ToLowerInvariant() ?? "";
        if (kind == "customer")
            return await db.Customers.AsNoTracking()
                .Where(x => x.OwnerAccountId == actor && x.Status == CustomerStatus.Active &&
                    (x.Name.ToLower().Contains(text) || x.Code.ToLower().Contains(text)))
                .OrderBy(x => x.Code).Take(50).Select(x => new PricingOption(x.Id, x.Code, x.Name)).ToListAsync(ct);

        var contracts = db.Contracts.AsNoTracking();
        contracts = kind == "volume"
            ? contracts.Where(x => x.Status == ContractStatus.Active &&
                db.VolumeAssignments.Any(a => a.ContractId == x.Id && a.AccountId == actor))
            : contracts.Where(x => x.OwnerAccountId == actor && x.Status != ContractStatus.Cancelled &&
                x.Status != ContractStatus.Expired && x.Status != ContractStatus.Rejected);
        return await (from c in contracts
                      join customer in db.Customers on c.CustomerId equals customer.Id
                      where customer.Status == CustomerStatus.Active &&
                          (c.Code.ToLower().Contains(text) || customer.Name.ToLower().Contains(text))
                      orderby c.Code descending
                      select new PricingOption(c.Id, c.Code, customer.Name)).Take(50).ToListAsync(ct);
    }

    private IQueryable<Guid> Operators() =>
        from account in db.UserAccounts
        join membership in db.UserRoles on account.Id equals membership.UserAccountId
        join role in db.Roles on membership.RoleId equals role.Id
        join grant in db.RolePermissions on membership.RoleId equals grant.RoleId
        join permission in db.Permissions on grant.PermissionId equals permission.Id
        where !account.IsLocked && role.Code == "OPERATIONS" && permission.Code == "VOLUME_INPUT"
        select account.Id;

    public async Task<object> GetAsync(Guid actor, Guid contractId, CancellationToken ct)
    {
        if (!await db.Contracts.AnyAsync(c => c.Id == contractId && c.OwnerAccountId == actor, ct))
            throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        var assigned = db.VolumeAssignments.Where(x => x.ContractId == contractId).Select(x => x.AccountId);
        var eligible = Operators();
        return await db.UserAccounts.Where(x => eligible.Contains(x.Id) || assigned.Contains(x.Id))
            .OrderBy(x => x.FullName).Select(x => new { x.Id, x.FullName, x.UserName, assigned = assigned.Contains(x.Id) })
            .ToListAsync(ct);
    }

    public async Task<object> ChangeAsync(Guid actor, Guid contractId, AssignmentChange input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var (contract, active) = await ContractLifecycleService.LockAsync(db, contractId, ct);
        if (contract.OwnerAccountId != actor) throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        if (input.Assigned && (!active || contract.Status != ContractStatus.Active))
            throw WorkflowException.Conflict("CONTRACT_NOT_ACTIVE");
        if (input.Assigned && !await Operators().ContainsAsync(input.AccountId, ct))
            throw WorkflowException.Invalid("accountId", "INVALID_OPERATOR");
        var existing = await db.VolumeAssignments.SingleOrDefaultAsync(x =>
            x.ContractId == contractId && x.AccountId == input.AccountId, ct);
        if ((existing != null) != input.Assigned)
        {
            if (input.Assigned)
                db.VolumeAssignments.Add(new() { ContractId = contractId, AccountId = input.AccountId });
            else db.VolumeAssignments.Remove(existing!);
            await audit.WriteAsync(actor, input.Assigned ? "VOLUME_ASSIGN" : "VOLUME_UNASSIGN",
                "Contract", contractId, new { input.AccountId, assigned = !input.Assigned }, input, null, ct,
                "Contract", contractId);
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return await GetAsync(actor, contractId, ct);
    }
}
