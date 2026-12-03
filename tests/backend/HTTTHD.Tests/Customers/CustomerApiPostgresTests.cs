using System.Net;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Customers;

using static HTTTHD.Tests.Customers.ApiHarness;

// US-01 over HTTP against PostgreSQL: status codes, error codes and permission/scope behaviour.
// Set HTTTHD_TEST_POSTGRES to run (CI sets it). Acceptance IDs: docs/requirements/us01/rules-acceptance.md.
public sealed class CustomerApiPostgresTests
{
    [PostgresFact]
    public async Task RoutesNeedASessionThePermissionAndAnAllowedOrigin() // CUS-AC-06
    {
        await WithApiAsync(async api =>
        {
            var viewer = await api.LoginAsync("nobody"); // no role, so no customer permission
            var sales = await api.LoginAsync("sales1");

            Assert.Equal(HttpStatusCode.Unauthorized, (await api.CallAsync(HttpMethod.Get, "/api/customers", null)).Status);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await api.CallAsync(HttpMethod.Post, "/api/customers", null, Body("A", "1"))).Status);
            var noPermission = await api.CallAsync(HttpMethod.Get, "/api/customers", viewer);
            Assert.Equal(HttpStatusCode.Forbidden, noPermission.Status);
            Assert.Equal("FORBIDDEN", noPermission.Str("code"));
            Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Post, "/api/customers", viewer, Body("A", "1"))).Status);

            var foreignOrigin = await api.CallAsync(HttpMethod.Post, "/api/customers", sales, Body("A", "1"), "https://evil.example");
            Assert.Equal(HttpStatusCode.Forbidden, foreignOrigin.Status);
            Assert.Equal("CSRF_ORIGIN_INVALID", foreignOrigin.Str("code"));
            Assert.Equal(0, await api.Db.Customers.CountAsync());
            Assert.Equal(0, await api.Db.AuditRecords.CountAsync(a => a.Action.StartsWith("CUSTOMER_")));
        });
    }

    [PostgresFact]
    public async Task AdminCanReadEverythingButNotWrite() // CUS-AC-03, CUS-AC-06
    {
        await WithApiAsync(async api =>
        {
            var sales = await api.LoginAsync("sales1");
            var admin = await api.LoginAsync("admin");
            var created = await api.CallAsync(HttpMethod.Post, "/api/customers", sales, Body("Của sales", "100"));
            var id = created.Str("id");

            Assert.Equal(1, (await api.CallAsync(HttpMethod.Get, "/api/customers", admin)).Body.GetProperty("totalCount").GetInt32());
            Assert.Equal(HttpStatusCode.OK, (await api.CallAsync(HttpMethod.Get, $"/api/customers/{id}", admin)).Status);
            Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Post, "/api/customers", admin, Body("X", "200"))).Status);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await api.CallAsync(HttpMethod.Put, $"/api/customers/{id}", admin, Body("X", "100", version: 1))).Status);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await api.CallAsync(HttpMethod.Post, $"/api/customers/{id}/suspend", admin, new { })).Status);
            Assert.Equal("Active", (await api.Db.Customers.AsNoTracking().SingleAsync()).Status);
        });
    }

    [PostgresFact]
    public async Task OtherStaffSeeAndChangeNothingOfSomeoneElsesCustomer() // CUS-AC-05
    {
        await WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var other = await api.LoginAsync("sales2");
            var id = (await api.CallAsync(HttpMethod.Post, "/api/customers", owner, Body("Của sales1", "100"))).Str("id");

            var list = await api.CallAsync(HttpMethod.Get, "/api/customers", other);
            Assert.Equal(HttpStatusCode.OK, list.Status);
            Assert.Equal(0, list.Body.GetProperty("totalCount").GetInt32());
            Assert.Empty(list.Items());
            foreach (var attempt in new[]
            {
                await api.CallAsync(HttpMethod.Get, $"/api/customers/{id}", other),
                await api.CallAsync(HttpMethod.Put, $"/api/customers/{id}", other, Body("Hack", "100", version: 1)),
                await api.CallAsync(HttpMethod.Post, $"/api/customers/{id}/suspend", other, new { }),
                await api.CallAsync(HttpMethod.Post, $"/api/customers/{id}/reactivate", other, new { reason = "x" }),
                await api.CallAsync(HttpMethod.Get, $"/api/customers/{Guid.NewGuid()}", other)
            })
            {
                Assert.Equal(HttpStatusCode.NotFound, attempt.Status);
                Assert.Equal("CUSTOMER_NOT_FOUND", attempt.Str("code"));
            }
            var stored = await api.Db.Customers.AsNoTracking().SingleAsync();
            Assert.Equal("Của sales1", stored.Name);
            Assert.Equal("Active", stored.Status);
            Assert.Equal(1, stored.Version);
        });
    }

    [PostgresFact]
    public async Task OwnerLifecycleReturnsContractStatusAndErrorCodes() // CUS-AC-01, 02, 04, 09
    {
        await WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");

            var created = await api.CallAsync(HttpMethod.Post, "/api/customers", owner, Body("Công ty A", " 0123 456 789 "));
            Assert.Equal(HttpStatusCode.Created, created.Status);
            Assert.Equal("no-store", created.CacheControl);
            Assert.Equal("0123456789", created.Str("taxCode"));
            Assert.Equal("Active", created.Str("status"));
            Assert.Equal("sales1", created.Str("ownerUserName"));
            Assert.Matches(@"^KH-\d{4}-000001$", created.Str("code")!);
            var id = created.Str("id");

            var invalid = await api.CallAsync(HttpMethod.Post, "/api/customers", owner, new { name = " ", taxCode = "" });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.Status);
            Assert.Equal("INVALID_INPUT", invalid.Str("code"));
            Assert.Equal("REQUIRED", invalid.Field("name"));
            Assert.Equal("REQUIRED", invalid.Field("taxCode"));
            var duplicate = await api.CallAsync(HttpMethod.Post, "/api/customers", owner, Body("Khác", "01234 56789"));
            Assert.Equal(HttpStatusCode.Conflict, duplicate.Status);
            Assert.Equal("DUPLICATE_FIELD", duplicate.Str("code"));
            Assert.Equal("DUPLICATE", duplicate.Field("taxCode"));

            var noVersion = await api.CallAsync(HttpMethod.Put, $"/api/customers/{id}", owner, Body("Mới", "0123456789"));
            Assert.Equal("REQUIRED", noVersion.Field("version"));
            var stale = await api.CallAsync(HttpMethod.Put, $"/api/customers/{id}", owner, Body("Mới", "0123456789", version: 7));
            Assert.Equal(HttpStatusCode.Conflict, stale.Status);
            Assert.Equal("CONCURRENT_UPDATE", stale.Str("code"));
            var updated = await api.CallAsync(HttpMethod.Put, $"/api/customers/{id}", owner, Body("Tên mới", "0123456789", version: 1));
            Assert.Equal(HttpStatusCode.OK, updated.Status);
            Assert.Equal("Tên mới", updated.Str("name"));
            Assert.Equal(2, updated.Body.GetProperty("version").GetInt32());

            var suspended = await api.CallAsync(HttpMethod.Post, $"/api/customers/{id}/suspend", owner, new { reason = "Nợ" });
            Assert.Equal(HttpStatusCode.OK, suspended.Status);
            Assert.Equal("Suspended", suspended.Str("status"));
            var again = await api.CallAsync(HttpMethod.Post, $"/api/customers/{id}/suspend", owner, new { });
            Assert.Equal(HttpStatusCode.Conflict, again.Status);
            Assert.Equal("STATE_CONFLICT", again.Str("code"));
            Assert.Equal("Suspended", (await api.CallAsync(HttpMethod.Get, $"/api/customers/{id}", owner)).Str("status"));

            var noReason = await api.CallAsync(HttpMethod.Post, $"/api/customers/{id}/reactivate", owner, new { });
            Assert.Equal(HttpStatusCode.BadRequest, noReason.Status);
            Assert.Equal("REQUIRED", noReason.Field("reason"));
            var active = await api.CallAsync(HttpMethod.Post, $"/api/customers/{id}/reactivate", owner, new { reason = "Đã trả" });
            Assert.Equal("Active", active.Str("status"));
            Assert.Equal(HttpStatusCode.Conflict,
                (await api.CallAsync(HttpMethod.Post, $"/api/customers/{id}/reactivate", owner, new { reason = "Lần 2" })).Status);

            var filtered = await api.CallAsync(HttpMethod.Get, "/api/customers?status=suspended", owner);
            Assert.Empty(filtered.Items());
            Assert.Equal(HttpStatusCode.BadRequest, (await api.CallAsync(HttpMethod.Get, "/api/customers?status=zzz", owner)).Status);
            var found = await api.CallAsync(HttpMethod.Get, "/api/customers?search=T%C3%AAn", owner);
            Assert.Equal("Tên mới", Assert.Single(found.Items()).GetProperty("name").GetString());

            // The audit lookup shows exactly this customer's history.
            var actions = await api.Db.AuditRecords.AsNoTracking()
                .Where(a => a.TargetId == Guid.Parse(id!)).OrderBy(a => a.OccurredAtUtc).Select(a => a.Action).ToListAsync();
            Assert.Equal(new[] { "CUSTOMER_CREATE", "CUSTOMER_UPDATE", "CUSTOMER_SUSPEND", "CUSTOMER_REACTIVATE" }, actions);
        });
    }

    private static object Body(string name, string taxCode, int? version = null) => new
    {
        name, taxCode, address = "1 Lê Lợi", representative = "Nguyễn A", contactEmail = "a@example.com",
        contactPhone = "0901234567", version
    };
}
