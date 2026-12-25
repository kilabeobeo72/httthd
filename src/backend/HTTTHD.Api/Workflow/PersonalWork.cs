using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Authorization;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Workflow;

// Approvals stay in WorkflowService.InboxAsync so role membership and the current step
// remain authoritative. These are the other records the signed-in person can act on.
internal static class PersonalWork
{
    internal sealed record Item(Guid Id, string Type, string Code, string Subject, string Action,
        DateTimeOffset Updated, DateOnly? Start = null, DateOnly? End = null);

    internal static async Task<IResult> ListAsync(HttpContext http, AppDbContext db, IPermissionService permissions,
        CancellationToken ct)
    {
        var actor = http.GetActor().AccountId;
        var rights = await permissions.GetEffectivePermissionsAsync(actor, ct);
        bool Can(string code) => rights.Contains(code);
        var items = new List<Item>();
        var contracts = from c in db.Contracts
                        join customer in db.Customers on c.CustomerId equals customer.Id
                        where customer.Status == CustomerStatus.Active
                        select new { Contract = c, customer.Name };
        var owned = contracts.Where(x => x.Contract.OwnerAccountId == actor);
        string[] editable = [ContractStatus.Draft, ContractStatus.RevisionRequested];
        if (Can("CONTRACT_VIEW"))
        {
            var submit = Can("CONTRACT_SUBMIT");
            if (submit || Can("CONTRACT_UPDATE"))
                items.AddRange(await owned.Where(x => editable.Contains(x.Contract.Status))
                    .Select(x => new Item(x.Contract.Id, "Contract", x.Contract.Code, x.Name,
                        x.Contract.Status == "RevisionRequested" ? "Revise" : submit ? "Submit" : "Complete",
                        x.Contract.UpdatedAtUtc, null, null)).ToListAsync(ct));
            if (Can("CONTRACT_CREATE"))
                items.AddRange(await owned.Where(x => x.Contract.Status == ContractStatus.Rejected &&
                        !db.Contracts.Any(other => other.RevisedFromId == x.Contract.Id))
                    .Select(x => new Item(x.Contract.Id, "Contract", x.Contract.Code, x.Name, "Recreate",
                        x.Contract.UpdatedAtUtc, null, null)).ToListAsync(ct));
            var annex = Can("ANNEX_CREATE");
            var cancel = Can("CONTRACT_CANCEL");
            if (annex || cancel)
                items.AddRange(await (from change in db.ContractChanges
                    join c in owned on change.ContractId equals c.Contract.Id
                    where change.OwnerAccountId == actor && editable.Contains(change.Status) &&
                        ((annex && change.DocumentType == ContractChange.Addendum) ||
                         (cancel && change.DocumentType == ContractChange.Cancellation))
                    select new Item(change.Id, change.DocumentType, change.Code, c.Contract.Code,
                        change.Status == "RevisionRequested" ? "Revise" : "Submit", change.UpdatedAtUtc, null, null))
                    .ToListAsync(ct));
        }
        if (Can("PRICELIST_VIEW") && (Can("PRICELIST_SUBMIT") || Can("PRICELIST_UPDATE")))
        {
            var submit = Can("PRICELIST_SUBMIT");
            items.AddRange(await db.PriceLists.Where(x => x.OwnerAccountId == actor && editable.Contains(x.Status))
                .Select(x => new Item(x.Id, "PriceList", x.Code, x.ServiceName,
                    x.Status == "RevisionRequested" ? "Revise" : submit ? "Submit" : "Complete",
                    x.UpdatedAtUtc, x.EffectiveFrom, x.EffectiveTo)).ToListAsync(ct));
        }
        if (Can("PAYMENT_VIEW"))
        {
            if (Can("PAYMENT_CREATE") && Can("CONTRACT_VIEW"))
                items.AddRange(await owned.Where(c => c.Contract.Status == ContractStatus.Active &&
                        db.VolumeEntries.Any(v => v.ContractId == c.Contract.Id && v.ReservedPaymentId == null &&
                            (v.Status == "Confirmed" || v.Status == "Locked")))
                    .Select(c => new Item(c.Contract.Id, "PaymentInput", c.Contract.Code, c.Name, "Bill",
                        c.Contract.UpdatedAtUtc, null, null)).ToListAsync(ct));
            var submit = Can("PAYMENT_SUBMIT");
            var update = Can("PAYMENT_UPDATE");
            var payments = from p in db.PaymentStatements
                           join c in owned on p.ContractId equals c.Contract.Id
                           where p.OwnerAccountId == actor
                           select new { Payment = p, c.Name };
            if (submit || update)
                items.AddRange(await payments.Where(x => editable.Contains(x.Payment.Status) &&
                        x.Payment.SigningStatus == "NotRequested" &&
                        (update || x.Payment.ReconciledVersion == x.Payment.Version))
                    .Select(x => new Item(x.Payment.Id, x.Payment.Kind == "Adjustment" ? "PaymentAdjustment" : "PaymentStatement",
                        x.Payment.Code, x.Name, x.Payment.ReconciledVersion == x.Payment.Version ?
                            (submit ? "Submit" : "Complete") : x.Payment.Status == "RevisionRequested" ? "Revise" : "Reconcile",
                        x.Payment.UpdatedAtUtc, x.Payment.PeriodStart, x.Payment.PeriodEnd)).ToListAsync(ct));
            if (submit || Can("PAYMENT_ADJUST"))
                items.AddRange(await (from request in db.PaymentCancellationRequests
                    join p in payments on request.OriginalPaymentId equals p.Payment.Id
                    where request.OwnerAccountId == actor && editable.Contains(request.Status)
                    select new Item(request.Id, "PaymentCancellation", request.Code, p.Payment.Code,
                        request.Status == "RevisionRequested" ? "Revise" : submit ? "Submit" : "Complete",
                        request.UpdatedAtUtc, null, null)).ToListAsync(ct));
        }
        if (Can("VOLUME_VIEW"))
        {
            var assigned = contracts.Where(c => c.Contract.Status == ContractStatus.Active &&
                db.VolumeAssignments.Any(a => a.ContractId == c.Contract.Id && a.AccountId == actor));
            var input = Can("VOLUME_INPUT");
            var confirm = Can("VOLUME_CONFIRM_SUBMIT");
            var canLock = Can("VOLUME_LOCK");
            if (input)
                items.AddRange(await assigned.Select(x => new Item(x.Contract.Id, "VolumeInput", x.Contract.Code,
                    x.Name, "Input", x.Contract.UpdatedAtUtc, null, null)).ToListAsync(ct));
            items.AddRange(await (from v in db.VolumeEntries
                join c in assigned on v.ContractId equals c.Contract.Id
                where v.ReservedPaymentId == null &&
                    ((v.Status == "Draft" && (input || confirm)) || (v.Status == "Confirmed" && canLock))
                select new Item(v.Id, "Volume", v.Code, v.ServiceName + " · " + c.Contract.Code,
                    v.Status == "Confirmed" ? "Lock" : confirm ? "Confirm" : "Complete",
                    v.UpdatedAtUtc, v.PeriodStart, v.PeriodEnd)).ToListAsync(ct));
        }
        return Results.Ok(items.OrderByDescending(x => x.Action == "Revise").ThenBy(x => x.Updated).ThenBy(x => x.Id));
    }
}
