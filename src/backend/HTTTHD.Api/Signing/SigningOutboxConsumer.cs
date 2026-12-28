using HTTTHD.Api.Workflow;

namespace HTTTHD.Api.Signing;

public sealed class SigningOutboxConsumer(SigningService service) : IWorkflowEventConsumer
{
    public string Code => "signing-dispatch";

    public IReadOnlySet<string> EventTypes { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "SigningRequested"
    };

    public async Task ConsumeAsync(WorkflowEvent envelope, CancellationToken ct)
    {
        if (!envelope.Payload.TryGetProperty("signingSessionId", out var sessionProp) ||
            !sessionProp.TryGetGuid(out var sessionId))
        {
            return;
        }

        Guid? actorId = envelope.Payload.TryGetProperty("actorId", out var actorProp) && actorProp.TryGetGuid(out var aid)
            ? aid
            : null;

        await service.DispatchSessionInternalAsync(sessionId, actorId, ct);
    }
}
