using System.Text.Json;

namespace HTTTHD.Api.Workflow;

public sealed record DocumentTypeInput(string? Code, string? Name, bool IsEnabled, int? Version);
public sealed record DocumentTypeItem(string Code, string Name, bool IsEnabled, bool IsSupported, int Version);
public sealed record DefinitionStepInput(int Order, string? Name, Guid RoleId, Guid AssigneeId);
public sealed record DefinitionInput(string? DocumentType, string? Name, List<DefinitionStepInput>? Steps, int? Version);
public sealed record DefinitionStepItem(Guid Id, int Order, string Name, Guid RoleId, Guid AssigneeId);
public sealed record DefinitionItem(Guid Id, string DocumentType, string Name, int Revision, int RowVersion,
    string Status, IReadOnlyList<DefinitionStepItem> Steps);
public sealed record VersionInput(int Version);
public sealed record SubmitInput(int DocumentVersion);
public sealed record DecisionInput(Guid StepId, string? Action, string? Reason, int DocumentVersion, int InstanceVersion);
public sealed record AssignmentInput(Guid StepId, Guid AssigneeId, string? Reason, int InstanceVersion);
public sealed record AssigneeItem(Guid Id, string Name);
public sealed record WorkflowRoleItem(Guid Id, string Code, string Name);
public sealed record ApprovalStepItem(Guid Id, int Order, string Name, Guid RoleId, string RoleName,
    Guid AssigneeId, string AssigneeName, string Status, ApprovalDecisionItem? Decision,
    IReadOnlyList<ApprovalAssignmentItem> Assignments);
public sealed record ApprovalDecisionItem(Guid ActorId, string ActorName, string Action, string? Reason, DateTimeOffset OccurredAtUtc);
public sealed record ApprovalAssignmentItem(Guid? PreviousAssigneeId, Guid AssigneeId, string AssigneeName,
    Guid ActorId, string ActorName, string? Reason, DateTimeOffset OccurredAtUtc);
public sealed record ApprovalItem(Guid Id, string DocumentType, Guid DocumentId, string DocumentCode,
    Guid OwnerAccountId, Guid SubmittedBy, string SubmittedByName, int Round, Guid DefinitionId,
    int DefinitionRevision, string DefinitionName, int DocumentVersion, string Status, int Version,
    DateTimeOffset SubmittedAtUtc, DateTimeOffset? CompletedAtUtc, JsonElement DocumentSnapshot,
    IReadOnlyList<ApprovalStepItem> Steps, string? SubmittedByRoleName = null);
public sealed record ApprovalPage(IReadOnlyList<ApprovalItem> Items, int Page, int PageSize, int TotalCount);

public sealed class WorkflowException(int status, string code, IReadOnlyDictionary<string, string>? fields = null)
    : Exception(code)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
    public IReadOnlyDictionary<string, string>? Fields { get; } = fields;
    public static WorkflowException Invalid(string field, string code) =>
        new(400, "INVALID_INPUT", new Dictionary<string, string> { [field] = code });
    public static WorkflowException Conflict(string code) => new(409, code);
}

public static class WorkflowJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
    public static string Serialize(object value) => JsonSerializer.Serialize(value, Options);
    public static JsonElement Element(string json) => JsonSerializer.Deserialize<JsonElement>(json, Options);
}
