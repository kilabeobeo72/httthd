using System.Text.Json;
using HTTTHD.Api.Common;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.BusinessAssistant;

public sealed class BusinessContextReader(AppDbContext db, RecordScopeService scopes,
    PaymentDocumentStore payments, IPermissionService permissions, TimeProvider clock)
{
    public const int MaximumContextLength = 12000;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private sealed record Candidate(Guid Id, string Type, string Code, string Status,
        Guid Owner, bool OnHold, string? Reason, DateTimeOffset UpdatedAtUtc);

    public async Task<AssistantContext> ReadAsync(Guid actor, AssistantSelection selection, CancellationToken ct)
    {
        Validate(selection);
        await payments.RequireAsync(actor, selection.DocumentType == "Contract" ? "CONTRACT_VIEW" :
            selection.DocumentType is not null ? "PAYMENT_VIEW" : await DefaultPermissionAsync(actor, ct), ct);
        var effective = await permissions.GetEffectivePermissionsAsync(actor, ct);
        var scope = await scopes.GetAsync(actor, ct);
        var candidates = new List<Candidate>();
        var total = 0;
        var assignedIds = db.ApprovalInstances.Where(instance => instance.Status == "Running" &&
            instance.Steps.Any(step => step.Status == "Current" && step.AssigneeId == actor &&
                db.UserRoles.Any(role => role.UserAccountId == actor && role.RoleId == step.RoleId)));
        var inboxAllowed = effective.Contains("APPROVAL_ACTION");
        var search = selection.Search?.Trim();
        if (effective.Contains("CONTRACT_VIEW") && (selection.DocumentType is null or "Contract"))
        {
            var rows = scope.Apply(db.Contracts.AsNoTracking());
            if (selection.DocumentId is { } id) rows = rows.Where(row => row.Id == id);
            if (selection.ExactCode is { } code) rows = rows.Where(row => row.Code == code);
            if (!string.IsNullOrEmpty(search)) rows = rows.Where(row => row.Code.Contains(search));
            if (selection.Filter == "mine") rows = rows.Where(row => row.OwnerAccountId == actor);
            if (selection.Filter == "inbox") rows = rows.Where(row => inboxAllowed && assignedIds.Any(instance => instance.DocumentType == "Contract" && instance.DocumentId == row.Id));
            total += await rows.CountAsync(ct);
            candidates.AddRange(await rows.OrderByDescending(row => row.UpdatedAtUtc).ThenBy(row => row.Id).Take(20)
                .Select(row => new Candidate(row.Id, "Contract", row.Code, row.Status, row.OwnerAccountId,
                    db.Customers.Any(customer => customer.Id == row.CustomerId && customer.Status != "Active"), null, row.UpdatedAtUtc)).ToListAsync(ct));
        }
        if (effective.Contains("PAYMENT_VIEW"))
        {
            var visible = await payments.ScopeAsync(actor, ct);
            if (selection.DocumentType is null or "PaymentStatement" or "PaymentAdjustment")
            {
                var rows = visible.AsNoTracking();
                if (selection.DocumentType == "PaymentStatement") rows = rows.Where(row => row.Kind == "Original");
                if (selection.DocumentType == "PaymentAdjustment") rows = rows.Where(row => row.Kind == "Adjustment");
                if (selection.DocumentId is { } id) rows = rows.Where(row => row.Id == id);
                if (selection.ExactCode is { } code) rows = rows.Where(row => row.Code == code);
                if (!string.IsNullOrEmpty(search)) rows = rows.Where(row => row.Code.Contains(search));
                if (selection.Filter == "mine") rows = rows.Where(row => row.OwnerAccountId == actor);
                if (selection.Filter == "inbox") rows = rows.Where(row => inboxAllowed && assignedIds.Any(instance =>
                    instance.DocumentId == row.Id && instance.DocumentType == (row.Kind == "Original" ? "PaymentStatement" : "PaymentAdjustment")));
                total += await rows.CountAsync(ct);
                candidates.AddRange(await rows.OrderByDescending(row => row.UpdatedAtUtc).ThenBy(row => row.Id).Take(20)
                    .Select(row => new Candidate(row.Id, row.Kind == "Original" ? "PaymentStatement" : "PaymentAdjustment",
                        row.Code, row.Status, row.OwnerAccountId, db.Contracts.Any(contract => contract.Id == row.ContractId &&
                            db.Customers.Any(customer => customer.Id == contract.CustomerId && customer.Status != "Active")), row.Reason, row.UpdatedAtUtc)).ToListAsync(ct));
            }
            if (selection.DocumentType is null or "PaymentCancellation")
            {
                var rows = db.PaymentCancellationRequests.AsNoTracking().Where(row => visible.Any(parent => parent.Id == row.OriginalPaymentId));
                if (selection.DocumentId is { } id) rows = rows.Where(row => row.Id == id);
                if (selection.ExactCode is { } code) rows = rows.Where(row => row.Code == code);
                if (!string.IsNullOrEmpty(search)) rows = rows.Where(row => row.Code.Contains(search));
                if (selection.Filter == "mine") rows = rows.Where(row => row.OwnerAccountId == actor);
                if (selection.Filter == "inbox") rows = rows.Where(row => inboxAllowed && assignedIds.Any(instance => instance.DocumentType == "PaymentCancellation" && instance.DocumentId == row.Id));
                total += await rows.CountAsync(ct);
                candidates.AddRange(await rows.OrderByDescending(row => row.UpdatedAtUtc).ThenBy(row => row.Id).Take(20)
                    .Select(row => new Candidate(row.Id, "PaymentCancellation", row.Code, row.Status, row.OwnerAccountId,
                        db.PaymentStatements.Any(parent => parent.Id == row.OriginalPaymentId && db.Contracts.Any(contract => contract.Id == parent.ContractId &&
                            db.Customers.Any(customer => customer.Id == contract.CustomerId && customer.Status != "Active"))), row.Reason, row.UpdatedAtUtc)).ToListAsync(ct));
            }
        }
        if (selection.DocumentId is not null && total == 0) throw new WorkflowException(404, "DOCUMENT_NOT_FOUND");
        var chosen = candidates.OrderByDescending(row => row.UpdatedAtUtc).ThenBy(row => row.Id).Take(20).ToList();
        var ownerIds = chosen.Select(row => row.Owner).Distinct().ToArray();
        var names = await db.UserAccounts.AsNoTracking().Where(row => ownerIds.Contains(row.Id))
            .ToDictionaryAsync(row => row.Id, row => row.FullName, ct);
        var documents = new List<ProgressDocument>();
        foreach (var row in chosen)
        {
            var historyQuery = db.ApprovalInstances.AsNoTracking().Where(instance => instance.DocumentType == row.Type && instance.DocumentId == row.Id);
            var historyCount = await historyQuery.CountAsync(ct);
            var rounds = await historyQuery.OrderByDescending(instance => instance.Round).Take(10)
                .Include(instance => instance.Steps).ThenInclude(step => step.Decision)
                .Include(instance => instance.Steps).ThenInclude(step => step.Assignments.OrderByDescending(assignment => assignment.OccurredAtUtc).Take(5))
                .AsSplitQuery().ToListAsync(ct);
            var history = rounds.Select(round => new ProgressRound(round.Round, round.Status, round.SubmittedByName, round.SubmittedAtUtc,
                round.Steps.OrderBy(step => step.Order).Select(step => new ProgressStep(step.Order, step.Name, step.Status, step.AssigneeName,
                    step.Decision is { } decision ? new(decision.ActorName, decision.Action, decision.Reason, decision.OccurredAtUtc) : null,
                    step.Assignments.OrderBy(assignment => assignment.OccurredAtUtc).Select(assignment => new ProgressAssignment(assignment.AssigneeName,
                        assignment.ActorName, assignment.Reason, assignment.OccurredAtUtc)).ToList())).ToList())).ToList();
            var handler = rounds.FirstOrDefault(round => round.Status == "Running")?.Steps.FirstOrDefault(step => step.Status == "Current")?.AssigneeName;
            var item = new ProgressDocument($"S{documents.Count + 1}", row.Type, row.Id, row.Code, row.Status, names[row.Owner], handler,
                row.OnHold, row.Reason, historyCount, historyCount > history.Count || rounds.Any(round => round.Steps.Any(step => step.Assignments.Count == 5)), history);
            documents.Add(item);
        }
        return Bound(documents, total, clock.GetUtcNow());
    }

    public static string Serialize(AssistantContext context) => JsonSerializer.Serialize(new
    {
        items = context.Items.Select(item => new
        {
            item.SourceId, item.DocumentType, item.Code, item.Status, item.OwnerName,
            item.CurrentHandler, item.OnHold, item.Reason, item.HistoryTotalCount, item.HistoryTruncated, item.History
        }),
        context.TotalCount, context.Truncated, context.RetrievedAtUtc
    }, JsonOptions);

    private async Task<string> DefaultPermissionAsync(Guid actor, CancellationToken ct) =>
        await permissions.HasPermissionAsync(actor, "CONTRACT_VIEW", ct) ? "CONTRACT_VIEW" : "PAYMENT_VIEW";

    private static AssistantContext Bound(List<ProgressDocument> documents, int total, DateTimeOffset retrievedAtUtc)
    {
        var result = new AssistantContext(documents, total, total > documents.Count || documents.Any(row => row.HistoryTruncated), retrievedAtUtc);
        while (Serialize(result).Length > MaximumContextLength)
        {
            var index = documents.FindLastIndex(row => row.History.Count > 0);
            if (index >= 0)
            {
                var item = documents[index];
                documents[index] = item with { History = item.History.Take(item.History.Count - 1).ToList(), HistoryTruncated = true };
            }
            else documents.RemoveAt(documents.Count - 1);
            result = new(documents, total, true, retrievedAtUtc);
        }
        return result;
    }

    private static void Validate(AssistantSelection selection)
    {
        if (selection.DocumentType is not (null or "Contract" or "PaymentStatement" or "PaymentAdjustment" or "PaymentCancellation"))
            throw WorkflowException.Invalid("documentType", "INVALID");
        if (selection.DocumentId is not null && (selection.DocumentId == Guid.Empty || selection.DocumentType is null))
            throw WorkflowException.Invalid("documentId", "TYPE_AND_ID_REQUIRED");
        if (selection.Search?.Length > 100) throw WorkflowException.Invalid("search", "MAX_100");
        if (selection.Filter is not (null or "visible" or "mine" or "inbox")) throw WorkflowException.Invalid("filter", "INVALID");
    }
}
