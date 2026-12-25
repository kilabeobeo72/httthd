namespace HTTTHD.Api.Workflow;

public sealed record WorkflowDocument(Guid Id, string Code, Guid OwnerAccountId, string Status, int Version);

/// <summary>
/// A document module owns visibility, business validation, locking and state changes. Implementations
/// participate in the workflow's DbContext transaction and leave SaveChanges/commit to the engine.
/// </summary>
public interface IWorkflowDocumentHandler
{
    string DocumentType { get; }
    string ViewPermission { get; }
    string SubmitPermission { get; }
    string ErrorPrefix { get; }
    string? RequiredAssigneeRole => null;
    string SubmissionOperation => $"submit:{DocumentType}";
    Task<WorkflowDocument> VisibleAsync(Guid actor, Guid id, CancellationToken ct);
    Task<WorkflowDocument> LockAsync(Guid id, CancellationToken ct);
    Task<string> SnapshotAsync(WorkflowDocument document, CancellationToken ct);
    Task<WorkflowDocument> TransitionAsync(Guid id, string status, Guid actor, DateTimeOffset now, CancellationToken ct);
}

public sealed class WorkflowDocumentRegistry(IEnumerable<IWorkflowDocumentHandler> registered)
{
    private readonly Dictionary<string, IWorkflowDocumentHandler> handlers = registered
        .ToDictionary(handler => handler.DocumentType, StringComparer.Ordinal);

    public IReadOnlyCollection<string> Codes => handlers.Keys;
    public IReadOnlyCollection<IWorkflowDocumentHandler> Handlers => handlers.Values;
    public bool Supports(string documentType) => handlers.ContainsKey(documentType);
    public IWorkflowDocumentHandler Get(string documentType) => handlers.TryGetValue(documentType, out var handler)
        ? handler : throw WorkflowException.Conflict("DOCUMENT_TYPE_UNSUPPORTED");
}
