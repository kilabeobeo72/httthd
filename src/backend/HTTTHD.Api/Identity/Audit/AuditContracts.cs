using System.Globalization;

namespace HTTTHD.Api.Identity.Audit;

public sealed record AuditQuery(int Page, int PageSize, Guid? ActorId, Guid? TargetId, string? Action,
    DateTimeOffset? From, DateTimeOffset? To);

public sealed record AuditItem(
    Guid Id,
    DateTimeOffset OccurredAtUtc,
    string Action,
    Guid? ActorAccountId,
    string? ActorUserName,
    string TargetType,
    Guid? TargetId,
    Guid? TargetAccountId,
    string? TargetUserName,
    string? Before,
    string? After,
    string? Reason,
    string? ActorDisplayName = null,
    string? DocumentType = null,
    Guid? DocumentId = null,
    Guid? WorkflowInstanceId = null,
    Guid? CorrelationId = null,
    Guid? SigningSessionId = null);

public sealed record AuditPage(IReadOnlyList<AuditItem> Items, int Page, int PageSize, int TotalCount);

/// <summary>Validates the raw query string of <c>GET /api/audit</c> without touching the database.</summary>
public static class AuditQueryParser
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    private const int MaxActionLength = 100;

    public static bool TryParse(int? page, int? pageSize, string? actor, string? target, string? action,
        string? from, string? to, out AuditQuery query, out IReadOnlyDictionary<string, string> errors)
    {
        var problems = new Dictionary<string, string>();
        var actorId = ParseGuid("actor", actor, problems);
        var targetId = ParseGuid("target", target, problems);
        var fromTime = ParseTime("from", from, problems);
        var toTime = ParseTime("to", to, problems);
        if (fromTime is { } start && toTime is { } end && start > end) problems["from"] = "INVALID_RANGE";

        var actionCode = action?.Trim();
        if (string.IsNullOrEmpty(actionCode)) actionCode = null;
        else if (actionCode.Length > MaxActionLength) problems["action"] = "TOO_LONG";

        query = new AuditQuery(Math.Max(1, page ?? 1), Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize),
            actorId, targetId, actionCode, fromTime, toTime);
        errors = problems;
        return problems.Count == 0;
    }

    private static Guid? ParseGuid(string field, string? value, Dictionary<string, string> problems)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (Guid.TryParse(value.Trim(), out var id)) return id;
        problems[field] = "INVALID_FORMAT";
        return null;
    }

    private static DateTimeOffset? ParseTime(string field, string? value, Dictionary<string, string> problems)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (DateTimeOffset.TryParse(value.Trim(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var time)) return time;
        problems[field] = "INVALID_FORMAT";
        return null;
    }
}
