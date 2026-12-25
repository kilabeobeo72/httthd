using System.Text.RegularExpressions;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Workflow;

public sealed class WorkflowConfigurationService(AppDbContext db, IPermissionService permissions,
    AuditWriter audit, TimeProvider clock, WorkflowDocumentRegistry documents)
{
    public async Task<IReadOnlyList<DocumentTypeItem>> TypesAsync(CancellationToken ct)
    {
        var supported = documents.Codes.ToArray();
        return await db.WorkflowDocumentTypes.AsNoTracking().OrderBy(row => row.Code)
            .Select(row => new DocumentTypeItem(row.Code, row.Name, row.IsEnabled, supported.Contains(row.Code), row.Version))
            .ToListAsync(ct);
    }

    public async Task<DocumentTypeItem> SaveTypeAsync(Guid actor, string? code, DocumentTypeInput input, CancellationToken ct)
    {
        var requestedCode = code ?? input.Code?.Trim() ?? "";
        if (!Regex.IsMatch(requestedCode, "^[A-Za-z][A-Za-z0-9]{0,39}$")) throw WorkflowException.Invalid("code", "INVALID_VALUE");
        var name = RequiredName(input.Name, "name");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var row = await db.WorkflowDocumentTypes.FromSqlInterpolated(
            $"SELECT * FROM \"WorkflowDocumentTypes\" WHERE \"Code\" = {requestedCode} FOR UPDATE").SingleOrDefaultAsync(ct);
        if (code is null)
        {
            if (row is not null) throw WorkflowException.Conflict("DOCUMENT_TYPE_EXISTS");
            row = new WorkflowDocumentType { Code = requestedCode, Name = name, IsEnabled = input.IsEnabled };
            db.WorkflowDocumentTypes.Add(row);
        }
        else
        {
            if (row is null) throw new WorkflowException(404, "DOCUMENT_TYPE_NOT_FOUND");
            if (row.Version != input.Version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
            row.Name = name;
            row.IsEnabled = input.IsEnabled;
            row.Version++;
        }
        await audit.WriteAsync(actor, "WORKFLOW_DOCUMENT_TYPE_SAVE", "WorkflowDocumentType", Guid.Empty,
            null, new { row.Code, row.Name, row.IsEnabled, row.Version }, null, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(row.Code, row.Name, row.IsEnabled, documents.Supports(row.Code), row.Version);
    }

    public async Task<IReadOnlyList<DefinitionItem>> DefinitionsAsync(string? documentType, CancellationToken ct)
    {
        var query = db.WorkflowDefinitions.AsNoTracking().Include(row => row.Steps).AsQueryable();
        if (!string.IsNullOrWhiteSpace(documentType)) query = query.Where(row => row.DocumentType == documentType);
        return (await query.OrderBy(row => row.DocumentType).ThenByDescending(row => row.Revision).ToListAsync(ct))
            .Select(ToItem).ToList();
    }

    public async Task<DefinitionItem> SaveAsync(Guid actor, Guid? id, DefinitionInput input, CancellationToken ct)
    {
        var documentType = input.DocumentType?.Trim() ?? "";
        var name = RequiredName(input.Name, "name");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockTypeAsync(documentType, ct);
        await ValidateStepsAsync(documentType, input.Steps, ct);
        WorkflowDefinition definition;
        object? before = null;
        if (id is { } definitionId)
        {
            definition = await db.WorkflowDefinitions.Include(row => row.Steps)
                .SingleOrDefaultAsync(row => row.Id == definitionId && row.DocumentType == documentType, ct)
                ?? throw new WorkflowException(404, "WORKFLOW_NOT_FOUND");
            if (definition.Status != "Draft") throw WorkflowException.Conflict("WORKFLOW_IMMUTABLE");
            if (definition.RowVersion != input.Version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
            before = ToItem(definition);
            db.WorkflowDefinitionSteps.RemoveRange(definition.Steps);
            await db.SaveChangesAsync(ct);
            definition.Steps.Clear();
            definition.RowVersion++;
        }
        else
        {
            var last = await db.WorkflowDefinitions.Where(row => row.DocumentType == documentType)
                .Select(row => (int?)row.Revision).MaxAsync(ct) ?? 0;
            definition = new WorkflowDefinition
            {
                Id = Guid.NewGuid(), DocumentType = documentType, Revision = last + 1,
                CreatedBy = actor, CreatedAtUtc = clock.GetUtcNow()
            };
            db.WorkflowDefinitions.Add(definition);
        }
        definition.Name = name;
        definition.Steps = input.Steps!.OrderBy(step => step.Order).Select(step => new WorkflowDefinitionStep
        {
            Id = Guid.NewGuid(), DefinitionId = definition.Id, Order = step.Order, Name = step.Name!.Trim(),
            RoleId = step.RoleId, AssigneeId = step.AssigneeId
        }).ToList();
        db.WorkflowDefinitionSteps.AddRange(definition.Steps);
        await audit.WriteAsync(actor, "WORKFLOW_SAVE", "WorkflowDefinition", definition.Id,
            before, ToItem(definition), null, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return ToItem(definition);
    }

    public async Task<DefinitionItem> PublishAsync(Guid actor, Guid id, int version, CancellationToken ct)
    {
        var known = await db.WorkflowDefinitions.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct)
            ?? throw new WorkflowException(404, "WORKFLOW_NOT_FOUND");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var type = await LockTypeAsync(known.DocumentType, ct);
        if (!type.IsEnabled || !documents.Supports(type.Code)) throw WorkflowException.Conflict("DOCUMENT_TYPE_UNSUPPORTED");
        var definition = await db.WorkflowDefinitions.Include(row => row.Steps).SingleAsync(row => row.Id == id, ct);
        if (definition.Status != "Draft") throw WorkflowException.Conflict("WORKFLOW_IMMUTABLE");
        if (definition.RowVersion != version) throw WorkflowException.Conflict("CONCURRENT_UPDATE");
        await ValidateStepsAsync(type.Code, definition.Steps.Select(step =>
            new DefinitionStepInput(step.Order, step.Name, step.RoleId, step.AssigneeId)).ToList(), ct);
        var before = ToItem(definition);
        // Retire before publishing so the partial unique index always holds.
        await db.WorkflowDefinitions.Where(row => row.DocumentType == type.Code && row.Status == "Published")
            .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Retired"), ct);
        definition.Status = "Published";
        definition.RowVersion++;
        definition.PublishedAtUtc = clock.GetUtcNow();
        await audit.WriteAsync(actor, "WORKFLOW_PUBLISH", "WorkflowDefinition", id, before, ToItem(definition), null, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return ToItem(definition);
    }

    public async Task<IReadOnlyList<WorkflowRoleItem>> RolesAsync(CancellationToken ct) =>
        await db.Roles.AsNoTracking().OrderBy(row => row.Code)
            .Select(row => new WorkflowRoleItem(row.Id, row.Code, row.Name)).ToListAsync(ct);

    public async Task<IReadOnlyList<AssigneeItem>> AssigneesAsync(string documentType, Guid roleId, CancellationToken ct)
    {
        if (!documents.Supports(documentType)) return [];
        var handler = documents.Get(documentType);
        if (handler.RequiredAssigneeRole is { } required &&
            !await db.Roles.AnyAsync(role => role.Id == roleId && role.Code == required, ct))
            return [];
        var candidates = await db.UserAccounts.AsNoTracking().Where(account => !account.IsLocked && !account.RequiresPasswordChange &&
            db.UserRoles.Any(role => role.UserAccountId == account.Id && role.RoleId == roleId))
            .OrderBy(account => account.FullName).Select(account => new AssigneeItem(account.Id, account.FullName)).ToListAsync(ct);
        var result = new List<AssigneeItem>();
        foreach (var account in candidates)
        {
            var effective = await permissions.GetEffectivePermissionsAsync(account.Id, ct);
            if (effective.Contains("APPROVAL_ACTION") && effective.Contains(handler.ViewPermission)) result.Add(account);
        }
        return result;
    }

    public async Task<AssigneeItem> RequireAssigneeAsync(string documentType, Guid roleId, Guid assigneeId, CancellationToken ct) =>
        (await AssigneesAsync(documentType, roleId, ct)).SingleOrDefault(row => row.Id == assigneeId)
        ?? throw WorkflowException.Conflict("ASSIGNEE_UNAVAILABLE");

    private async Task ValidateStepsAsync(string type, List<DefinitionStepInput>? steps, CancellationToken ct)
    {
        if (steps is null || steps.Count is < 1 or > 30) throw WorkflowException.Invalid("steps", "BETWEEN_1_AND_30");
        var ordered = steps.OrderBy(row => row.Order).ToList();
        if (!ordered.Select(row => row.Order).SequenceEqual(Enumerable.Range(1, steps.Count)))
            throw WorkflowException.Invalid("steps", "INVALID_ORDER");
        foreach (var step in ordered)
        {
            RequiredName(step.Name, "steps");
            await RequireAssigneeAsync(type, step.RoleId, step.AssigneeId, ct);
        }
    }

    public async Task<WorkflowDocumentType> LockTypeAsync(string code, CancellationToken ct) =>
        await db.WorkflowDocumentTypes.FromSqlInterpolated(
            $"SELECT * FROM \"WorkflowDocumentTypes\" WHERE \"Code\" = {code} FOR UPDATE").SingleOrDefaultAsync(ct)
        ?? throw new WorkflowException(404, "DOCUMENT_TYPE_NOT_FOUND");

    private static string RequiredName(string? value, string field)
    {
        var name = value?.Trim() ?? "";
        if (name.Length is < 1 or > 200) throw WorkflowException.Invalid(field, "BETWEEN_1_AND_200");
        return name;
    }

    public static DefinitionItem ToItem(WorkflowDefinition row) => new(row.Id, row.DocumentType, row.Name,
        row.Revision, row.RowVersion, row.Status, row.Steps.OrderBy(step => step.Order)
            .Select(step => new DefinitionStepItem(step.Id, step.Order, step.Name, step.RoleId, step.AssigneeId)).ToList());
}
