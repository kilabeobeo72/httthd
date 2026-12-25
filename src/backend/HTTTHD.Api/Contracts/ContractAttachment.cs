namespace HTTTHD.Api.Contracts;

/// <summary>
/// Metadata of one PDF attached to a contract. The bytes live in <see cref="IContractFileStore"/> under
/// <see cref="StorageKey"/>, which is never returned by the API. Replacing or removing a file only sets
/// <see cref="RemovedAtUtc"/>: the row and the stored bytes are kept for history (CTR-BR-03/04).
/// </summary>
public sealed class ContractAttachment
{
    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/pdf";
    public int? PaperVersion { get; set; }
    public long SizeBytes { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public Guid UploadedByAccountId { get; set; }
    public DateTimeOffset UploadedAtUtc { get; set; }
    public DateTimeOffset? RemovedAtUtc { get; set; }
    public Guid? RemovedByAccountId { get; set; }
    /// <summary>Set on the old row when a newer file replaced it.</summary>
    public Guid? ReplacedByAttachmentId { get; set; }
}
