using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Common;

/// <summary>Which records an actor may see. Admin sees everything; others only what they own.</summary>
public sealed record RecordScope(Guid ActorId, bool ViewAll, IQueryable<Guid>? AssignedContractIds = null)
{
    public bool CanSee(Guid ownerAccountId) => ViewAll || ownerAccountId == ActorId;

    public IQueryable<Customer> Apply(IQueryable<Customer> customers) =>
        ViewAll ? customers : customers.Where(customer => customer.OwnerAccountId == ActorId);

    public IQueryable<Contract> Apply(IQueryable<Contract> contracts)
    {
        if (ViewAll) return contracts;
        if (AssignedContractIds is null) return contracts.Where(contract => contract.OwnerAccountId == ActorId);
        return contracts.Where(contract => contract.OwnerAccountId == ActorId || AssignedContractIds.Contains(contract.Id));
    }
}

/// <summary>
/// Object-level scope, applied before search, count and paging. Workflow assignment history grants
/// contract read access. Existing writes additionally require the document owner.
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
        var assigned = db.ApprovalInstances.Where(instance => instance.DocumentType == "Contract" &&
            instance.Steps.Any(step => step.Assignments.Any(assignment => assignment.AssigneeId == actorId)))
            .Select(instance => instance.DocumentId);
        return new RecordScope(actorId, viewAll, assigned);
    }
}
