namespace HTTTHD.Api.Identity.Data;

public sealed class AuditRecord
{
    public Guid Id { get; set; }
    public Guid? ActorAccountId { get; set; }
    public Guid? TargetAccountId { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public Guid? TargetId { get; set; }
    public string Action { get; set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
    public string? Reason { get; set; }
    public string? ActorDisplayName { get; set; }
    public string? DocumentType { get; set; }
    public Guid? DocumentId { get; set; }
    public Guid? WorkflowInstanceId { get; set; }
    public Guid? CorrelationId { get; set; }
    public Guid? SigningSessionId { get; set; }
}
