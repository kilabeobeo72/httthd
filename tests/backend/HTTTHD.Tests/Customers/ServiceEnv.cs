using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HTTTHD.Tests.Customers;

/// <summary>
/// Service-level test environment over a throwaway PostgreSQL database with an admin and two sales owners.
/// Every service call gets its own DbContext, like one HTTP request, so concurrent calls really race.
/// </summary>
internal sealed class ServiceEnv(string connectionString, Guid admin, Guid owner1, Guid owner2)
{
    private static readonly IdentityBootstrapOptions Bootstrap =
        new("admin", "admin@example.com", "System Admin", "123456789012", "0123456789", "StrongPass1");

    public Guid Admin { get; } = admin;
    public Guid Owner1 { get; } = owner1;
    public Guid Owner2 { get; } = owner2;

    public AppDbContext NewContext() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(connectionString).Options);

    // A fresh context per call, like one HTTP request, so concurrent calls really race in the database.
    public CustomerService Customers()
    {
        var db = NewContext();
        return new CustomerService(db, new RecordScopeService(db), new CodeSequenceService(db), TimeProvider.System);
    }

    public ContractService Contracts()
    {
        var db = NewContext();
        return new ContractService(db, new RecordScopeService(db), new CodeSequenceService(db), TimeProvider.System);
    }

    public ContractAttachmentService Attachments(IContractFileStore store)
    {
        var db = NewContext();
        return new ContractAttachmentService(db, new RecordScopeService(db), store, TimeProvider.System);
    }

    public async Task<Guid> NewCustomerAsync(Guid owner, string taxCode = "111")
    {
        var created = await Customers().CreateAsync(owner,
            new CustomerInput("Công ty " + taxCode, taxCode, null, null, null, null));
        Assert.Equal(CustomerOutcome.Success, created.Outcome);
        return created.Value!.Id;
    }

    public async Task SetStatusAsync(Guid contractId, string status)
    {
        await using var db = NewContext();
        await db.Contracts.Where(c => c.Id == contractId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Status, status));
    }

    public async Task SetEndDateAsync(Guid contractId, DateOnly end)
    {
        await using var db = NewContext();
        await db.Contracts.Where(c => c.Id == contractId)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.StartDate, end.AddDays(-30)).SetProperty(c => c.EndDate, end));
    }

    public static async Task RunAsync(Func<ServiceEnv, Task> run)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")) { Database = "postgres" };
        var name = "httthd_contracts_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(connection.ConnectionString);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin))
            await create.ExecuteNonQueryAsync();
        try
        {
            connection.Database = name;
            connection.Pooling = false;
            await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(connection.ConnectionString).Options);
            await db.Database.MigrateAsync();
            await new IdentitySeeder(db).SeedAsync(Bootstrap);
            var adminId = (await db.UserAccounts.AsNoTracking().SingleAsync(a => a.IsBootstrapAdmin)).Id;
            var owner1 = AddAccount(db, "sales1", 1);
            var owner2 = AddAccount(db, "sales2", 2);
            await db.SaveChangesAsync();
            await run(new ServiceEnv(connection.ConnectionString, adminId, owner1, owner2));
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private static Guid AddAccount(AppDbContext db, string userName, int serial)
    {
        var account = new UserAccount
        {
            Id = Guid.NewGuid(), UserName = userName, Email = userName + "@example.com", FullName = userName,
            CitizenId = $"0000000006{serial:00}", PhoneNumber = $"00000006{serial:00}", PasswordHash = "x",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        db.UserAccounts.Add(account);
        return account.Id;
    }
}
