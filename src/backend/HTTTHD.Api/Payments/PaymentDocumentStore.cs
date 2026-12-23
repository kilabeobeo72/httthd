using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Payments;

public sealed class PaymentDocumentStore(AppDbContext db, RecordScopeService scopes, IPermissionService permissions)
{
    public async Task RequireAsync(Guid actor, string permission, CancellationToken ct)
    {
        if (!await db.UserAccounts.AsNoTracking().AnyAsync(row => row.Id == actor && !row.IsLocked && !row.RequiresPasswordChange, ct) ||
            !await permissions.HasPermissionAsync(actor, permission, ct)) throw new WorkflowException(403, "FORBIDDEN");
    }

    public async Task<IQueryable<PaymentStatement>> ScopeAsync(Guid actor, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(actor, ct);
        var rows = db.PaymentStatements.AsQueryable();
        if (scope.ViewAll) return rows;
        return rows.Where(row => row.OwnerAccountId == actor || db.ApprovalInstances.Any(instance =>
            instance.DocumentId == row.Id && (instance.DocumentType == "PaymentStatement" || instance.DocumentType == "PaymentAdjustment") &&
            instance.Steps.Any(step => step.Assignments.Any(assignment => assignment.AssigneeId == actor))) ||
            db.PaymentCancellationRequests.Any(request => request.OriginalPaymentId == row.Id && db.ApprovalInstances.Any(instance =>
                instance.DocumentType == "PaymentCancellation" && instance.DocumentId == request.Id &&
                instance.Steps.Any(step => step.Assignments.Any(assignment => assignment.AssigneeId == actor)))));
    }

    public async Task<PaymentStatement> VisibleAsync(Guid actor, Guid id, CancellationToken ct)
    {
        await RequireAsync(actor, "PAYMENT_VIEW", ct);
        return await (await ScopeAsync(actor, ct)).AsNoTracking().Include(row => row.Lines)
            .SingleOrDefaultAsync(row => row.Id == id, ct) ?? throw new WorkflowException(404, "PAYMENT_NOT_FOUND");
    }

    public async Task<Contract> RequireContractOwnerAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var scope = await scopes.GetAsync(actor, ct);
        var contract = await scope.Apply(db.Contracts.AsNoTracking()).SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        if (contract.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
        return contract;
    }

