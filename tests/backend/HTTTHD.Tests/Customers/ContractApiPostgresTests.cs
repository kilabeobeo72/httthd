using System.Net;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Customers;

using static HTTTHD.Tests.Customers.ApiHarness;

// US-03 over HTTP against PostgreSQL. Set HTTTHD_TEST_POSTGRES to run (CI sets it).
// Acceptance IDs: docs/requirements/us03/rules-acceptance.md.
public sealed class ContractApiPostgresTests
{
    private static object Body(string customerId, object? value = null, string currency = "VND", int? version = null,
        string? startDate = null, string? endDate = null, object? periods = null) => new
    {
        customerId, startDate = startDate ?? "2026-01-01", endDate = endDate ?? "2026-12-31", value = value ?? 5000000,
        currencyCode = currency, paymentTerms = "30 ngày", serviceTerms = "Bảo trì", paymentPeriods = periods ?? 4, version
    };

    private static async Task<string> NewCustomerAsync(ApiContext api, string cookie, string taxCode = "100") =>
        (await api.CallAsync(HttpMethod.Post, "/api/customers", cookie,
            new { name = "Công ty " + taxCode, taxCode })).Str("id")!;

    [PostgresFact]
    public async Task RoutesNeedASessionThePermissionAndAnAllowedOrigin() // CTR-AC-05
    {
        await WithApiAsync(async api =>
        {
            var sales = await api.LoginAsync("sales1");
            var nobody = await api.LoginAsync("nobody");
            var customer = await NewCustomerAsync(api, sales);

            Assert.Equal(HttpStatusCode.Unauthorized, (await api.CallAsync(HttpMethod.Get, "/api/contracts", null)).Status);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await api.CallAsync(HttpMethod.Post, "/api/contracts", null, Body(customer))).Status);
            Assert.Equal(HttpStatusCode.Unauthorized, (await api.CallAsync(HttpMethod.Get, "/api/currencies", null)).Status);
            Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Get, "/api/contracts", nobody)).Status);
            Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Get, "/api/currencies", nobody)).Status);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await api.CallAsync(HttpMethod.Post, "/api/contracts", nobody, Body(customer))).Status);
            var csrf = await api.CallAsync(HttpMethod.Post, "/api/contracts", sales, Body(customer), "https://evil.example");
            Assert.Equal("CSRF_ORIGIN_INVALID", csrf.Str("code"));
            Assert.Equal(0, await api.Db.Contracts.CountAsync());
        });
    }

    [PostgresFact]
    public async Task AdminReadsEverythingButCannotCreateOrEdit() // CTR-AC-05, role matrix
    {
        await WithApiAsync(async api =>
        {
            var sales = await api.LoginAsync("sales1");
            var admin = await api.LoginAsync("admin");
            var customer = await NewCustomerAsync(api, sales);
            var contract = await api.CallAsync(HttpMethod.Post, "/api/contracts", sales, Body(customer));
            Assert.Equal(HttpStatusCode.Created, contract.Status);
            var id = contract.Str("id");

            Assert.Equal(1, (await api.CallAsync(HttpMethod.Get, "/api/contracts", admin)).Body.GetProperty("totalCount").GetInt32());
            Assert.Equal(HttpStatusCode.OK, (await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}", admin)).Status);
            Assert.Equal(HttpStatusCode.OK, (await api.CallAsync(HttpMethod.Get, "/api/currencies", admin)).Status);
            Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Post, "/api/contracts", admin, Body(customer))).Status);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await api.CallAsync(HttpMethod.Put, $"/api/contracts/{id}", admin, Body(customer, version: 1))).Status);
        });
    }

    [PostgresFact]
    public async Task OwnerCreatesAndEditsDraftWithContractErrorCodes() // CTR-AC-01, 02, 03
    {
        await WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var customer = await NewCustomerAsync(api, owner);

            var currencies = await api.CallAsync(HttpMethod.Get, "/api/currencies", owner);
            Assert.Equal(new[] { "EUR", "USD", "VND" }, currencies.Body.EnumerateArray().Select(c => c.GetProperty("code").GetString()).ToArray());

            var created = await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, Body(customer, currency: "usd"));
            Assert.Equal(HttpStatusCode.Created, created.Status);
            Assert.Equal("no-store", created.CacheControl);
            Assert.Matches(@"^HD-\d{4}-000001$", created.Str("code")!);
            Assert.Equal("Draft", created.Str("status"));
            Assert.Equal("USD", created.Str("currencyCode"));
            Assert.Equal("2026-01-01", created.Str("startDate"));
            Assert.Equal(5000000, created.Body.GetProperty("value").GetInt64());
            Assert.False(created.Body.GetProperty("onHold").GetBoolean());
            var id = created.Str("id");

            foreach (var (body, field, code) in new[]
            {
                (Body(customer, value: 10.5), "value", "NOT_INTEGER"),
                (Body(customer, value: 0), "value", "MUST_BE_POSITIVE"),
                (Body(customer, currency: "JPY"), "currencyCode", "UNSUPPORTED"),
                (Body(customer, periods: 0), "paymentPeriods", "MUST_BE_POSITIVE"),
                (Body(customer, startDate: "2026-06-01", endDate: "2026-01-01"), "endDate", "BEFORE_START"),
                (Body(Guid.NewGuid().ToString()), "customerId", "NOT_FOUND")
            })
            {
                var rejected = await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, body);
                Assert.Equal(HttpStatusCode.BadRequest, rejected.Status);
                Assert.Equal("INVALID_INPUT", rejected.Str("code"));
                Assert.Equal(code, rejected.Field(field));
            }
            Assert.Equal(1, await api.Db.Contracts.CountAsync());

            var updated = await api.CallAsync(HttpMethod.Put, $"/api/contracts/{id}", owner,
                Body(customer, value: 7000000, version: 1));
            Assert.Equal(HttpStatusCode.OK, updated.Status);
            Assert.Equal(7000000, updated.Body.GetProperty("value").GetInt64());
            Assert.Equal(2, updated.Body.GetProperty("version").GetInt32());

            var otherCustomer = await NewCustomerAsync(api, owner, "200");
            var moved = await api.CallAsync(HttpMethod.Put, $"/api/contracts/{id}", owner, Body(otherCustomer, version: 2));
            Assert.Equal("IMMUTABLE", moved.Field("customerId"));
            var stale = await api.CallAsync(HttpMethod.Put, $"/api/contracts/{id}", owner, Body(customer, version: 1));
            Assert.Equal(HttpStatusCode.Conflict, stale.Status);
            Assert.Equal("CONCURRENT_UPDATE", stale.Str("code"));
        });
    }

    [PostgresFact]
    public async Task OtherStaffSeeAndChangeNothingOfSomeoneElsesContract() // CTR-AC-05
    {
        await WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var other = await api.LoginAsync("sales2");
            var customer = await NewCustomerAsync(api, owner);
            var id = (await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, Body(customer))).Str("id");

            var list = await api.CallAsync(HttpMethod.Get, "/api/contracts", other);
            Assert.Equal(0, list.Body.GetProperty("totalCount").GetInt32());
            Assert.Empty(list.Items());
            foreach (var attempt in new[]
            {
                await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}", other),
                await api.CallAsync(HttpMethod.Put, $"/api/contracts/{id}", other, Body(customer, value: 1, version: 1)),
                await api.CallAsync(HttpMethod.Get, $"/api/contracts/{Guid.NewGuid()}", other)
            })
            {
                Assert.Equal(HttpStatusCode.NotFound, attempt.Status);
                Assert.Equal("CONTRACT_NOT_FOUND", attempt.Str("code"));
            }
            var foreignCustomer = await api.CallAsync(HttpMethod.Post, "/api/contracts", other, Body(customer));
            Assert.Equal("NOT_FOUND", foreignCustomer.Field("customerId"));
            Assert.Equal(1, await api.Db.Contracts.CountAsync());
        });
    }

    [PostgresFact]
    public async Task SuspendedCustomerBlocksNewAndEditedContractsAndShowsTheHold() // CTR-AC-07, CUS-AC-07
    {
        await WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var customer = await NewCustomerAsync(api, owner);
            var id = (await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, Body(customer))).Str("id");
            Assert.Equal(HttpStatusCode.OK,
                (await api.CallAsync(HttpMethod.Post, $"/api/customers/{customer}/suspend", owner, new { reason = "Nợ" })).Status);

            var detail = await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}", owner);
            Assert.Equal(HttpStatusCode.OK, detail.Status);
            Assert.True(detail.Body.GetProperty("onHold").GetBoolean());
            Assert.Equal("Draft", detail.Str("status"));
            var created = await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, Body(customer));
            Assert.Equal(HttpStatusCode.BadRequest, created.Status);
            Assert.Equal("CUSTOMER_SUSPENDED", created.Field("customerId"));
            var edited = await api.CallAsync(HttpMethod.Put, $"/api/contracts/{id}", owner, Body(customer, value: 1, version: 1));
            Assert.Equal(HttpStatusCode.Conflict, edited.Status);
            Assert.Equal("CUSTOMER_SUSPENDED", edited.Str("code"));

            await api.CallAsync(HttpMethod.Post, $"/api/customers/{customer}/reactivate", owner, new { reason = "Đã trả" });
            Assert.False((await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}", owner)).Body.GetProperty("onHold").GetBoolean());
            Assert.Equal(HttpStatusCode.OK,
                (await api.CallAsync(HttpMethod.Put, $"/api/contracts/{id}", owner, Body(customer, value: 1, version: 1))).Status);
        });
    }

    [PostgresFact]
    public async Task NonEditableStatusReturnsContractNotEditable() // CTR-AC-04
    {
        await WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var customer = await NewCustomerAsync(api, owner);
            var id = (await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, Body(customer))).Str("id");
            await api.Db.Contracts.ExecuteUpdateAsync(set => set.SetProperty(c => c.Status, "Approved"));
            api.Db.ChangeTracker.Clear(); // the shared context still tracks the contract as Draft

            var response = await api.CallAsync(HttpMethod.Put, $"/api/contracts/{id}", owner, Body(customer, value: 1, version: 1));

            Assert.Equal(HttpStatusCode.Conflict, response.Status);
            Assert.Equal("CONTRACT_NOT_EDITABLE", response.Str("code"));
            Assert.Equal(5000000, (await api.Db.Contracts.AsNoTracking().SingleAsync()).Value);
        });
    }

    private static readonly byte[] PdfBytes = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\nhello");

    [PostgresFact]
    public async Task PdfRoutesUploadDownloadReplaceAndRemoveWithContractCodes() // CTR-AC-06, 09, 10
    {
        await WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var other = await api.LoginAsync("sales2");
            var admin = await api.LoginAsync("admin");
            var nobody = await api.LoginAsync("nobody");
            var customer = await NewCustomerAsync(api, owner);
            var contract = (await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, Body(customer))).Str("id");
            var root = $"/api/contracts/{contract}/attachments";

            Assert.Equal(HttpStatusCode.Unauthorized,
                (await api.CallMultipartAsync(HttpMethod.Post, root, null, "a.pdf", "application/pdf", PdfBytes)).Status);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await api.CallMultipartAsync(HttpMethod.Post, root, nobody, "a.pdf", "application/pdf", PdfBytes)).Status);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await api.CallMultipartAsync(HttpMethod.Post, root, admin, "a.pdf", "application/pdf", PdfBytes)).Status);
            var csrf = await api.CallMultipartAsync(HttpMethod.Post, root, owner, "a.pdf", "application/pdf", PdfBytes, "https://evil.example");
            Assert.Equal("CSRF_ORIGIN_INVALID", csrf.Str("code"));
            Assert.Equal(HttpStatusCode.NotFound,
                (await api.CallMultipartAsync(HttpMethod.Post, root, other, "a.pdf", "application/pdf", PdfBytes)).Status);

            var uploaded = await api.CallMultipartAsync(HttpMethod.Post, root, owner, "hop dong.pdf", "application/pdf", PdfBytes);
            Assert.Equal(HttpStatusCode.Created, uploaded.Status);
            Assert.Equal("hop dong.pdf", uploaded.Str("fileName"));
            Assert.Equal(PdfBytes.Length, uploaded.Body.GetProperty("sizeBytes").GetInt64());
            // Nothing about where the bytes live is ever exposed.
            Assert.DoesNotContain("storage", uploaded.Body.GetRawText(), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("path", uploaded.Body.GetRawText(), StringComparison.OrdinalIgnoreCase);
            var fileId = uploaded.Str("id");

            var fake = await api.CallMultipartAsync(HttpMethod.Post, root, owner, "x.pdf", "application/pdf", [0x50, 0x4B, 3, 4]);
            Assert.Equal(HttpStatusCode.BadRequest, fake.Status);
            Assert.Equal("INVALID_FILE", fake.Str("code"));
            Assert.Equal("NOT_PDF", fake.Field("file"));
            Assert.Equal("EMPTY", (await api.CallMultipartAsync(HttpMethod.Post, root, owner, "x.pdf", "application/pdf", [])).Field("file"));
            Assert.Equal("MISSING", (await api.CallMultipartAsync(HttpMethod.Post, root, owner, null, null, null)).Field("file"));

            var list = await api.CallAsync(HttpMethod.Get, root, owner);
            Assert.Single(list.Body.EnumerateArray());
            Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Get, root, other)).Status);

            foreach (var viewer in new[] { owner, admin })
            {
                var download = await api.DownloadAsync($"{root}/{fileId}", viewer);
                Assert.Equal(HttpStatusCode.OK, download.Status);
                Assert.Equal(PdfBytes, download.Bytes);
                Assert.Equal("application/pdf", download.ContentType);
                Assert.Equal("hop dong.pdf", download.FileName);
                Assert.Equal("no-store", download.CacheControl);
            }
            Assert.Equal(HttpStatusCode.NotFound, (await api.DownloadAsync($"{root}/{fileId}", other)).Status);
            Assert.Equal(HttpStatusCode.Unauthorized, (await api.DownloadAsync($"{root}/{fileId}", null)).Status);

            var replaced = await api.CallMultipartAsync(HttpMethod.Put, $"{root}/{fileId}", owner, "v2.pdf", "application/pdf", PdfBytes);
            Assert.Equal(HttpStatusCode.OK, replaced.Status);
            Assert.Equal("v2.pdf", replaced.Str("fileName"));
            var missing = await api.CallMultipartAsync(HttpMethod.Put, $"{root}/{fileId}", owner, "v3.pdf", "application/pdf", PdfBytes);
            Assert.Equal(HttpStatusCode.NotFound, missing.Status);
            Assert.Equal("ATTACHMENT_NOT_FOUND", missing.Str("code"));

            var newId = replaced.Str("id");
            Assert.Equal(HttpStatusCode.NoContent, (await api.CallAsync(HttpMethod.Delete, $"{root}/{newId}", owner)).Status);
            Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Delete, $"{root}/{newId}", owner)).Status);
            Assert.Empty((await api.CallAsync(HttpMethod.Get, root, owner)).Body.EnumerateArray());
            Assert.Equal(2, await api.Db.ContractAttachments.CountAsync()); // history kept
        });
    }

    [PostgresFact]
    public async Task EleventhPdfAndSuspendedCustomerAreRefusedWith409() // CTR-AC-06, 08
    {
        await WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var customer = await NewCustomerAsync(api, owner);
            var contract = (await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, Body(customer))).Str("id");
            var root = $"/api/contracts/{contract}/attachments";
            for (var i = 0; i < 10; i++)
                Assert.Equal(HttpStatusCode.Created,
                    (await api.CallMultipartAsync(HttpMethod.Post, root, owner, $"f{i}.pdf", "application/pdf", PdfBytes)).Status);

            var eleventh = await api.CallMultipartAsync(HttpMethod.Post, root, owner, "f10.pdf", "application/pdf", PdfBytes);
            Assert.Equal(HttpStatusCode.Conflict, eleventh.Status);
            Assert.Equal("ATTACHMENT_LIMIT", eleventh.Str("code"));

            await api.CallAsync(HttpMethod.Post, $"/api/customers/{customer}/suspend", owner, new { });
            var blocked = await api.CallMultipartAsync(HttpMethod.Post, root, owner, "late.pdf", "application/pdf", PdfBytes);
            Assert.Equal("CUSTOMER_SUSPENDED", blocked.Str("code"));
            Assert.Equal(10, await api.Db.ContractAttachments.CountAsync());
        });
    }
}
