using HTTTHD.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Identity;

public sealed class IdentityDatabaseTests
{
    private static AppDbContext CreateContext(string connectionString =
        "Host=localhost;Database=not_used;Username=not_used;Password=not_used") =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);

    [Fact]
    public void IdentityModelContainsAccountRolesPermissionsSessionsAndAudit()
    {
        using var db = CreateContext();

        var entityNames = db.Model.GetEntityTypes().Select(entity => entity.ClrType.Name).ToHashSet();

        Assert.Contains("UserAccount", entityNames);
        Assert.Contains("Role", entityNames);
        Assert.Contains("Permission", entityNames);
        Assert.Contains("UserRole", entityNames);
        Assert.Contains("RolePermission", entityNames);
        Assert.Contains("AuthSession", entityNames);
        Assert.Contains("AuditRecord", entityNames);
        Assert.Contains("Conversation", entityNames);
        Assert.Contains("ChatMessage", entityNames);
    }

    [Fact]
    public void IdentityMigrationIsRegistered()
    {
        using var db = CreateContext();

        Assert.Contains(db.Database.GetMigrations(), name => name.EndsWith("_AddIdentitySchema"));
    }
}
