namespace HTTTHD.Api.Contracts;

public sealed record AttachmentItem(Guid Id, string FileName, string ContentType, long SizeBytes,
    DateTimeOffset UploadedAtUtc, Guid UploadedByAccountId, string? UploadedByUserName, int? PaperVersion = null);

public sealed record AttachmentUpload(string? FileName, string? ContentType, byte[]? Content, int? PaperVersion = null);

public sealed record AttachmentDownload(Stream Content, string FileName, string ContentType);

public enum AttachmentOutcome
{
    Success, InvalidFile, ContractNotFound, AttachmentNotFound, Forbidden, CustomerSuspended, NotEditable, LimitReached, ConcurrentUpdate
}

public sealed record AttachmentResult(AttachmentOutcome Outcome, AttachmentItem? Value = null, string? FileError = null);

public sealed record AttachmentListResult(IReadOnlyList<AttachmentItem>? Items, bool NotFound);

/// <summary>Pure checks of an uploaded PDF (CTR-BR-03).</summary>
public static class AttachmentValidator
{
    public const int MaxFiles = 10;
    public const int MaxBytes = 10 * 1024 * 1024;
    public const int MaxFileNameLength = 255;
    private static readonly byte[] PdfMagic = "%PDF-"u8.ToArray();

    /// <summary>Returns null when valid, otherwise MISSING, EMPTY, TOO_LARGE, NOT_PDF.</summary>
    public static string? Check(AttachmentUpload upload)
    {
        if (upload.Content is null) return "MISSING";
        if (upload.Content.Length == 0) return "EMPTY";
        if (upload.Content.Length > MaxBytes) return "TOO_LARGE";
        // A claimed MIME type proves nothing, so the content itself must be a PDF too.
        if (!string.Equals(upload.ContentType?.Split(';')[0].Trim(), "application/pdf", StringComparison.OrdinalIgnoreCase) ||
            !upload.Content.AsSpan().StartsWith(PdfMagic))
            return "NOT_PDF";
        return null;
    }

    /// <summary>Keeps only the file name part, trimmed and length-limited; never a path.</summary>
    public static string CleanFileName(string? raw)
    {
        var name = Path.GetFileName((raw ?? string.Empty).Replace('\\', '/')).Trim();
        if (name.Length == 0) name = "contract.pdf";
        return name.Length > MaxFileNameLength ? name[..MaxFileNameLength] : name;
    }
}
