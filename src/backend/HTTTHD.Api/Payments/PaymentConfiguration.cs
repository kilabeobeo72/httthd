using HTTTHD.Api.Contracts;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Payments;

public static class PaymentConfiguration
{
    public static void ConfigurePayments(this ModelBuilder model)
    {
        model.Entity<WorkflowDocumentType>().HasData(
            new WorkflowDocumentType { Code = "PaymentStatement", Name = "Bảng thanh toán" },
            new WorkflowDocumentType { Code = "PaymentAdjustment", Name = "Điều chỉnh bảng thanh toán" },
            new WorkflowDocumentType { Code = "PaymentCancellation", Name = "Yêu cầu hủy bảng thanh toán" });
        model.Entity<PaymentStatement>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Code).HasMaxLength(40);
            entity.Property(row => row.Kind).HasMaxLength(20);
            entity.Property(row => row.Status).HasMaxLength(30);
            entity.Property(row => row.SigningStatus).HasMaxLength(30);
            entity.Property(row => row.CurrencyCode).HasMaxLength(3);
            entity.Property(row => row.Reason).HasMaxLength(1000);
            entity.Property(row => row.SourceSnapshotJson).HasColumnType("jsonb");
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.Property(row => row.Net).HasPrecision(20, 2);
            entity.Property(row => row.Tax).HasPrecision(20, 2);
            entity.Property(row => row.Total).HasPrecision(20, 2);
            entity.HasIndex(row => row.Code).IsUnique();
            entity.HasIndex(row => row.SourceSnapshotId).IsUnique().HasFilter("\"Kind\" = 'Original'");
            entity.HasIndex(row => new { row.OwnerAccountId, row.UpdatedAtUtc });
            entity.HasOne<Contract>().WithMany().HasForeignKey(row => row.ContractId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.OwnerAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.ReconciledBy).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PaymentStatement>().WithMany().HasForeignKey(row => row.OriginalId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PaymentStatement>().WithMany().HasForeignKey(row => row.ReplacedById).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(row => row.Lines).WithOne().HasForeignKey(row => row.PaymentId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Payments_Amounts", "\"Net\" >= 0 AND \"Tax\" >= 0 AND \"Total\" = \"Net\" + \"Tax\"");
                table.HasCheckConstraint("CK_Payments_Period", "\"PeriodStart\" <= \"PeriodEnd\"");
                table.HasCheckConstraint("CK_Payments_Kind", "(\"Kind\" = 'Original' AND \"OriginalId\" IS NULL) OR (\"Kind\" = 'Adjustment' AND \"OriginalId\" IS NOT NULL)");
            });
        });
        model.Entity<PaymentStatementLine>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.ServiceCode).HasMaxLength(80);
            entity.Property(row => row.ServiceName).HasMaxLength(200);
            entity.Property(row => row.Unit).HasMaxLength(40);
            entity.Property(row => row.PriceVersion).HasMaxLength(100);
            entity.Property(row => row.VolumeRevision).HasMaxLength(100);
            entity.Property(row => row.OriginalQuantity).HasPrecision(20, 6);
            entity.Property(row => row.OriginalUnitPrice).HasPrecision(20, 6);
            entity.Property(row => row.Quantity).HasPrecision(20, 6);
            entity.Property(row => row.UnitPrice).HasPrecision(20, 6);
            entity.Property(row => row.TaxRate).HasPrecision(7, 4);
            entity.Property(row => row.Net).HasPrecision(20, 2);
            entity.Property(row => row.Tax).HasPrecision(20, 2);
            entity.Property(row => row.Total).HasPrecision(20, 2);
            entity.HasIndex(row => new { row.PaymentId, row.Order }).IsUnique();
            entity.HasIndex(row => new { row.PaymentId, row.SourceLineId }).IsUnique();
        });
        model.Entity<PaymentCancellationRequest>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Code).HasMaxLength(40);
            entity.Property(row => row.Reason).HasMaxLength(1000);
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasIndex(row => row.Code).IsUnique();
            entity.HasIndex(row => row.OriginalPaymentId);
            entity.HasOne<PaymentStatement>().WithMany().HasForeignKey(row => row.OriginalPaymentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.OwnerAccountId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
