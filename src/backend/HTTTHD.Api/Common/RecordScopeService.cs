using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Common;

/// <summary>Which records an actor may see. Admin sees everything; others only what they own.</summary>
public sealed record RecordScope(Guid ActorId, bool ViewAll)
{
    public bool CanSee(Guid ownerAccountId) => ViewAll || ownerAccountId == ActorId;

    public IQueryable<Customer> Apply(IQueryable<Customer> customers) =>
        ViewAll ? customers : customers.Where(customer => customer.OwnerAccountId == ActorId);

    public IQueryable<Contract> Apply(IQueryable<Contract> contracts) =>
        ViewAll ? contracts : contracts.Where(contract => contract.OwnerAccountId == ActorId);
}

/// <summary>
/// Object-level scope for US-01/US-03 (CUS-BR-03). There is no assignment data yet, so "assigned" has no
/// effect; add it here when it exists. Scope is applied before search, count and paging.
/// </summary>
public sealed class RecordScopeService(AppDbContext db)
{
    private const string AdminRoleCode = "ADMIN";

    public async Task<RecordScope> GetAsync(Guid actorId, CancellationToken cancellationToken = default)
    {
        var viewAll = await db.UserAccounts.AsNoTracking().AnyAsync(account =>
            account.Id == actorId && (account.IsBootstrapAdmin || db.UserRoles.Any(userRole =>
                userRole.UserAccountId == account.Id &&
                db.Roles.Any(role => role.Id == userRole.RoleId && role.Code == AdminRoleCode))),
            cancellationToken);
        return new RecordScope(actorId, viewAll);
    }
}
