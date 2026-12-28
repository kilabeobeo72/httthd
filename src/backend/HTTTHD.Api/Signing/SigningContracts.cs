namespace HTTTHD.Api.Signing;

public sealed record CreateSigningSessionInput(
    string DocumentType,
    Guid DocumentId,
    string? SignerName,
    string? SignerEmail,
    string? ProviderCode = null);

public sealed record RetrySigningSessionInput(
    int Version,
    string? SignerName = null,
    string? SignerEmail = null);

public sealed record CancelSigningSessionInput(
    int Version,
    string Reason);

public sealed record SigningWebhookInput(
    string ProviderCode,
    string CallbackEventId,
    string ExternalTransactionId,
    string Outcome,
    string? FailureReason = null,
    string? SignedArtifactHash = null,
    DateTimeOffset? SignedAtUtc = null);

public sealed record SimulateSigningCallbackInput(
    int Version,
    string Outcome,
    string? FailureReason = null);

public sealed record CreateIssuanceInput(
    Guid SigningSessionId,
    string? Notes = null);

public sealed record SigningSessionItem(
    Guid Id,
    string Code,
    string DocumentType,
    Guid DocumentId,
    string DocumentCode,
    int DocumentVersion,
    string DocumentStatus,
    string? CustomerName,
    Guid OwnerAccountId,
    Guid RequestedById,
    string RequestedByName,
    string SignerName,
    string SignerEmail,
    string ProviderCode,
    string? ExternalTransactionId,
    string? SigningUrl,
    string Status,
    string? FailureReason,
    string? CancelReason,
    string PayloadFileName,
    string PayloadSha256,
    string? SignedArtifactHash,
    int AttemptCount,
    int Version,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? SentAtUtc,
    DateTimeOffset? CompletedAtUtc,
    Guid? IssuanceId,
    string? IssuanceNumber);

public sealed record SigningSessionPage(
    IReadOnlyList<SigningSessionItem> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record EligibleSigningDocumentItem(
    string DocumentType,
    Guid DocumentId,
    string DocumentCode,
    int DocumentVersion,
    string DocumentStatus,
    string Summary,
    string? CustomerName,
    string? LatestSigningStatus,
    Guid? LatestSigningSessionId,
    string? IssuanceNumber);

public sealed record DocumentIssuanceItem(
    Guid Id,
    string IssuanceNumber,
    string DocumentType,
    Guid DocumentId,
    string DocumentCode,
    int DocumentVersion,
    string? CustomerName,
    Guid OwnerAccountId,
    Guid SigningSessionId,
    string SigningSessionCode,
    string ProviderCode,
    string SignerName,
    string SignerEmail,
    Guid IssuedById,
    string IssuedByName,
    DateTimeOffset IssuedAtUtc,
    string ArtifactFileName,
    string ArtifactContentType,
    long ArtifactSizeBytes,
    string ArtifactSha256,
    string? Notes,
    int Version);

public sealed record DocumentIssuancePage(
    IReadOnlyList<DocumentIssuanceItem> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record IssuanceDownload(
    byte[] Content,
    string ContentType,
    string FileName);
