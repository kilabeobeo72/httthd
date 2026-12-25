using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Api.Pricing;

public static class PricingConfiguration
{
    public static void ConfigurePricing(this ModelBuilder model)
    {
        model.Entity<PriceList>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Code).HasMaxLength(30).IsRequired();
            entity.Property(row => row.ServiceCode).HasMaxLength(80).IsRequired();
            entity.Property(row => row.ServiceName).HasMaxLength(200).IsRequired();
            entity.Property(row => row.Unit).HasMaxLength(40).IsRequired();
            entity.Property(row => row.Status).HasMaxLength(24).IsRequired();
            entity.Property(row => row.UnitPrice).HasPrecision(20, 6);
            entity.Property(row => row.TaxRate).HasPrecision(5, 2);
            entity.HasIndex(row => row.Code).IsUnique();
            entity.HasIndex(row => new { row.ContractId, row.ServiceCode, row.EffectiveFrom, row.EffectiveTo });
            entity.HasIndex(row => new { row.CustomerId, row.ServiceCode, row.EffectiveFrom, row.EffectiveTo });
            entity.HasOne<Customer>().WithMany().HasForeignKey(row => row.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Contract>().WithMany().HasForeignKey(row => row.ContractId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.OwnerAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PriceList>().WithMany().HasForeignKey(row => row.SupersedesId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_PriceLists_Scope", "(\"CustomerId\" IS NOT NULL OR \"ContractId\" IS NOT NULL)");
                table.HasCheckConstraint("CK_PriceLists_Dates", "\"EffectiveFrom\" <= \"EffectiveTo\"");
                table.HasCheckConstraint("CK_PriceLists_Price", "\"UnitPrice\" >= 0 AND \"TaxRate\" >= 0 AND \"TaxRate\" <= 100");
                table.HasCheckConstraint("CK_PriceLists_Status", "\"Status\" IN ('Draft','Submitted','Approved','Rejected','RevisionRequested','Superseded')");
            });
        });

        model.Entity<VolumeAssignment>(entity =>
        {
            entity.HasKey(row => new { row.ContractId, row.AccountId });
            entity.HasOne<Contract>().WithMany().HasForeignKey(row => row.ContractId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<VolumeEntry>(entity =>
        {
            entity.HasKey(row => row.Id);
            entity.Property(row => row.Code).HasMaxLength(30).IsRequired();
            entity.Property(row => row.ServiceCode).HasMaxLength(80).IsRequired();
            entity.Property(row => row.ServiceName).HasMaxLength(200).IsRequired();
            entity.Property(row => row.Unit).HasMaxLength(40).IsRequired();
            entity.Property(row => row.Quantity).HasPrecision(20, 6);
            entity.Property(row => row.Status).HasMaxLength(16).IsRequired();
            entity.Property(row => row.SourceDocument).HasMaxLength(200);
            entity.HasIndex(row => new { row.ContractId, row.ServiceCode, row.PeriodStart, row.PeriodEnd });
            entity.HasIndex(row => new { row.Status, row.PeriodStart, row.PeriodEnd });
            entity.HasIndex(row => row.Code).IsUnique();
            entity.HasOne<Contract>().WithMany().HasForeignKey(row => row.ContractId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Customer>().WithMany().HasForeignKey(row => row.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(row => row.OwnerAccountId).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_VolumeEntries_Dates", "\"PeriodStart\" <= \"PeriodEnd\"");
                table.HasCheckConstraint("CK_VolumeEntries_Quantity", "\"Quantity\" >= 0");
                table.HasCheckConstraint("CK_VolumeEntries_Status", "\"Status\" IN ('Draft','Confirmed','Locked')");
            });
        });
    }
}
