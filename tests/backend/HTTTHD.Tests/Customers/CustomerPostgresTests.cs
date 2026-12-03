using System.Text.Json;
using HTTTHD.Api.Common;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HTTTHD.Tests.Customers;

// US-01 against PostgreSQL. Set HTTTHD_TEST_POSTGRES to run (CI sets it).
// Acceptance IDs refer to docs/requirements/us01/rules-acceptance.md.
public sealed class CustomerPostgresTests
{
    private static readonly IdentityBootstrapOptions Bootstrap =
        new("admin", "admin@example.com", "System Admin", "123456789012", "0123456789", "StrongPass1");

    private static CustomerInput Input(string name = "Công ty A", string tax = "0123456789") =>
        new(name, tax, "1 Lê Lợi", "Nguyễn A", "a@example.com", "0901234567");

    [PostgresFact]
    public async Task CreateIssuesSequentialCodesStoresTaxCodeAsTextAndAudits() // CUS-AC-01
    {
        await WithDatabaseAsync(async env =>
        {
            var first = await env.Service().CreateAsync(env.Owner1, Input(tax: " 0123 456 789 "));
            var second = await env.Service().CreateAsync(env.Owner1, Input("B", "0999"));

            Assert.Equal(CustomerOutcome.Success, first.Outcome);
            var year = DateTimeOffset.UtcNow.Year;
            Assert.Equal($"KH-{year}-000001", first.Value!.Code);
            Assert.Equal($"KH-{year}-000002", second.Value!.Code);
            Assert.Equal("0123456789", first.Value.TaxCode);
            Assert.Equal(CustomerStatus.Active, first.Value.Status);
            Assert.Equal(env.Owner1, first.Value.OwnerAccountId);
            Assert.NotEqual(Guid.Empty, first.Value.Id);

            await using var db = env.NewContext();
            var stored = await db.Customers.AsNoTracking().SingleAsync(c => c.Id == first.Value.Id);
            Assert.Equal("0123456789", stored.TaxCode);
            var audit = await db.AuditRecords.AsNoTracking()
                .SingleAsync(a => a.TargetId == first.Value.Id && a.Action == "CUSTOMER_CREATE");
            Assert.Equal("Customer", audit.TargetType);
            Assert.Equal(env.Owner1, audit.ActorAccountId);
            Assert.Null(audit.BeforeJson);
            Assert.Contains("0123456789", audit.AfterJson);
        });
    }

    [PostgresFact]
    public async Task InvalidAndDuplicateTaxCodeAreRejectedWithoutDataOrAudit() // CUS-AC-02
    {
        await WithDatabaseAsync(async env =>
        {
            await env.Service().CreateAsync(env.Owner1, Input(tax: "0123456789"));
            await using var before = env.NewContext();
            var customers = await before.Customers.CountAsync();
            var audits = await before.AuditRecords.CountAsync();

            var missing = await env.Service().CreateAsync(env.Owner1, new CustomerInput(null, "  ", null, null, null, null));
            var duplicate = await env.Service().CreateAsync(env.Owner2, Input("Khác", "01234 56789"));

            Assert.Equal(CustomerOutcome.InvalidInput, missing.Outcome);
            Assert.Equal("REQUIRED", missing.Fields!["name"]);
            Assert.Equal("REQUIRED", missing.Fields["taxCode"]);
            Assert.Equal(CustomerOutcome.Duplicate, duplicate.Outcome);
            Assert.Equal("DUPLICATE", duplicate.Fields!["taxCode"]);
            await using var after = env.NewContext();
            Assert.Equal(customers, await after.Customers.CountAsync());
            Assert.Equal(audits, await after.AuditRecords.CountAsync());
        });
    }

    [PostgresFact]
    public async Task ConcurrentCreatesWithSameTaxCodeLeaveOneRecordOneAuditAndNoCodeGap() // CUS-AC-08
    {
        await WithDatabaseAsync(async env =>
        {
            var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(i =>
                env.Service().CreateAsync(i % 2 == 0 ? env.Owner1 : env.Owner2, Input(tax: "777"))));

            Assert.Equal(1, results.Count(r => r.Outcome == CustomerOutcome.Success));
            Assert.Equal(5, results.Count(r => r.Outcome == CustomerOutcome.Duplicate));
            await using var db = env.NewContext();
            Assert.Equal(1, await db.Customers.CountAsync(c => c.TaxCode == "777"));
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action == "CUSTOMER_CREATE"));

