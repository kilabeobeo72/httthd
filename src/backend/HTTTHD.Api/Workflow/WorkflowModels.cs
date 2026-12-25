namespace HTTTHD.Api.Workflow;

public sealed class WorkflowDocumentType
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public int Version { get; set; } = 1;
}

public sealed class WorkflowDefinition
{
    public Guid Id { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Revision { get; set; }
    public int RowVersion { get; set; } = 1;
    public string Status { get; set; } = "Draft";
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public List<WorkflowDefinitionStep> Steps { get; set; } = [];
}

public sealed class WorkflowDefinitionStep
{
    public Guid Id { get; set; }
    public Guid DefinitionId { get; set; }
    public int Order { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid RoleId { get; set; }
    public Guid AssigneeId { get; set; }
}

public sealed class ApprovalInstance
{
    public Guid Id { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public Guid DocumentId { get; set; }
    public string DocumentCode { get; set; } = string.Empty;
    public Guid OwnerAccountId { get; set; }
    public Guid SubmittedBy { get; set; }
    public string SubmittedByName { get; set; } = string.Empty;
    public string? SubmittedByRoleName { get; set; }
    public Guid DefinitionId { get; set; }
    public int DefinitionRevision { get; set; }
    public string DefinitionName { get; set; } = string.Empty;
    public int Round { get; set; }
    public int DocumentVersion { get; set; }
    public string DocumentSnapshotJson { get; set; } = "{}";
    public string Status { get; set; } = "Running";
    public int CurrentOrder { get; set; } = 1;
    public int Version { get; set; } = 1;
    public DateTimeOffset SubmittedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public List<ApprovalStep> Steps { get; set; } = [];
}

public sealed class ApprovalStep
{
    public Guid Id { get; set; }
    public Guid InstanceId { get; set; }
    public int Order { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public Guid AssigneeId { get; set; }
    public string AssigneeName { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public ApprovalDecision? Decision { get; set; }
    public List<ApprovalAssignment> Assignments { get; set; } = [];
}

public sealed class ApprovalDecision
{
    public Guid Id { get; set; }
    public Guid StepId { get; set; }
    public Guid ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
}

public sealed class ApprovalAssignment
{
    public Guid Id { get; set; }
    public Guid StepId { get; set; }
    public Guid? PreviousAssigneeId { get; set; }
    public Guid AssigneeId { get; set; }
    public string AssigneeName { get; set; } = string.Empty;
    public Guid ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
}

public sealed class WorkflowCommand
{
    public Guid Id { get; set; }
    public Guid ActorId { get; set; }
    public Guid Key { get; set; }
    public string RequestJson { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; set; }
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public int SchemaVersion { get; set; } = 1;
    public string DocumentType { get; set; } = string.Empty;
    public Guid DocumentId { get; set; }
    public int DocumentVersion { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public DateTimeOffset OccurredAtUtc { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptAtUtc { get; set; }
    public Guid? LeaseId { get; set; }
    public DateTimeOffset? LeaseUntilUtc { get; set; }
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    public string? LastError { get; set; }
}
