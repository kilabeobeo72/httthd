using System.Text.Json;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Workflow;

public sealed class WorkflowService(AppDbContext db, WorkflowDocumentRegistry documents,
    WorkflowConfigurationService configuration, IPermissionService permissions, AuditWriter audit, TimeProvider clock)
{
    public Task<ApprovalItem> SubmitAsync(Guid actor, Guid documentId, Guid key, SubmitInput input, CancellationToken ct) =>
        SubmitAsync(actor, "Contract", documentId, key, input, ct);

    public Task<ApprovalItem> SubmitAsync(Guid actor, string documentType, Guid documentId, Guid key, SubmitInput input, CancellationToken ct)
    {
        var handler = documents.Get(documentType);
        return CommandAsync(actor, key, new { operation = handler.SubmissionOperation, documentId, input },
            async () =>
            {
                await RequirePermissionAsync(actor, handler.SubmitPermission, ct);
                var document = await handler.VisibleAsync(actor, documentId, ct);
                if (document.OwnerAccountId != actor) throw new WorkflowException(403, "FORBIDDEN");
            },
            async () =>
            {
                var document = await handler.LockAsync(documentId, ct);
                if (document.Version != input.DocumentVersion) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
                if (document.Status is not ("Draft" or "RevisionRequested"))
                    throw WorkflowException.Conflict($"{handler.ErrorPrefix}_NOT_EDITABLE");
                var snapshot = await handler.SnapshotAsync(document, ct);
                var type = await configuration.LockTypeAsync(documentType, ct);
                if (!type.IsEnabled) throw WorkflowException.Conflict("DOCUMENT_TYPE_DISABLED");
                var definition = await db.WorkflowDefinitions.Include(row => row.Steps)
                    .SingleOrDefaultAsync(row => row.DocumentType == documentType && row.Status == "Published", ct)
                    ?? throw WorkflowException.Conflict("WORKFLOW_NOT_CONFIGURED");
                var now = clock.GetUtcNow();
                var actorName = await ActorNameAsync(actor, ct);
                var last = await db.ApprovalInstances.Where(row => row.DocumentType == documentType && row.DocumentId == documentId)
                    .Select(row => (int?)row.Round).MaxAsync(ct) ?? 0;
                var instance = new ApprovalInstance
                {
                    Id = Guid.NewGuid(), DocumentType = documentType, DocumentId = documentId, DocumentCode = document.Code,
                    OwnerAccountId = document.OwnerAccountId, SubmittedBy = actor, SubmittedByName = actorName,
                    DefinitionId = definition.Id, DefinitionRevision = definition.Revision, DefinitionName = definition.Name,
                    Round = last + 1, SubmittedAtUtc = now, DocumentSnapshotJson = snapshot
                };
                foreach (var source in definition.Steps.OrderBy(row => row.Order))
                {
                    var assignee = await configuration.RequireAssigneeAsync(documentType, source.RoleId, source.AssigneeId, ct);
                    var role = await db.Roles.AsNoTracking().SingleAsync(row => row.Id == source.RoleId, ct);
                    var step = new ApprovalStep
                    {
                        Id = Guid.NewGuid(), InstanceId = instance.Id, Order = source.Order, Name = source.Name,
                        RoleId = source.RoleId, RoleName = role.Name, AssigneeId = assignee.Id, AssigneeName = assignee.Name,
                        Status = source.Order == 1 ? "Current" : "Pending"
                    };
                    step.Assignments.Add(NewAssignment(step, null, actor, actorName, null, now));
                    instance.Steps.Add(step);
                }
                if (instance.Steps.Count == 0) throw WorkflowException.Conflict("WORKFLOW_NOT_CONFIGURED");
                var before = new { document.Status, document.Version };
                document = await handler.TransitionAsync(documentId, "Submitted", now, ct);
                instance.DocumentVersion = document.Version;
                db.ApprovalInstances.Add(instance);
                await AuditAsync(actor, "DOCUMENT_SUBMIT", instance, before, null, key, ct);
                Emit("DocumentSubmitted", instance, actor, now);
                Emit("ApprovalStepAssigned", instance, actor, now);
                return ToItem(instance);
            }, ct);
    }

    public async Task<ApprovalItem> DecideAsync(Guid actor, Guid id, Guid key, DecisionInput input, CancellationToken ct)
    {
        var action = input.Action?.Trim() ?? "";
        if (action is not ("Approve" or "Reject" or "RequestRevision")) throw WorkflowException.Invalid("action", "INVALID_VALUE");
        var reason = NormalizeReason(input.Reason, action != "Approve");
        var request = input with { Action = action, Reason = reason };
        var known = await FindInstanceAsync(id, ct);
        var handler = documents.Get(known.DocumentType);
        return await CommandAsync(actor, key, new { operation = "decision", id, input = request },
            () => AuthorizeReadAsync(actor, known.DocumentType, known.DocumentId, "APPROVAL_ACTION", ct),
            async () =>
            {
                var document = await handler.LockAsync(known.DocumentId, ct);
                var instance = await LockInstanceAsync(id, ct);
                var step = instance.Steps.SingleOrDefault(row => row.Id == input.StepId)
                    ?? throw new WorkflowException(404, "APPROVAL_STEP_NOT_FOUND");
                if (step.AssigneeId != actor) throw new WorkflowException(403, "FORBIDDEN");
                await configuration.RequireAssigneeAsync(instance.DocumentType, step.RoleId, actor, ct);
                CheckRunning(instance, input.InstanceVersion);
                if (document.Version != input.DocumentVersion) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
                if (document.Status != "Submitted") throw WorkflowException.Conflict($"{handler.ErrorPrefix}_NOT_SUBMITTED");
                if (step.Order != instance.CurrentOrder || step.Status != "Current")
                    throw WorkflowException.Conflict("STEP_ALREADY_COMPLETED");
                var before = ToItem(instance);
                var now = clock.GetUtcNow();
                step.Decision = new ApprovalDecision
                {
                    Id = Guid.NewGuid(), StepId = step.Id, ActorId = actor, ActorName = await ActorNameAsync(actor, ct),
                    Action = action, Reason = reason, OccurredAtUtc = now
                };
                db.ApprovalDecisions.Add(step.Decision);
                step.Status = action switch { "Approve" => "Approved", "Reject" => "Rejected", _ => "RevisionRequested" };
                var next = instance.Steps.SingleOrDefault(row => row.Order == step.Order + 1);
                if (action == "Approve" && next is not null)
                {
                    instance.CurrentOrder = next.Order;
                    next.Status = "Current";
                }
                else
                {
                    instance.Status = step.Status;
                    instance.CompletedAtUtc = now;
                    foreach (var remaining in instance.Steps.Where(row => row.Status == "Pending")) remaining.Status = "Skipped";
                }
                instance.Version++;
                document = await handler.TransitionAsync(known.DocumentId,
                    instance.Status == "Running" ? "Submitted" : instance.Status, now, ct);
                instance.DocumentVersion = document.Version;
                var auditAction = action switch
                {
                    "Approve" => "APPROVAL_APPROVE", "Reject" => "APPROVAL_REJECT", _ => "APPROVAL_REQUEST_REVISION"
                };
                await AuditAsync(actor, auditAction, instance, before, reason, key, ct);
                Emit("ApprovalStepCompleted", instance, actor, now, step);
                var nextEvent = instance.Status switch
                {
                    "Approved" => "DocumentApproved", "Rejected" => "DocumentRejected",
                    "RevisionRequested" => "DocumentRevisionRequested", _ => "ApprovalStepAssigned"
                };
                Emit(nextEvent, instance, actor, now, instance.Status == "Running" ? next : step);
                return ToItem(instance);
            }, ct);
    }

    public async Task<ApprovalItem> ReassignAsync(Guid actor, Guid id, Guid key, AssignmentInput input, CancellationToken ct)
    {
        var reason = NormalizeReason(input.Reason, true);
        var known = await FindInstanceAsync(id, ct);
        var handler = documents.Get(known.DocumentType);
        return await CommandAsync(actor, key, new { operation = "reassign", id, input = input with { Reason = reason } },
            () => AuthorizeReadAsync(actor, known.DocumentType, known.DocumentId, "WORKFLOW_CONFIG", ct),
            async () =>
            {
                await handler.LockAsync(known.DocumentId, ct);
                var instance = await LockInstanceAsync(id, ct);
                CheckRunning(instance, input.InstanceVersion);
                var step = instance.Steps.SingleOrDefault(row => row.Id == input.StepId)
                    ?? throw new WorkflowException(404, "APPROVAL_STEP_NOT_FOUND");
                if (step.Status is not ("Current" or "Pending")) throw WorkflowException.Conflict("STEP_ALREADY_COMPLETED");
                var assignee = await configuration.RequireAssigneeAsync(instance.DocumentType, step.RoleId, input.AssigneeId, ct);
                var before = ToItem(instance);
                var previous = step.AssigneeId;
                step.AssigneeId = assignee.Id;
                step.AssigneeName = assignee.Name;
                var now = clock.GetUtcNow();
                var assignment = NewAssignment(step, previous, actor, await ActorNameAsync(actor, ct), reason, now);
                step.Assignments.Add(assignment);
                db.ApprovalAssignments.Add(assignment);
                instance.Version++;
                await AuditAsync(actor, "APPROVAL_REASSIGN", instance, before, reason, key, ct);
                Emit("ApprovalReassigned", instance, actor, now, step, previous);
                return ToItem(instance);
            }, ct);
    }

    public Task<IReadOnlyList<ApprovalItem>> HistoryAsync(Guid actor, Guid documentId, CancellationToken ct) =>
        HistoryAsync(actor, "Contract", documentId, ct);

    public async Task<IReadOnlyList<ApprovalItem>> HistoryAsync(Guid actor, string documentType, Guid documentId, CancellationToken ct)
    {
        var handler = documents.Get(documentType);
        await AuthorizeReadAsync(actor, documentType, documentId, handler.ViewPermission, ct);
        return (await FullQuery().AsNoTracking().Where(row => row.DocumentType == documentType && row.DocumentId == documentId)
            .OrderByDescending(row => row.Round).ToListAsync(ct)).Select(ToItem).ToList();
    }

    public async Task<ApprovalPage> InboxAsync(Guid actor, int page, int pageSize, CancellationToken ct)
    {
        await RequirePermissionAsync(actor, "APPROVAL_ACTION", ct);
        var effective = await permissions.GetEffectivePermissionsAsync(actor, ct);
        var visibleTypes = documents.Handlers.Where(handler => effective.Contains(handler.ViewPermission))
            .Select(handler => handler.DocumentType).ToArray();
        if (visibleTypes.Length == 0) throw new WorkflowException(403, "FORBIDDEN");
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var roleIds = db.UserRoles.Where(row => row.UserAccountId == actor).Select(row => row.RoleId);
        var query = FullQuery().AsNoTracking().Where(row => row.Status == "Running" && visibleTypes.Contains(row.DocumentType) &&
            row.Steps.Any(step => step.Status == "Current" && step.AssigneeId == actor && roleIds.Contains(step.RoleId)));
        var total = await query.CountAsync(ct);
        var offset = ((long)page - 1) * pageSize;
        if (offset >= total) return new([], page, pageSize, total);
        var rows = await query.OrderBy(row => row.SubmittedAtUtc).ThenBy(row => row.Id)
            .Skip((int)offset).Take(pageSize).ToListAsync(ct);
        return new(rows.Select(ToItem).ToList(), page, pageSize, total);
    }

    public async Task<AttachmentDownload> HistoricalFileAsync(Guid actor, Guid documentId, Guid instanceId,
        Guid fileId, IContractFileStore store, CancellationToken ct)
    {
        await AuthorizeReadAsync(actor, "Contract", documentId, "CONTRACT_VIEW", ct);
        var instance = await db.ApprovalInstances.AsNoTracking().SingleOrDefaultAsync(row => row.Id == instanceId &&
            row.DocumentType == "Contract" && row.DocumentId == documentId, ct)
            ?? throw new WorkflowException(404, "WORKFLOW_NOT_FOUND");
        var snapshot = WorkflowJson.Element(instance.DocumentSnapshotJson);
        if (!snapshot.GetProperty("attachments").EnumerateArray().Any(row => row.GetProperty("id").GetGuid() == fileId))
            throw new WorkflowException(404, "ATTACHMENT_NOT_FOUND");
        var file = await db.ContractAttachments.AsNoTracking().SingleOrDefaultAsync(row => row.Id == fileId && row.ContractId == documentId, ct)
            ?? throw new WorkflowException(404, "ATTACHMENT_NOT_FOUND");
        var stream = await store.OpenReadAsync(file.StorageKey, ct)
            ?? throw new WorkflowException(404, "ATTACHMENT_NOT_FOUND");
        return new(stream, file.FileName, file.ContentType);
    }

    private async Task<ApprovalItem> CommandAsync(Guid actor, Guid key, object request, Func<Task> authorize,
        Func<Task<ApprovalItem>> execute, CancellationToken ct)
    {
        if (key == Guid.Empty) throw WorkflowException.Invalid("idempotencyKey", "REQUIRED_UUID");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var lockName = $"workflow-command:{actor}:{key}";
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockName}, 0))", ct);
        await authorize();
        var json = WorkflowJson.Serialize(request);
        var previous = await db.WorkflowCommands.AsNoTracking().SingleOrDefaultAsync(row => row.ActorId == actor && row.Key == key, ct);
        if (previous is not null)
        {
            if (previous.RequestJson != json) throw WorkflowException.Conflict("IDEMPOTENCY_KEY_REUSED");
            return JsonSerializer.Deserialize<ApprovalItem>(previous.ResponseJson, WorkflowJson.Options)!;
        }
        var result = await execute();
        db.WorkflowCommands.Add(new WorkflowCommand
        {
            Id = Guid.NewGuid(), ActorId = actor, Key = key, RequestJson = json,
            ResponseJson = WorkflowJson.Serialize(result), OccurredAtUtc = clock.GetUtcNow()
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    private async Task AuthorizeReadAsync(Guid actor, string documentType, Guid documentId, string permission, CancellationToken ct)
    {
        var handler = documents.Get(documentType);
        await RequirePermissionAsync(actor, permission, ct);
        await RequirePermissionAsync(actor, handler.ViewPermission, ct);
        await handler.VisibleAsync(actor, documentId, ct);
    }

    private async Task RequirePermissionAsync(Guid actor, string permission, CancellationToken ct)
    {
        if (!await db.UserAccounts.AsNoTracking().AnyAsync(row => row.Id == actor && !row.IsLocked && !row.RequiresPasswordChange, ct) ||
            !await permissions.HasPermissionAsync(actor, permission, ct)) throw new WorkflowException(403, "FORBIDDEN");
    }

    private async Task<ApprovalInstance> FindInstanceAsync(Guid id, CancellationToken ct) =>
        await db.ApprovalInstances.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
        ?? throw new WorkflowException(404, "WORKFLOW_NOT_FOUND");

    private async Task<ApprovalInstance> LockInstanceAsync(Guid id, CancellationToken ct)
    {
        // Lock only the parent row before loading its relationships. Every writer locks this parent.
        await db.ApprovalInstances.FromSqlInterpolated($"SELECT * FROM \"ApprovalInstances\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleAsync(ct);
        return await FullQuery().SingleAsync(row => row.Id == id, ct);
    }

    private IQueryable<ApprovalInstance> FullQuery() => db.ApprovalInstances
        .Include(row => row.Steps).ThenInclude(step => step.Decision)
        .Include(row => row.Steps).ThenInclude(step => step.Assignments).AsSplitQuery();

    private Task<string> ActorNameAsync(Guid actor, CancellationToken ct) => db.UserAccounts.AsNoTracking()
        .Where(row => row.Id == actor).Select(row => row.FullName).SingleAsync(ct);

    private static string? NormalizeReason(string? value, bool required)
    {
        var reason = value?.Trim();
        if (required && string.IsNullOrEmpty(reason)) throw WorkflowException.Invalid("reason", "REQUIRED");
        if (reason?.Length > 1000) throw WorkflowException.Invalid("reason", "TOO_LONG");
        return string.IsNullOrEmpty(reason) ? null : reason;
    }

    private static void CheckRunning(ApprovalInstance instance, int version)
    {
        if (instance.Status != "Running") throw WorkflowException.Conflict("WORKFLOW_NOT_RUNNING");
        if (instance.Version != version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
    }

    private static ApprovalAssignment NewAssignment(ApprovalStep step, Guid? previous, Guid actor, string actorName,
        string? reason, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(), StepId = step.Id, PreviousAssigneeId = previous,
        AssigneeId = step.AssigneeId, AssigneeName = step.AssigneeName, ActorId = actor,
        ActorName = actorName, Reason = reason, OccurredAtUtc = now
    };

    private Task AuditAsync(Guid actor, string action, ApprovalInstance instance, object? before,
        string? reason, Guid key, CancellationToken ct) => audit.WriteAsync(actor, action, instance.DocumentType, instance.DocumentId,
            before, ToItem(instance), reason, ct, instance.DocumentType, instance.DocumentId, instance.Id, key);

    private void Emit(string eventType, ApprovalInstance instance, Guid actor, DateTimeOffset now,
        ApprovalStep? affectedStep = null, Guid? previousAssigneeId = null)
    {
        var current = instance.Steps.SingleOrDefault(step => step.Status == "Current");
        var affected = affectedStep ?? current;
        var eventId = Guid.NewGuid();
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = eventId, EventType = eventType, DocumentType = instance.DocumentType,
            DocumentId = instance.DocumentId, DocumentVersion = instance.DocumentVersion,
            OccurredAtUtc = now, NextAttemptAtUtc = now,
            PayloadJson = WorkflowJson.Serialize(new
            {
                eventId, schemaVersion = 1, eventType, occurredAtUtc = now, instance.DocumentType,
                instance.DocumentId, instance.DocumentCode, instanceId = instance.Id, instance.DocumentVersion,
                actorId = actor, instance.OwnerAccountId, stepId = affected?.Id, assigneeId = affected?.AssigneeId,
                stepStatus = affected?.Status, previousAssigneeId, currentStepId = current?.Id,
                currentAssigneeId = current?.AssigneeId,
                instance.Status
            })
        });
    }

    public static ApprovalItem ToItem(ApprovalInstance row) => new(row.Id, row.DocumentType, row.DocumentId, row.DocumentCode,
        row.OwnerAccountId, row.SubmittedBy, row.SubmittedByName, row.Round, row.DefinitionId, row.DefinitionRevision,
        row.DefinitionName, row.DocumentVersion, row.Status, row.Version, row.SubmittedAtUtc, row.CompletedAtUtc,
        WorkflowJson.Element(row.DocumentSnapshotJson), row.Steps.OrderBy(step => step.Order).Select(step =>
            new ApprovalStepItem(step.Id, step.Order, step.Name, step.RoleId, step.RoleName, step.AssigneeId, step.AssigneeName,
                step.Status, step.Decision is { } decision ? new ApprovalDecisionItem(decision.ActorId,
                    decision.ActorName, decision.Action, decision.Reason, decision.OccurredAtUtc) : null,
                step.Assignments.OrderBy(assignment => assignment.OccurredAtUtc).ThenBy(assignment => assignment.Id)
                    .Select(assignment => new ApprovalAssignmentItem(assignment.PreviousAssigneeId, assignment.AssigneeId,
                        assignment.AssigneeName, assignment.ActorId, assignment.ActorName, assignment.Reason, assignment.OccurredAtUtc))
                    .ToList())).ToList());
}