            // The rolled-back attempts must not burn numbers: the next customer is still number 2.
            var next = await env.Service().CreateAsync(env.Owner1, Input("Mới", "888"));
            Assert.EndsWith("-000002", next.Value!.Code);
        });
    }

    [PostgresFact]
    public async Task ListAndDetailApplyScopeBeforeSearchCountAndPaging() // CUS-AC-03, CUS-AC-05
    {
        await WithDatabaseAsync(async env =>
        {
            for (var i = 1; i <= 3; i++) await env.Service().CreateAsync(env.Owner1, Input($"Alpha {i}", $"10{i}"));
            await env.Service().CreateAsync(env.Owner2, Input("Alpha của người khác", "201"));
            var foreign = (await env.Service().CreateAsync(env.Owner2, Input("Beta", "202"))).Value!;

            var own = await env.Service().ListAsync(env.Owner1, new CustomerListQuery(1, 2, "alpha", null));
            Assert.Equal(3, own.Page!.TotalCount);
            Assert.Equal(2, own.Page.Items.Count);
            Assert.All(own.Page.Items, item => Assert.Equal(env.Owner1, item.OwnerAccountId));

            var admin = await env.Service().ListAsync(env.Admin, new CustomerListQuery(1, 50, null, null));
            Assert.Equal(5, admin.Page!.TotalCount);

            var byTax = await env.Service().ListAsync(env.Owner1, new CustomerListQuery(1, 20, " 10 2 ", null));
            Assert.Equal("Alpha 2", Assert.Single(byTax.Page!.Items).Name);

            Assert.Equal(CustomerOutcome.NotFound, (await env.Service().GetAsync(env.Owner1, foreign.Id)).Outcome);
            Assert.Equal(CustomerOutcome.NotFound, (await env.Service().GetAsync(env.Owner1, Guid.NewGuid())).Outcome);
            Assert.Equal(CustomerOutcome.Success, (await env.Service().GetAsync(env.Admin, foreign.Id)).Outcome);
            var beyond = await env.Service().ListAsync(env.Owner1, new CustomerListQuery(int.MaxValue, 100, null, null));
            Assert.Empty(beyond.Page!.Items);
            var bad = await env.Service().ListAsync(env.Owner1, new CustomerListQuery(1, 20, null, "weird"));
            Assert.Equal("INVALID_VALUE", bad.Errors!["status"]);
        });
    }

    [PostgresFact]
    public async Task OwnerUpdatesWithAuditStaleVersionAndOthersAreRejected() // CUS-AC-04, CUS-AC-05
    {
        await WithDatabaseAsync(async env =>
        {
            var created = (await env.Service().CreateAsync(env.Owner1, Input())).Value!;

            var stale = await env.Service().UpdateAsync(env.Owner1, created.Id, 99, Input("Mới"));
            var noVersion = await env.Service().UpdateAsync(env.Owner1, created.Id, null, Input("Mới"));
            var stranger = await env.Service().UpdateAsync(env.Owner2, created.Id, 1, Input("Hack"));
            var admin = await env.Service().UpdateAsync(env.Admin, created.Id, 1, Input("Hack"));
            var duplicateOther = await env.Service().CreateAsync(env.Owner1, Input("Khác", "555"));
            var clash = await env.Service().UpdateAsync(env.Owner1, created.Id, 1, Input("Mới", "555"));
            Assert.Equal(CustomerOutcome.ConcurrentUpdate, stale.Outcome);
            Assert.Equal("REQUIRED", noVersion.Fields!["version"]);
            Assert.Equal(CustomerOutcome.NotFound, stranger.Outcome);
            Assert.Equal(CustomerOutcome.Forbidden, admin.Outcome);
            Assert.Equal(CustomerOutcome.Duplicate, clash.Outcome);
            Assert.Equal(CustomerOutcome.Success, duplicateOther.Outcome);

            var updated = await env.Service().UpdateAsync(env.Owner1, created.Id, 1, Input("Tên mới"));
            Assert.Equal("Tên mới", updated.Value!.Name);
            Assert.Equal(2, updated.Value.Version);
            Assert.Equal(created.Code, updated.Value.Code);

            var unchanged = await env.Service().UpdateAsync(env.Owner1, created.Id, 2, Input("Tên mới"));
            Assert.Equal(2, unchanged.Value!.Version);

            await using var db = env.NewContext();
            var audit = await db.AuditRecords.AsNoTracking()
                .SingleAsync(a => a.TargetId == created.Id && a.Action == "CUSTOMER_UPDATE");
            Assert.Contains("Công ty A", audit.BeforeJson);
            Assert.Contains("Tên mới", audit.AfterJson);
            Assert.Equal("Tên mới", (await db.Customers.AsNoTracking().SingleAsync(c => c.Id == created.Id)).Name);
        });
    }

    [PostgresFact]
    public async Task SuspendThenReactivateFollowRulesAndAudit() // CUS-AC-04, CUS-AC-05, CUS-AC-09
    {
        await WithDatabaseAsync(async env =>
        {
            var id = (await env.Service().CreateAsync(env.Owner1, Input())).Value!.Id;

            Assert.Equal(CustomerOutcome.StateConflict, (await env.Service().ReactivateAsync(env.Owner1, id, "lý do")).Outcome);
            Assert.Equal(CustomerOutcome.NotFound, (await env.Service().SuspendAsync(env.Owner2, id, null)).Outcome);
            var suspended = await env.Service().SuspendAsync(env.Owner1, id, "  Nợ quá hạn ");
            Assert.Equal(CustomerStatus.Suspended, suspended.Value!.Status);
            Assert.Equal(CustomerOutcome.StateConflict, (await env.Service().SuspendAsync(env.Owner1, id, null)).Outcome);

            // A suspended customer is still readable and its information can still be edited (UC01-04).
            Assert.Equal(CustomerStatus.Suspended, (await env.Service().GetAsync(env.Owner1, id)).Value!.Status);
            var edited = await env.Service().UpdateAsync(env.Owner1, id, suspended.Value.Version, Input("Sửa khi tạm ngưng"));
            Assert.Equal(CustomerStatus.Suspended, edited.Value!.Status);

            Assert.Equal("REQUIRED", (await env.Service().ReactivateAsync(env.Owner1, id, "  ")).Fields!["reason"]);
            Assert.Equal("TOO_LONG", (await env.Service().ReactivateAsync(env.Owner1, id, new string('x', 501))).Fields!["reason"]);
            Assert.Equal(CustomerOutcome.NotFound, (await env.Service().ReactivateAsync(env.Owner2, id, "x")).Outcome);
            var active = await env.Service().ReactivateAsync(env.Owner1, id, "Đã thanh toán");
            Assert.Equal(CustomerStatus.Active, active.Value!.Status);
            Assert.Equal(CustomerOutcome.StateConflict, (await env.Service().ReactivateAsync(env.Owner1, id, "lần hai")).Outcome);

            await using var db = env.NewContext();
            var actions = await db.AuditRecords.AsNoTracking().Where(a => a.TargetId == id)
                .OrderBy(a => a.OccurredAtUtc).Select(a => a.Action).ToListAsync();
            Assert.Equal(new[] { "CUSTOMER_CREATE", "CUSTOMER_SUSPEND", "CUSTOMER_UPDATE", "CUSTOMER_REACTIVATE" }, actions);
            var reactivate = await db.AuditRecords.AsNoTracking().SingleAsync(a => a.Action == "CUSTOMER_REACTIVATE");
            Assert.Equal("Đã thanh toán", reactivate.Reason);
            Assert.Equal("Suspended", JsonDocument.Parse(reactivate.BeforeJson!).RootElement.GetProperty("status").GetString());
            Assert.Equal("Active", JsonDocument.Parse(reactivate.AfterJson!).RootElement.GetProperty("status").GetString());
        });
    }

    [PostgresFact]
    public async Task ConcurrentSuspendsWriteExactlyOneEvent() // CUS-AC-08
    {
        await WithDatabaseAsync(async env =>
        {
            var id = (await env.Service().CreateAsync(env.Owner1, Input())).Value!.Id;

            var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => env.Service().SuspendAsync(env.Owner1, id, null)));

            Assert.Equal(1, results.Count(r => r.Outcome == CustomerOutcome.Success));
            Assert.Equal(5, results.Count(r => r.Outcome == CustomerOutcome.StateConflict));
            await using var db = env.NewContext();
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action == "CUSTOMER_SUSPEND"));
        });
    }

    [PostgresFact]
    public async Task ConcurrentUpdatesWithSameVersionAllowOnlyOne() // UC01-04: no silent overwrite
    {
        await WithDatabaseAsync(async env =>
        {
            var created = (await env.Service().CreateAsync(env.Owner1, Input())).Value!;

            var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(i =>
                env.Service().UpdateAsync(env.Owner1, created.Id, 1, Input($"Tên {i}"))));

            Assert.Equal(1, results.Count(r => r.Outcome == CustomerOutcome.Success));
            Assert.Equal(3, results.Count(r => r.Outcome == CustomerOutcome.ConcurrentUpdate));
            await using var db = env.NewContext();
            Assert.Equal(1, await db.AuditRecords.CountAsync(a => a.Action == "CUSTOMER_UPDATE"));
        });
    }

    private sealed class Env(string connectionString, Guid admin, Guid owner1, Guid owner2)
    {
        public Guid Admin { get; } = admin;
        public Guid Owner1 { get; } = owner1;
        public Guid Owner2 { get; } = owner2;

        public AppDbContext NewContext() => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString).Options);

        // Every call gets its own context, like one HTTP request, so concurrent calls really race in the database.
        public CustomerService Service()
        {
            var db = NewContext();
            return new CustomerService(db, new RecordScopeService(db), new CodeSequenceService(db), TimeProvider.System);
        }
    }

    private static async Task WithDatabaseAsync(Func<Env, Task> run)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")) { Database = "postgres" };
        var name = "httthd_customers_" + Guid.NewGuid().ToString("N");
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
            await run(new Env(connection.ConnectionString, adminId, owner1, owner2));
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
            CitizenId = $"0000000004{serial:00}", PhoneNumber = $"00000004{serial:00}", PasswordHash = "x",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        db.UserAccounts.Add(account);
        return account.Id;
    }
}
