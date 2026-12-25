using HTTTHD.Api.Common;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Workflow;
using HTTTHD.Tests.Workflow;
using Microsoft.EntityFrameworkCore;

namespace HTTTHD.Tests.Payments;

public sealed class PaymentConcurrencyTests
{
    [PostgresFact]
    public Task Concurrent_replacement_and_cancellation_open_one_change_request() => PaymentApiTests.RunAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var approved = await PaymentLifecycleTests.CreateApprovedAsync(api, owner, reviewer, admin);
        var id = approved.GetProperty("documentId").GetGuid();
        var actor = await api.Db.UserAccounts.Where(row => row.UserName == "sales1").Select(row => row.Id).SingleAsync();
        await using var first = WorkflowOutboxTests.Context(api.Db);
        await using var second = WorkflowOutboxTests.Context(api.Db);
        async Task<bool> Change(AppDbContext db, bool cancel)
        {
            var service = Service(db);
            try
            {
                var input = new PaymentChangeInput(4, "Sửa sai sau duyệt");
                if (cancel) await service.CancelAsync(actor, id, Guid.NewGuid(), input, default);
                else await service.AdjustAsync(actor, id, Guid.NewGuid(), input, default);
                return true;
            }
            catch (WorkflowException error) when (error.Status == 409) { return false; }
        }
        Assert.Single(await Task.WhenAll(Change(first, false), Change(second, true)), success => success);
        var original = await api.Db.PaymentStatements.AsNoTracking().SingleAsync(row => row.Id == id);
        Assert.NotNull(original.OpenChangeId);
        Assert.Equal(5, original.Version);
        Assert.Equal(.17m, original.Total);
        Assert.Equal(2, await api.Db.PaymentStatements.CountAsync() + await api.Db.PaymentCancellationRequests.CountAsync());
        Assert.Equal(1, await api.Db.AuditRecords.CountAsync(row => row.Action == "PAYMENT_CHANGE_OPENED"));
    });

    private static PaymentService Service(AppDbContext db)
    {
        var clock = TimeProvider.System;
        return new(db, new PaymentDocumentStore(db, new RecordScopeService(db), new PermissionService(db)),
            new UnavailableBillingSource(), new CodeSequenceService(db), new AuditWriter(db, clock), clock, new(db));
    }
}
