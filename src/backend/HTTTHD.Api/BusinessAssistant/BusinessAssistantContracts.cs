namespace HTTTHD.Api.BusinessAssistant;

public sealed record AssistantSelection(string? DocumentType = null, Guid? DocumentId = null,
    string? Search = null, string? Filter = null, string? ExactCode = null);
public sealed record AssistantQuestion(string? Question, string? DocumentType = null,
    Guid? DocumentId = null, string? Search = null, string? Filter = null);
public sealed record ProgressAssignment(string AssigneeName, string ActorName, string? Reason, DateTimeOffset AtUtc);
public sealed record ProgressDecision(string ActorName, string Action, string? Reason, DateTimeOffset AtUtc);
public sealed record ProgressStep(int Order, string Name, string Status, string AssigneeName,
    ProgressDecision? Decision, IReadOnlyList<ProgressAssignment> Assignments);
public sealed record ProgressRound(int Round, string Status, string SubmittedByName,
    DateTimeOffset SubmittedAtUtc, IReadOnlyList<ProgressStep> Steps);
public sealed record ProgressDocument(string SourceId, string DocumentType, Guid DocumentId, string Code,
    string Status, string OwnerName, string? CurrentHandler, bool OnHold, string? Reason,
    int HistoryTotalCount, bool HistoryTruncated, IReadOnlyList<ProgressRound> History);
public sealed record AssistantContext(IReadOnlyList<ProgressDocument> Items, int TotalCount, bool Truncated,
    DateTimeOffset RetrievedAtUtc);
public sealed record AssistantSource(string SourceId, string DocumentType, Guid DocumentId, string Code);
public sealed record AssistantAnswer(string Answer, IReadOnlyList<AssistantSource> Sources,
    int TotalCount, bool Truncated, DateTimeOffset RetrievedAtUtc);
