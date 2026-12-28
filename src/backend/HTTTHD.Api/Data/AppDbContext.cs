using HTTTHD.Api.Contracts;
using HTTTHD.Api.Conversations;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Workflow;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Pricing;
using HTTTHD.Api.Signing;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ChatMessage> Messages => Set<ChatMessage>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CodeSequence> CodeSequences => Set<CodeSequence>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<ContractChange> ContractChanges => Set<ContractChange>();
    public DbSet<ContractAttachment> ContractAttachments => Set<ContractAttachment>();
    public DbSet<WorkflowDocumentType> WorkflowDocumentTypes => Set<WorkflowDocumentType>();
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowDefinitionStep> WorkflowDefinitionSteps => Set<WorkflowDefinitionStep>();
    public DbSet<ApprovalInstance> ApprovalInstances => Set<ApprovalInstance>();
    public DbSet<ApprovalStep> ApprovalSteps => Set<ApprovalStep>();
    public DbSet<ApprovalDecision> ApprovalDecisions => Set<ApprovalDecision>();
    public DbSet<ApprovalAssignment> ApprovalAssignments => Set<ApprovalAssignment>();
    public DbSet<WorkflowCommand> WorkflowCommands => Set<WorkflowCommand>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<PaymentStatement> PaymentStatements => Set<PaymentStatement>();
    public DbSet<PaymentStatementLine> PaymentStatementLines => Set<PaymentStatementLine>();
    public DbSet<PaymentCancellationRequest> PaymentCancellationRequests => Set<PaymentCancellationRequest>();
    public DbSet<PriceList> PriceLists => Set<PriceList>();
    public DbSet<VolumeAssignment> VolumeAssignments => Set<VolumeAssignment>();
    public DbSet<VolumeEntry> VolumeEntries => Set<VolumeEntry>();
    public DbSet<SigningSession> SigningSessions => Set<SigningSession>();
    public DbSet<SigningCallbackReceipt> SigningCallbackReceipts => Set<SigningCallbackReceipt>();
    public DbSet<DocumentIssuance> DocumentIssuances => Set<DocumentIssuance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("citext");
        modelBuilder.ConfigureWorkflow();
        modelBuilder.ConfigurePayments();
        modelBuilder.ConfigurePricing();
        modelBuilder.ConfigureContractChanges();
        modelBuilder.ConfigureSigning();

        modelBuilder.Entity<Conversation>(entity =>
        {
            entity.HasKey(conversation => conversation.Id);
            entity.Property(conversation => conversation.CreatedAtUtc).IsRequired();
            entity.HasMany(conversation => conversation.Messages)
                .WithOne().HasForeignKey(message => message.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Role).HasMaxLength(16).IsRequired();
            entity.Property(message => message.Content).IsRequired();
            entity.Property(message => message.CreatedAtUtc).IsRequired();
            entity.Property(message => message.Position).IsRequired();
            entity.HasIndex(message => new { message.ConversationId, message.Position }).IsUnique();
        });

        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.HasKey(account => account.Id);
            entity.Property(account => account.UserName).HasColumnType("citext").HasMaxLength(100).IsRequired();
            entity.Property(account => account.Email).HasColumnType("citext").HasMaxLength(254).IsRequired();
            entity.Property(account => account.FullName).HasMaxLength(200).IsRequired();
            entity.Property(account => account.CitizenId).HasMaxLength(12).IsRequired();
            entity.Property(account => account.PhoneNumber).HasMaxLength(10).IsRequired();
            entity.Property(account => account.PasswordHash).IsRequired();
            entity.HasIndex(account => account.UserName).IsUnique();
            entity.HasIndex(account => account.Email).IsUnique();
            entity.HasIndex(account => account.CitizenId).IsUnique();
            entity.HasIndex(account => account.PhoneNumber).IsUnique();
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_UserAccounts_UserName_NoAt", "\"UserName\" NOT LIKE '%@%'");
                table.HasCheckConstraint("CK_UserAccounts_CitizenId", "\"CitizenId\" ~ '^[0-9]{12}$'");
                table.HasCheckConstraint("CK_UserAccounts_PhoneNumber", "\"PhoneNumber\" ~ '^[0-9]{10}$'");
                table.HasCheckConstraint("CK_UserAccounts_Email", "position('@' in \"Email\") > 1");
            });
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(role => role.Id);
            entity.Property(role => role.Code).HasMaxLength(50).IsRequired();
            entity.Property(role => role.Name).HasMaxLength(120).IsRequired();
            entity.Property(role => role.Description).HasMaxLength(500).IsRequired();
            entity.HasIndex(role => role.Code).IsUnique();
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasKey(permission => permission.Id);
            entity.Property(permission => permission.Code).HasMaxLength(80).IsRequired();
            entity.Property(permission => permission.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(permission => permission.Code).IsUnique();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(link => new { link.UserAccountId, link.RoleId });
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(link => link.UserAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Role>().WithMany().HasForeignKey(link => link.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(link => link.RoleId);
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(link => new { link.RoleId, link.PermissionId });
            entity.HasOne<Role>().WithMany().HasForeignKey(link => link.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Permission>().WithMany().HasForeignKey(link => link.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(link => link.PermissionId);
        });

        modelBuilder.Entity<AuthSession>(entity =>
        {
            entity.HasKey(session => session.Id);
            entity.Property(session => session.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(session => session.Kind).HasMaxLength(16).IsRequired();
            entity.HasIndex(session => session.TokenHash).IsUnique();
            entity.HasIndex(session => new { session.UserAccountId, session.ExpiresAtUtc });
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(session => session.UserAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_AuthSessions_TokenHash", "\"TokenHash\" ~ '^[0-9A-F]{64}$'");
                table.HasCheckConstraint("CK_AuthSessions_Kind", "\"Kind\" IN ('Normal', 'Restricted')");
                table.HasCheckConstraint("CK_AuthSessions_Expiry", "\"ExpiresAtUtc\" > \"CreatedAtUtc\"");
                table.HasCheckConstraint("CK_AuthSessions_RestrictedNotRemembered", "\"Kind\" <> 'Restricted' OR NOT \"Remembered\"");
            });
        });

        modelBuilder.Entity<AuditRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.Property(record => record.Action).HasMaxLength(100).IsRequired();
            entity.Property(record => record.TargetType).HasMaxLength(40).IsRequired();
            entity.Property(record => record.BeforeJson).HasColumnType("jsonb");
            entity.Property(record => record.AfterJson).HasColumnType("jsonb");
            entity.Property(record => record.Reason).HasMaxLength(1000);
            entity.HasIndex(record => new { record.TargetAccountId, record.OccurredAtUtc });
            entity.HasIndex(record => new { record.TargetType, record.TargetId, record.OccurredAtUtc });
            entity.HasIndex(record => new { record.ActorAccountId, record.OccurredAtUtc });
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(record => record.ActorAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(record => record.TargetAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table => table.HasCheckConstraint("CK_AuditRecords_TargetType", "\"TargetType\" <> ''"));
        });

        modelBuilder.Entity<CodeSequence>(entity =>
        {
            entity.HasKey(sequence => new { sequence.Prefix, sequence.Year });
            entity.Property(sequence => sequence.Prefix).HasMaxLength(10).IsRequired();
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(customer => customer.Id);
            entity.Property(customer => customer.Code).HasMaxLength(20).IsRequired();
            entity.Property(customer => customer.Name).HasMaxLength(200).IsRequired();
            entity.Property(customer => customer.TaxCode).HasMaxLength(50).IsRequired();
            entity.Property(customer => customer.Address).HasMaxLength(500);
            entity.Property(customer => customer.Representative).HasMaxLength(200);
            entity.Property(customer => customer.ContactEmail).HasMaxLength(254);
            entity.Property(customer => customer.ContactPhone).HasMaxLength(30);
            entity.Property(customer => customer.Status).HasMaxLength(12).IsRequired();
            entity.HasIndex(customer => customer.Code).IsUnique();
            entity.HasIndex(customer => customer.TaxCode).IsUnique();
            entity.HasIndex(customer => new { customer.OwnerAccountId, customer.CreatedAtUtc });
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(customer => customer.OwnerAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Customers_Status", "\"Status\" IN ('Active', 'Suspended')");
                table.HasCheckConstraint("CK_Customers_TaxCode", "\"TaxCode\" <> ''");
            });
        });

        modelBuilder.Entity<Currency>(entity =>
        {
            entity.HasKey(currency => currency.Code);
            entity.Property(currency => currency.Code).HasMaxLength(3).IsRequired();
            entity.Property(currency => currency.Name).HasMaxLength(100).IsRequired();
            entity.HasData(
                new Currency { Code = "VND", Name = "Việt Nam đồng", IsActive = true },
                new Currency { Code = "USD", Name = "Đô la Mỹ", IsActive = true },
                new Currency { Code = "EUR", Name = "Euro", IsActive = true });
        });

        modelBuilder.Entity<Contract>(entity =>
        {
            entity.HasKey(contract => contract.Id);
            entity.Property(contract => contract.Code).HasMaxLength(20).IsRequired();
            entity.Property(contract => contract.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(contract => contract.PaymentTerms).HasMaxLength(4000).IsRequired();
            entity.Property(contract => contract.ServiceTerms).HasMaxLength(4000).IsRequired();
            entity.Property(contract => contract.Status).HasMaxLength(20).IsRequired();
            entity.HasIndex(contract => contract.Code).IsUnique();
            entity.HasIndex(contract => contract.RevisedFromId).IsUnique();
            entity.HasOne<Contract>().WithMany().HasForeignKey(contract => contract.RevisedFromId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(contract => contract.CustomerId);
            entity.HasIndex(contract => new { contract.OwnerAccountId, contract.CreatedAtUtc });
            entity.HasOne<Customer>().WithMany().HasForeignKey(contract => contract.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(contract => contract.OwnerAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Currency>().WithMany().HasForeignKey(contract => contract.CurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Contracts_Value", "\"Value\" > 0");
                table.HasCheckConstraint("CK_Contracts_PaymentPeriods", "\"PaymentPeriods\" > 0");
                table.HasCheckConstraint("CK_Contracts_Dates", "\"StartDate\" <= \"EndDate\"");
                table.HasCheckConstraint("CK_Contracts_Status",
                    "\"Status\" IN ('Draft', 'RevisionRequested', 'Submitted', 'Rejected', 'Approved', 'Active', 'Cancelled', 'Expired')");
            });
        });

        modelBuilder.Entity<ContractAttachment>(entity =>
        {
            entity.HasKey(file => file.Id);
            entity.Property(file => file.FileName).HasMaxLength(255).IsRequired();
            entity.Property(file => file.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(file => file.StorageKey).HasMaxLength(32).IsRequired();
            // Rejected revisions get separate metadata referencing the same immutable PDF.
            entity.HasIndex(file => file.StorageKey);
            entity.HasIndex(file => new { file.ContractId, file.RemovedAtUtc });
            entity.HasOne<Contract>().WithMany().HasForeignKey(file => file.ContractId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(file => file.UploadedByAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(file => file.RemovedByAccountId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table => table.HasCheckConstraint("CK_ContractAttachments_Size", "\"SizeBytes\" > 0 AND \"SizeBytes\" <= 10485760"));
        });
    }
}
