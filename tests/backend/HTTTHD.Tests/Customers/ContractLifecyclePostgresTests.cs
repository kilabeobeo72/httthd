using System.Net;
using System.Text;
using System.Text.Json;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Tests.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Customers;

public sealed class ContractLifecyclePostgresTests
{
    [PostgresFact]
    public Task Rejected_contract_copies_PDF_once_with_independent_file_metadata() => ApiHarness.WithApiAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        await WorkflowApiTests.PublishAsync(api, await api.LoginAsync("admin"));
        var id = await WorkflowApiTests.ContractAsync(api, owner);
        var pdf = Encoding.ASCII.GetBytes("%PDF-1.7\nOriginal");
        var source = await api.CallMultipartAsync(HttpMethod.Post, $"/api/contracts/{id}/attachments",
            owner, "original.pdf", "application/pdf", pdf);
        Assert.Equal(HttpStatusCode.Created, source.Status);
        var submitted = await Submit(api, $"/api/contracts/{id}", owner, 2);
        Assert.Equal("Rejected", (await Decide(api, submitted, reviewer, "Reject", "Bổ sung điều khoản")).Str("status"));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/revisions", reviewer)).Status);

        var revision = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/revisions", owner);
        var retry = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/revisions", owner);
        Assert.Equal(HttpStatusCode.OK, revision.Status);
        Assert.Equal(revision.Str("id"), retry.Str("id"));
        Assert.Equal("Draft", revision.Str("status"));
        Assert.Equal(id, revision.Body.GetProperty("revisedFrom").GetProperty("id").GetString());
        var sourceDetail = await api.CallAsync(HttpMethod.Get, $"/api/contracts/{id}", owner);
        Assert.NotEqual(sourceDetail.Str("code"), revision.Str("code"));
        Assert.Equal(revision.Str("id"), sourceDetail.Body.GetProperty("revisedBy").GetProperty("id").GetString());
        var newPath = $"/api/contracts/{revision.Str("id")}/attachments";
        var copied = (await api.CallAsync(HttpMethod.Get, newPath, owner)).Body.EnumerateArray().Single();
        var copiedId = copied.GetProperty("id").GetGuid();
        Assert.NotEqual(source.Str("id"), copiedId.ToString());
        Assert.Equal(pdf, (await api.DownloadAsync($"{newPath}/{copiedId}", owner)).Bytes);
        Assert.Equal(HttpStatusCode.NotFound, (await api.CallAsync(HttpMethod.Get, $"/api/contracts/{revision.Str("id")}", reviewer)).Status);
        Assert.Equal(HttpStatusCode.NoContent, (await api.CallAsync(HttpMethod.Delete, $"{newPath}/{copiedId}", owner)).Status);
        Assert.Equal(pdf, (await api.DownloadAsync($"/api/contracts/{id}/attachments/{source.Str("id")}", owner)).Bytes);
    });

    [PostgresFact]
    public Task Activation_and_cancellation_use_Vietnamese_business_dates_and_write_audit_once()
    {
        var clock = new ContractTestClock();
        return ApiHarness.WithApiAsync(async api =>
        {
            var owner = await api.LoginAsync("sales1");
            var admin = await api.LoginAsync("admin");
            await WorkflowApiTests.PublishAsync(api, admin);
            var id = await CreateContract(api, owner, new(2026, 12, 26), new(2026, 12, 31));
            var reviewer = await api.LoginAsync("sales2");
            var approved = await Decide(api, await Submit(api, $"/api/contracts/{id}", owner, 1), reviewer, "Approve");
            Assert.Equal("Approved", approved.Str("status"));
            var lifecycle = new ContractLifecycleService(api.Db, new(api.Db), new AuditWriter(api.Db, clock), clock);
            await lifecycle.AdvanceAsync(Guid.Parse(id), default);
            Assert.Equal("Approved", await Status(api, id));
            clock.Now = new DateTimeOffset(2026, 12, 25, 17, 0, 0, TimeSpan.Zero);
            await lifecycle.AdvanceAsync(Guid.Parse(id), default);
            api.Db.ChangeTracker.Clear();
            await lifecycle.AdvanceAsync(Guid.Parse(id), default);
            Assert.Equal("Active", await Status(api, id));

            var bodId = await AddRole(api, "sales2", "BOD");
            await Publish(api, admin, ContractChange.Cancellation, ("BOD", bodId));
            var cancellation = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{id}/cancellations", owner,
                new { requestedDate = "2026-12-26", reason = "Kết thúc hợp tác" }, idempotencyKey: Key());
            Assert.Equal(HttpStatusCode.OK, cancellation.Status);
            var round = await Submit(api, $"/api/contract-cancellations/{cancellation.Str("id")}", owner, 1);
            Assert.Equal("Approved", (await Decide(api, round, reviewer, "Approve")).Str("status"));
            Assert.Equal("Active", await Status(api, id));

            clock.Now = clock.Now.AddDays(1);
            api.Db.ChangeTracker.Clear();
            await lifecycle.AdvanceAsync(Guid.Parse(id), default);
            api.Db.ChangeTracker.Clear();
            await lifecycle.AdvanceAsync(Guid.Parse(id), default);
            Assert.Equal("Cancelled", await Status(api, id));
            var changes = await api.Db.AuditRecords.Where(row => row.TargetId == Guid.Parse(id))
                .Select(row => row.Action).ToListAsync();
            Assert.Single(changes, action => action == "CONTRACT_ACTIVATED");
            Assert.Single(changes, action => action == "CONTRACT_CANCELLED");
            var terms = new EffectiveContractTermsService(api.Db);
            Assert.True((await terms.ReadAsync(Guid.Parse(id), new(2026, 12, 26), default)).IsEffective);
            Assert.False((await terms.ReadAsync(Guid.Parse(id), new(2026, 12, 27), default)).IsEffective);
        }, testClock: clock);
    }

    internal static string Key() => Guid.NewGuid().ToString();

    internal static async Task<string> CreateContract(ApiHarness.ApiContext api, string owner, DateOnly from, DateOnly to)
    {
        var customer = await api.CallAsync(HttpMethod.Post, "/api/customers", owner,
            new { name = "Khách hàng Gói A", taxCode = Guid.NewGuid().ToString("N") });
        var draft = await api.CallAsync(HttpMethod.Post, "/api/contracts", owner, new
        {
            customerId = customer.Str("id"), startDate = from, endDate = to, value = 1000000, currencyCode = "VND",
            paymentTerms = "30 ngày", serviceTerms = "Kho bãi", paymentPeriods = 3
        });
        Assert.Equal(HttpStatusCode.Created, draft.Status);
        return draft.Str("id")!;
    }

    internal static async Task<JsonElement> Submit(ApiHarness.ApiContext api, string route, string owner, int version)
    {
        var result = await api.CallAsync(HttpMethod.Post, $"{route}/submit", owner, new { documentVersion = version },
            idempotencyKey: Key());
        Assert.Equal(HttpStatusCode.OK, result.Status);
        return result.Body;
    }

    internal static Task<ApiHarness.ApiResult> Decide(ApiHarness.ApiContext api, JsonElement round, string reviewer,
        string action, string? reason = null) => api.CallAsync(HttpMethod.Post,
            $"/api/approvals/{round.GetProperty("id").GetGuid()}/decisions", reviewer, new
            {
                stepId = round.GetProperty("steps").EnumerateArray()
                    .Single(step => step.GetProperty("status").GetString() == "Current").GetProperty("id").GetGuid(),
                documentVersion = round.GetProperty("documentVersion").GetInt32(),
                instanceVersion = round.GetProperty("version").GetInt32(), action, reason
            }, idempotencyKey: Key());

    internal static async Task<Guid> AddRole(ApiHarness.ApiContext api, string username, string roleCode)
    {
        var accountId = await api.Db.UserAccounts.Where(row => row.UserName == username).Select(row => row.Id).SingleAsync();
        var roleId = await api.Db.Roles.Where(row => row.Code == roleCode).Select(row => row.Id).SingleAsync();
        api.Db.UserRoles.Add(new() { UserAccountId = accountId, RoleId = roleId });
        await api.Db.SaveChangesAsync();
        return accountId;
    }

    internal static async Task Publish(ApiHarness.ApiContext api, string admin, string type, params (string Role, Guid Actor)[] steps)
    {
        var roleIds = await api.Db.Roles.ToDictionaryAsync(row => row.Code, row => row.Id);
        var result = await api.CallAsync(HttpMethod.Post, "/api/workflow/definitions", admin, new
        {
            documentType = type, name = "Gói A", steps = steps.Select((step, index) => new
            {
                order = index + 1, name = step.Role, roleId = roleIds[step.Role], assigneeId = step.Actor
            })
        });
        Assert.Equal(HttpStatusCode.Created, result.Status);
        Assert.Equal(HttpStatusCode.OK, (await api.CallAsync(HttpMethod.Post,
            $"/api/workflow/definitions/{result.Str("id")}/publish", admin,
            new { version = result.Body.GetProperty("rowVersion").GetInt32() })).Status);
    }

    private static Task<string> Status(ApiHarness.ApiContext api, string id) =>
        api.Db.Contracts.Where(row => row.Id == Guid.Parse(id)).Select(row => row.Status).SingleAsync();

    internal sealed class ContractTestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 25, 16, 59, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
    }
}
