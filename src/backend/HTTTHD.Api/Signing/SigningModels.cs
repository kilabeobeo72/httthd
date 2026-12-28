using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Signing;

public static class SigningStatus
{
    public const string NotRequested = "NotRequested";
    public const string WaitingToSend = "WaitingToSend";
    public const string Signing = "Signing";
    public const string Signed = "Signed";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlySet<string> Active = new HashSet<string>(StringComparer.Ordinal)
    {
        WaitingToSend, Signing
    };

    public static readonly IReadOnlySet<string> OpenOrSigned = new HashSet<string>(StringComparer.Ordinal)
    {
        WaitingToSend, Signing, Signed
    };
}

public static class SigningDocumentTypes
{
    public const string Contract = "Contract";
    public const string ContractAddendum = "ContractAddendum";
    public const string PaymentStatement = "PaymentStatement";
    public const string PaymentAdjustment = "PaymentAdjustment";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Contract, ContractAddendum, PaymentStatement, PaymentAdjustment
    };

    public static string ViewPermission(string documentType) => documentType switch
    {
        Contract or ContractAddendum => "CONTRACT_VIEW",
        PaymentStatement or PaymentAdjustment => "PAYMENT_VIEW",
        _ => throw new InvalidOperationException($"Unsupported signing document type: {documentType}")
    };
}

public sealed class SigningSession
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public Guid DocumentId { get; set; }
    public string DocumentCode { get; set; } = string.Empty;
    public int DocumentVersion { get; set; }
    public Guid OwnerAccountId { get; set; }
    public Guid RequestedById { get; set; }
    public string RequestedByName { get; set; } = string.Empty;
    public string SignerName { get; set; } = string.Empty;
    public string SignerEmail { get; set; } = string.Empty;
    public string ProviderCode { get; set; } = "MockESign";
    public string? ExternalTransactionId { get; set; }
    public string? SigningUrl { get; set; }
    public string Status { get; set; } = SigningStatus.WaitingToSend;
    public string? FailureReason { get; set; }
    public string? CancelReason { get; set; }
    public string PayloadFileName { get; set; } = string.Empty;
    public string PayloadSha256 { get; set; } = string.Empty;
    public string PayloadStorageKey { get; set; } = string.Empty;
    public string? SignedArtifactHash { get; set; }
    public int AttemptCount { get; set; } = 1;
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public DateTimeOffset? SentAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
}

public sealed class SigningCallbackReceipt
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public string ProviderCode { get; set; } = string.Empty;
    public string CallbackEventId { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public DateTimeOffset ReceivedAtUtc { get; set; }
}

public sealed class DocumentIssuance
{
    public Guid Id { get; set; }
    public string IssuanceNumber { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public Guid DocumentId { get; set; }
    public string DocumentCode { get; set; } = string.Empty;
    public int DocumentVersion { get; set; }
    public Guid OwnerAccountId { get; set; }
    public Guid SigningSessionId { get; set; }
    public Guid IssuedById { get; set; }
    public string IssuedByName { get; set; } = string.Empty;
    public DateTimeOffset IssuedAtUtc { get; set; }
    public string ArtifactFileName { get; set; } = string.Empty;
    public string ArtifactContentType { get; set; } = "application/pdf";
    public long ArtifactSizeBytes { get; set; }
    public string ArtifactSha256 { get; set; } = string.Empty;
    public string ArchiveStorageKey { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int Version { get; set; } = 1;
}

public static class SigningConfiguration
{
    public static void ConfigureSigning(this ModelBuilder model)
    {
        model.Entity<SigningSession>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Code).HasMaxLength(40).IsRequired();
            entity.Property(row => row.DocumentType).HasMaxLength(40).IsRequired();
            entity.Property(row => row.DocumentCode).HasMaxLength(100).IsRequired();
            entity.Property(row => row.RequestedByName).HasMaxLength(200).IsRequired();
            entity.Property(row => row.SignerName).HasMaxLength(200).IsRequired();
            entity.Property(row => row.SignerEmail).HasMaxLength(254).IsRequired();
            entity.Property(row => row.ProviderCode).HasMaxLength(40).IsRequired();
            entity.Property(row => row.ExternalTransactionId).HasMaxLength(120);
            entity.Property(row => row.SigningUrl).HasMaxLength(500);
            entity.Property(row => row.Status).HasMaxLength(30).IsRequired();
            entity.Property(row => row.FailureReason).HasMaxLength(1000);
            entity.Property(row => row.CancelReason).HasMaxLength(1000);
            entity.Property(row => row.PayloadFileName).HasMaxLength(255).IsRequired();
            entity.Property(row => row.PayloadSha256).HasMaxLength(64).IsRequired();
            entity.Property(row => row.PayloadStorageKey).HasMaxLength(32).IsRequired();
            entity.Property(row => row.SignedArtifactHash).HasMaxLength(64);
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasIndex(row => row.Code).IsUnique();
            entity.HasIndex(row => new { row.ProviderCode, row.ExternalTransactionId })
                .IsUnique()
                .HasFilter("\"ExternalTransactionId\" IS NOT NULL");
            entity.HasIndex(row => new { row.DocumentType, row.DocumentId })
                .IsUnique()
                .HasFilter("\"Status\" IN ('WaitingToSend', 'Signing', 'Signed')");
            entity.HasIndex(row => new { row.Status, row.UpdatedAtUtc });
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.OwnerAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.RequestedById).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<SigningCallbackReceipt>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.ProviderCode).HasMaxLength(40).IsRequired();
            entity.Property(row => row.CallbackEventId).HasMaxLength(120).IsRequired();
            entity.Property(row => row.Outcome).HasMaxLength(30).IsRequired();
            entity.HasIndex(row => new { row.ProviderCode, row.CallbackEventId }).IsUnique();
            entity.HasOne<SigningSession>().WithMany().HasForeignKey(row => row.SessionId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<DocumentIssuance>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.IssuanceNumber).HasMaxLength(40).IsRequired();
            entity.Property(row => row.DocumentType).HasMaxLength(40).IsRequired();
            entity.Property(row => row.DocumentCode).HasMaxLength(100).IsRequired();
            entity.Property(row => row.IssuedByName).HasMaxLength(200).IsRequired();
            entity.Property(row => row.ArtifactFileName).HasMaxLength(255).IsRequired();
            entity.Property(row => row.ArtifactContentType).HasMaxLength(80).IsRequired();
            entity.Property(row => row.ArtifactSha256).HasMaxLength(64).IsRequired();
            entity.Property(row => row.ArchiveStorageKey).HasMaxLength(32).IsRequired();
            entity.Property(row => row.Notes).HasMaxLength(1000);
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasIndex(row => row.IssuanceNumber).IsUnique();
            entity.HasIndex(row => new { row.DocumentType, row.DocumentId }).IsUnique();
            entity.HasIndex(row => row.SigningSessionId).IsUnique();
            entity.HasIndex(row => row.IssuedAtUtc);
            entity.HasOne<SigningSession>().WithMany().HasForeignKey(row => row.SigningSessionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.OwnerAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.IssuedById).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