    public async Task<Contract> LockContractAsync(Guid id, CancellationToken ct)
    {
        var known = await db.Contracts.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "CONTRACT_NOT_FOUND");
        var customer = await db.Customers.FromSqlInterpolated(
            $"SELECT * FROM \"Customers\" WHERE \"Id\" = {known.CustomerId} FOR SHARE").AsNoTracking().SingleAsync(ct);
        var contract = await db.Contracts.FromSqlInterpolated(
            $"SELECT * FROM \"Contracts\" WHERE \"Id\" = {id} FOR UPDATE").AsNoTracking().SingleAsync(ct);
        if (customer.Status != CustomerStatus.Active) throw WorkflowException.Conflict("CUSTOMER_SUSPENDED");
        return contract;
    }

    public async Task<PaymentStatement> LockAsync(Guid id, CancellationToken ct)
    {
        var known = await db.PaymentStatements.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "PAYMENT_NOT_FOUND");
        await LockContractAsync(known.ContractId, ct);
        if (known.OriginalId is { } originalId) await LockPaymentRowAsync(originalId, ct);
        await LockPaymentRowAsync(id, ct);
        return await db.PaymentStatements.Include(row => row.Lines).SingleAsync(row => row.Id == id, ct);
    }

    public Task<PaymentStatement> LockPaymentRowAsync(Guid id, CancellationToken ct) =>
        db.PaymentStatements.FromSqlInterpolated($"SELECT * FROM \"PaymentStatements\" WHERE \"Id\" = {id} FOR UPDATE").SingleAsync(ct);

    public async Task<PaymentCancellationRequest> VisibleCancellationAsync(Guid actor, Guid id, CancellationToken ct)
    {
        await RequireAsync(actor, "PAYMENT_VIEW", ct);
        var row = await db.PaymentCancellationRequests.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new WorkflowException(404, "PAYMENT_CANCELLATION_NOT_FOUND");
        var scope = await scopes.GetAsync(actor, ct);
        var parentVisible = await (await ScopeAsync(actor, ct)).AnyAsync(item => item.Id == row.OriginalPaymentId, ct);
        var assigned = await db.ApprovalInstances.AnyAsync(instance => instance.DocumentType == "PaymentCancellation" &&
            instance.DocumentId == id && instance.Steps.Any(step => step.Assignments.Any(assignment => assignment.AssigneeId == actor)), ct);
        if (!scope.ViewAll && row.OwnerAccountId != actor && !parentVisible && !assigned)
            throw new WorkflowException(404, "PAYMENT_CANCELLATION_NOT_FOUND");
        return row;
    }

    public async Task<PaymentCancellationRequest> LockCancellationAsync(Guid id, CancellationToken ct)
    {
        var known = await db.PaymentCancellationRequests.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "PAYMENT_CANCELLATION_NOT_FOUND");
        await LockAsync(known.OriginalPaymentId, ct);
        return await db.PaymentCancellationRequests.FromSqlInterpolated(
            $"SELECT * FROM \"PaymentCancellationRequests\" WHERE \"Id\" = {id} FOR UPDATE").SingleAsync(ct);
    }

    public async Task<PaymentItem> ToItemAsync(PaymentStatement row, CancellationToken ct)
    {
        var contract = await db.Contracts.AsNoTracking().SingleAsync(item => item.Id == row.ContractId, ct);
        var customer = await db.Customers.AsNoTracking().SingleAsync(item => item.Id == contract.CustomerId, ct);
        var cancellations = await db.PaymentCancellationRequests.AsNoTracking().Where(item => item.OriginalPaymentId == row.Id)
            .OrderByDescending(item => item.CreatedAtUtc).ToListAsync(ct);
        return new(row.Id, row.Code, row.ContractId, contract.Code, customer.Name, row.OwnerAccountId, row.Kind,
            row.OriginalId, row.ReplacedById, row.OpenChangeId, row.SourceSnapshotId, row.PeriodStart, row.PeriodEnd,
            row.CurrencyCode, row.MoneyScale, row.RoundingMode, PaymentCalculator.Text(row.Net), PaymentCalculator.Text(row.Tax),
            PaymentCalculator.Text(row.Total), row.Status, row.SigningStatus, row.Version, row.ReconciledVersion,
            row.ReconciledBy, row.ReconciledAtUtc, row.Reason, row.CreatedAtUtc, row.UpdatedAtUtc,
            row.Lines.OrderBy(line => line.Order).Select(ToLineItem).ToList(), cancellations.Select(ToCancellationItem).ToList());
    }

    public static PaymentLineItem ToLineItem(PaymentStatementLine row) => new(row.Id, row.Order, row.ServiceId,
        row.ServiceCode, row.ServiceName, row.Unit, row.IsRequired, row.IsIncluded, row.PriceVersionId, row.PriceVersion,
        row.VolumeConfirmationId, row.VolumeRevision, PaymentCalculator.Text(row.OriginalQuantity),
        PaymentCalculator.Text(row.OriginalUnitPrice), PaymentCalculator.Text(row.Quantity), PaymentCalculator.Text(row.UnitPrice),
        PaymentCalculator.Text(row.TaxRate), PaymentCalculator.Text(row.Net), PaymentCalculator.Text(row.Tax), PaymentCalculator.Text(row.Total));

    public static PaymentCancellationItem ToCancellationItem(PaymentCancellationRequest row) =>
        new(row.Id, row.Code, row.OriginalPaymentId, row.OwnerAccountId, row.Reason, row.Status, row.Version, row.CreatedAtUtc, row.UpdatedAtUtc);

    public static void RequireEditable(PaymentStatement row, int version)
    {
        if (row.Status is not ("Draft" or "RevisionRequested") || row.SigningStatus != "NotRequested")
            throw WorkflowException.Conflict("PAYMENT_NOT_EDITABLE");
        if (row.Version != version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
    }

    public static void RequireFinanciallyValid(PaymentStatement row)
    {
        if (row.Lines.All(line => !line.IsIncluded) || row.Lines.Any(line => line.IsRequired && !line.IsIncluded))
            throw WorkflowException.Conflict("PAYMENT_REQUIRED_SERVICE_MISSING");
        if (row.Total < 0) throw WorkflowException.Conflict("PAYMENT_NEGATIVE_TOTAL");
    }

    public static void RequireChangeable(PaymentStatement row)
    {
        if (row.Status != "Approved") throw WorkflowException.Conflict("PAYMENT_NOT_APPROVED");
        if (row.ReplacedById is not null) throw WorkflowException.Conflict("PAYMENT_SUPERSEDED");
        if (row.OpenChangeId is not null) throw WorkflowException.Conflict("PAYMENT_CHANGE_IN_PROGRESS");
    }
}
