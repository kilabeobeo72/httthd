using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Workflow;

public static class WorkflowConfiguration
{
    public static void ConfigureWorkflow(this ModelBuilder model)
    {
        model.Entity<WorkflowDocumentType>(entity =>
        {
            entity.HasKey(row => row.Code);
            entity.Property(row => row.Code).HasMaxLength(40);
            entity.Property(row => row.Name).HasMaxLength(200);
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasData(
                new WorkflowDocumentType { Code = "Contract", Name = "Hợp đồng" },
                new WorkflowDocumentType { Code = "PriceList", Name = "Bảng giá" });
        });
        model.Entity<WorkflowDefinition>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Name).HasMaxLength(200);
            entity.Property(row => row.Status).HasMaxLength(20);
            entity.Property(row => row.RowVersion).IsConcurrencyToken();
            entity.HasOne<WorkflowDocumentType>().WithMany().HasForeignKey(row => row.DocumentType).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(row => new { row.DocumentType, row.Revision }).IsUnique();
            entity.HasIndex(row => row.DocumentType).IsUnique().HasFilter("\"Status\" = 'Published'");
            entity.HasMany(row => row.Steps).WithOne().HasForeignKey(row => row.DefinitionId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<WorkflowDefinitionStep>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Name).HasMaxLength(200);
            entity.HasIndex(row => new { row.DefinitionId, row.Order }).IsUnique();
            entity.HasOne<Role>().WithMany().HasForeignKey(row => row.RoleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.AssigneeId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ApprovalInstance>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.DocumentType).HasMaxLength(40);
            entity.Property(row => row.DocumentCode).HasMaxLength(100);
            entity.Property(row => row.DocumentSnapshotJson).HasColumnType("jsonb");
            entity.Property(row => row.Version).IsConcurrencyToken();
            entity.HasIndex(row => new { row.DocumentType, row.DocumentId, row.Round }).IsUnique();
            entity.HasIndex(row => new { row.DocumentType, row.DocumentId }).IsUnique().HasFilter("\"Status\" = 'Running'");
            entity.HasOne<WorkflowDefinition>().WithMany().HasForeignKey(row => row.DefinitionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(row => row.Steps).WithOne().HasForeignKey(row => row.InstanceId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ApprovalStep>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.HasIndex(row => new { row.InstanceId, row.Order }).IsUnique();
            entity.HasIndex(row => new { row.AssigneeId, row.Status });
            entity.HasOne<Role>().WithMany().HasForeignKey(row => row.RoleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.AssigneeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(row => row.Decision).WithOne().HasForeignKey<ApprovalDecision>(row => row.StepId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(row => row.Assignments).WithOne().HasForeignKey(row => row.StepId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ApprovalDecision>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Reason).HasMaxLength(1000);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ApprovalAssignment>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Reason).HasMaxLength(1000);
            entity.HasIndex(row => row.AssigneeId);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.AssigneeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<WorkflowCommand>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.HasIndex(row => new { row.ActorId, row.Key }).IsUnique();
            // Canonical text is preserved for request equality and byte-stable retry responses.
            entity.Property(row => row.RequestJson).HasColumnType("text");
            entity.Property(row => row.ResponseJson).HasColumnType("text");
        });
        model.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.PayloadJson).HasColumnType("jsonb");
            entity.Property(row => row.LastError).HasMaxLength(2000);
            entity.HasIndex(row => new { row.ProcessedAtUtc, row.NextAttemptAtUtc });
        });
    }
}
