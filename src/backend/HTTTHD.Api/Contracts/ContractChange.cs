// Gói A, mục 6–10: phụ lục và yêu cầu hủy có trạng thái F1 riêng và ngày áp dụng bất biến sau duyệt.
using System.Text.Json;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Contracts;

public sealed class ContractChange
{
    public const string Addendum = "ContractAddendum";
    public const string Cancellation = "ContractCancellation";

    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public Guid OwnerAccountId { get; set; }
    public string Code { get; set; } = "";
    public string DocumentType { get; set; } = Addendum;
    public string Status { get; set; } = ContractStatus.Draft;
    public DateOnly RequestedDate { get; set; }
    public DateOnly? EffectiveDate { get; set; }
    public string? Reason { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? PaymentTerms { get; set; }
    public string ServicesJson { get; set; } = "[]";
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public int Version { get; set; } = 1;

    public ContractServiceChange[] ServiceChanges() =>
        JsonSerializer.Deserialize<ContractServiceChange[]>(ServicesJson, WorkflowJson.Options) ?? [];
}

public sealed record ContractServiceChange(string ServiceCode, string? ServiceName, string Unit,
    decimal? UnitPrice, bool AddsService);

public sealed record ContractChangeInput(DateOnly? RequestedDate, DateOnly? EndDate, string? PaymentTerms,
    IReadOnlyList<ContractServiceChange>? Services, string? Reason, int? Version);

public sealed record ContractChangeItem(Guid Id, Guid ContractId, string ContractCode, string Code, string DocumentType,
    Guid OwnerAccountId, string Status, int Version, bool OnHold, DateOnly RequestedDate, DateOnly? EffectiveDate,
    DateOnly? EndDate, string? PaymentTerms, IReadOnlyList<ContractServiceChange> Services, string? Reason,
    string CurrencyCode, DateOnly ContractStartDate, DateOnly ContractEndDate, string ContractPaymentTerms,
    string ContractServiceTerms);

internal static class ContractChangeConfiguration
{
    internal static void ConfigureContractChanges(this ModelBuilder builder)
    {
        builder.Entity<ContractChange>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Code).HasMaxLength(20);
            entity.Property(row => row.DocumentType).HasMaxLength(40);
            entity.Property(row => row.Status).HasMaxLength(20);
            entity.Property(row => row.PaymentTerms).HasMaxLength(ContractInputValidator.MaxTerms);
            entity.Property(row => row.Reason).HasMaxLength(1000);
            entity.Property(row => row.ServicesJson).HasColumnType("jsonb");
            entity.HasIndex(row => row.Code).IsUnique();
            entity.HasIndex(row => new { row.ContractId, row.DocumentType, row.Status, row.EffectiveDate });
            entity.HasIndex(row => row.ContractId, "IX_ContractChanges_OpenCancellation").IsUnique()
                .HasFilter(""" "DocumentType" = 'ContractCancellation' AND "Status" IN ('Submitted', 'Approved') """.Trim());
            entity.HasOne<Contract>().WithMany().HasForeignKey(row => row.ContractId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.OwnerAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkflowDocumentType>().WithMany().HasForeignKey(row => row.DocumentType).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<WorkflowDocumentType>().HasData(
            new WorkflowDocumentType { Code = ContractChange.Addendum, Name = "Phụ lục hợp đồng", IsEnabled = true, Version = 1 },
            new WorkflowDocumentType { Code = ContractChange.Cancellation, Name = "Yêu cầu hủy hợp đồng", IsEnabled = true, Version = 1 });
    }
}
