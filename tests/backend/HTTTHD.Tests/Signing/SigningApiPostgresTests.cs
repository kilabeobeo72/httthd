using System.Net;
using System.Text;
using System.Text.Json;
using HTTTHD.Api.Data;
using HTTTHD.Api.Signing;
using HTTTHD.Api.Workflow;
using HTTTHD.Tests.Customers;
using HTTTHD.Tests.Payments;
using HTTTHD.Tests.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HTTTHD.Tests.Signing;

public sealed class SigningApiPostgresTests
{
    private static async Task<Guid> CreateAndApproveContractAsync(ApiHarness.ApiContext api, string owner, string admin, string reviewer)
    {
        var contractId = Guid.Parse(await WorkflowApiTests.ContractAsync(api, owner));
        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\ncontract content\n%%EOF");
        var upload = await api.CallMultipartAsync(HttpMethod.Post, $"/api/contracts/{contractId}/attachments",
            owner, "contract.pdf", "application/pdf", pdfBytes);
        Assert.Equal(HttpStatusCode.Created, upload.Status);

        await WorkflowApiTests.PublishAsync(api, admin, 1);
        var submit = await api.CallAsync(HttpMethod.Post, $"/api/contracts/{contractId}/submit", owner,
            new { documentVersion = 2 }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, submit.Status);

        var instanceId = submit.Body.GetProperty("id").GetGuid();
        var step1Id = submit.Body.GetProperty("steps")[0].GetProperty("id").GetGuid();

        var d1 = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/decisions", reviewer,
            new { stepId = step1Id, action = "Approve", documentVersion = 3, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, d1.Status);
        Assert.Equal("Approved", d1.Str("status"));
        return contractId;
    }

    private static async Task<bool> DispatchNextOutboxAsync(ApiHarness.ApiContext api, DateTimeOffset? at = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(api.Db.Database.GetConnectionString()!)
            .Options;
        await using var db = new AppDbContext(options);
        var clock = new FixedClock(at ?? DateTimeOffset.UtcNow);
        var audit = new HTTTHD.Api.Identity.Audit.AuditWriter(db, clock);
        var scopeService = new HTTTHD.Api.Common.RecordScopeService(db);
        var permService = new HTTTHD.Api.Identity.Authorization.PermissionService(db);
        var store = new SigningDocumentStore(db, permService, audit);
        var provider = new MockESignProvider(new MockESignOptions());
        var svc = new SigningService(
            db,
            store,
            scopeService,
            new HTTTHD.Api.Common.CodeSequenceService(db),
            new HTTTHD.Api.Contracts.LocalContractFileStore(Path.Combine(Path.GetTempPath(), "httthd-signing-tests")),
            provider,
            audit,
            clock);
        var consumer = new SigningOutboxConsumer(svc);
        var dispatcher = new WorkflowOutboxDispatcher(db, [consumer], clock, Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkflowOutboxDispatcher>.Instance);
        return await dispatcher.DispatchOneAsync(CancellationToken.None);
    }

    [PostgresFact]
    public Task Enforces_permissions_eligibility_and_full_async_signing_to_issuance_flow() => ApiHarness.WithApiAsync(async api =>
    {
        var sales1 = await api.LoginAsync("sales1");
        var sales2 = await api.LoginAsync("sales2");
        var accounting = await api.LoginAsync("accounting1");
        var admin = await api.LoginAsync("admin");
        var nobody = await api.LoginAsync("nobody");

        // Draft contract cannot be sent for signing.
        var draftId = Guid.Parse(await WorkflowApiTests.ContractAsync(api, sales1));
        var draftReq = await api.CallAsync(HttpMethod.Post, "/api/signing-sessions", accounting,
            new { documentType = "Contract", documentId = draftId, signerName = "Nguyen Van A", signerEmail = "a@example.com" },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Conflict, draftReq.Status);
        Assert.Equal("DOCUMENT_NOT_APPROVED", draftReq.Str("code"));

        // Approve a contract.
        var contractId = await CreateAndApproveContractAsync(api, sales1, admin, sales2);

        // Unauthorized / missing ESIGN_REQUEST permission checks.
        Assert.Equal(HttpStatusCode.Forbidden, (await api.CallAsync(HttpMethod.Get, "/api/signing-sessions", nobody)).Status);
        var salesReq = await api.CallAsync(HttpMethod.Post, "/api/signing-sessions", sales1,
            new { documentType = "Contract", documentId = contractId, signerName = "Nguyen Van A", signerEmail = "a@example.com" },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Forbidden, salesReq.Status);

        // ACCOUNTING (has ESIGN_REQUEST + CONTRACT_VIEW) requests signing idempotently.
        var createKey = Guid.NewGuid().ToString();
        var body = new { documentType = "Contract", documentId = contractId, signerName = "Giam doc A", signerEmail = "director@example.com" };
        var created = await api.CallAsync(HttpMethod.Post, "/api/signing-sessions", accounting, body, idempotencyKey: createKey);
        Assert.Equal(HttpStatusCode.Created, created.Status);
        Assert.Equal("WaitingToSend", created.Str("status"));
        var sessionId = created.Body.GetProperty("id").GetGuid();

        var replayedCreate = await api.CallAsync(HttpMethod.Post, "/api/signing-sessions", accounting, body, idempotencyKey: createKey);
        Assert.Equal(HttpStatusCode.Created, replayedCreate.Status);
        Assert.Equal(sessionId, replayedCreate.Body.GetProperty("id").GetGuid());

        // Duplicate request while active fails with 409.
        var dupActive = await api.CallAsync(HttpMethod.Post, "/api/signing-sessions", accounting, body, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Conflict, dupActive.Status);
        Assert.Equal("SIGNING_ALREADY_ACTIVE", dupActive.Str("code"));

        // Outbox dispatches asynchronously -> Signing.
        Assert.True(await DispatchNextOutboxAsync(api));
        var dispatched = await api.CallAsync(HttpMethod.Get, $"/api/signing-sessions/{sessionId}", accounting);
        Assert.Equal("Signing", dispatched.Str("status"));
        var txId = dispatched.Str("externalTransactionId");
        Assert.False(string.IsNullOrWhiteSpace(txId));

        // Issuing before Signed is blocked (F8 rule).
        var earlyIssue = await api.CallAsync(HttpMethod.Post, "/api/issuances", accounting,
            new { signingSessionId = sessionId, notes = "Thử sớm" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Conflict, earlyIssue.Status);
        Assert.Equal("SIGNING_NOT_COMPLETED", earlyIssue.Str("code"));

        // Invalid webhook signature returns 401.
        var webhookPayload = new
        {
            providerCode = "MockESign",
            callbackEventId = "evt-001",
            externalTransactionId = txId,
            outcome = "Signed"
        };
        var rawJson = JsonSerializer.Serialize(webhookPayload);
        var badWebhook = await api.CallAsync(HttpMethod.Post, "/api/signing/webhook", null, webhookPayload);
        Assert.Equal(HttpStatusCode.Unauthorized, badWebhook.Status);

        // Valid webhook HMAC transitions Signing -> Signed; duplicate callback is idempotent.
        var validSig = MockESignProvider.ComputeSignature(rawJson);
        var signed1 = await CallSignedWebhookAsync(api, rawJson, validSig);
        Assert.Equal(HttpStatusCode.OK, signed1.Status);
        Assert.Equal("Signed", signed1.Str("status"));

        var signed2 = await CallSignedWebhookAsync(api, rawJson, validSig);
        Assert.Equal(HttpStatusCode.OK, signed2.Status);
        Assert.Equal("Signed", signed2.Str("status"));
        Assert.Equal(1, await api.Db.AuditRecords.CountAsync(r => r.SigningSessionId == sessionId && r.Action == "SIGNING_COMPLETED"));
        Assert.Equal(1, await api.Db.OutboxMessages.CountAsync(m => m.EventType == "DocumentSigned" && m.DocumentId == contractId));

        // Issue official document (F8 / US-17) and download valid PDF.
        var issued = await api.CallAsync(HttpMethod.Post, "/api/issuances", accounting,
            new { signingSessionId = sessionId, notes = "Phát hành bản chính thức" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, issued.Status);
        var issuanceId = issued.Body.GetProperty("id").GetGuid();
        Assert.StartsWith("PH-", issued.Str("issuanceNumber"));

        var dupIssue = await api.CallAsync(HttpMethod.Post, "/api/issuances", accounting,
            new { signingSessionId = sessionId, notes = "Trùng" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Conflict, dupIssue.Status);
        Assert.Equal("ISSUANCE_ALREADY_EXISTS", dupIssue.Str("code"));

        // Owner (sales1) can look up and download the official issued PDF.
        var listOwner = await api.CallAsync(HttpMethod.Get, "/api/issuances", sales1);
        Assert.Equal(HttpStatusCode.OK, listOwner.Status);
        Assert.Single(listOwner.Items());

        var pdf = await api.DownloadAsync($"/api/issuances/{issuanceId}/download", sales1);
        Assert.Equal(HttpStatusCode.OK, pdf.Status);
        Assert.Equal("application/pdf", pdf.ContentType);
        Assert.StartsWith("%PDF-1.4", Encoding.ASCII.GetString(pdf.Bytes));
    });

    [PostgresFact]
    public Task Outage_preserves_approved_payment_while_retry_and_cancel_recover_signing() => PaymentApiTests.RunAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var approved = await CreateApprovedPaymentAsync(api, owner, reviewer, admin);
        var paymentId = approved.GetProperty("documentId").GetGuid();

        // Grant ESIGN_REQUEST to owner's ACCOUNTING/SALES flow via seeded accounting account? Owner already has ACCOUNTING in PaymentApiTests? Let's check.
        // In PaymentApiTests, GrantAccountingAsync gives ACCOUNTING to sales1 (which includes ESIGN_REQUEST!).
        var transient = await api.CallAsync(HttpMethod.Post, "/api/signing-sessions", owner,
            new { documentType = "PaymentStatement", documentId = paymentId, signerName = "KTT", signerEmail = "ktt+transient-error@example.com" },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, transient.Status);
        var sessionId = transient.Body.GetProperty("id").GetGuid();

        // Provider throws transient error -> Outbox records LastError, session stays WaitingToSend, Payment stays Approved (APR-07).
        Assert.True(await DispatchNextOutboxAsync(api));
        var afterOutage = await api.CallAsync(HttpMethod.Get, $"/api/signing-sessions/{sessionId}", owner);
        Assert.Equal("WaitingToSend", afterOutage.Str("status"));
        var payAfterOutage = await api.CallAsync(HttpMethod.Get, $"/api/payments/{paymentId}", owner);
        Assert.Equal("Approved", payAfterOutage.Str("status"));
        Assert.Equal("WaitingToSend", payAfterOutage.Str("signingStatus"));

        // Cancel WaitingToSend requires reason and syncs PaymentStatement.SigningStatus = Cancelled.
        var badCancel = await api.CallAsync(HttpMethod.Post, $"/api/signing-sessions/{sessionId}/cancel", owner,
            new { version = 1, reason = "   " }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.BadRequest, badCancel.Status);

        var cancelled = await api.CallAsync(HttpMethod.Post, $"/api/signing-sessions/{sessionId}/cancel", owner,
            new { version = 1, reason = "Sai email người nhận ký" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, cancelled.Status);
        Assert.Equal("Cancelled", cancelled.Str("status"));
        var payCancelledSign = await api.CallAsync(HttpMethod.Get, $"/api/payments/{paymentId}", owner);
        Assert.Equal("Cancelled", payCancelledSign.Str("signingStatus"));

        // Create new session with failing dispatch -> Failed -> Retry with valid email -> Signing -> Signed -> Issue.
        var failing = await api.CallAsync(HttpMethod.Post, "/api/signing-sessions", owner,
            new { documentType = "PaymentStatement", documentId = paymentId, signerName = "KTT", signerEmail = "ktt+fail-dispatch@example.com" },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, failing.Status);
        var failId = failing.Body.GetProperty("id").GetGuid();

        var dispatchedFail = await api.CallAsync(HttpMethod.Post, $"/api/signing-sessions/{failId}/dispatch", owner, new { });
        Assert.Equal(HttpStatusCode.OK, dispatchedFail.Status);
        Assert.Equal("Failed", dispatchedFail.Str("status"));
        Assert.False(string.IsNullOrWhiteSpace(dispatchedFail.Str("failureReason")));

        var retried = await api.CallAsync(HttpMethod.Post, $"/api/signing-sessions/{failId}/retry", owner,
            new { version = 2, signerName = "Ke Toan Truong", signerEmail = "ktt@example.com" },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.OK, retried.Status);
        Assert.Equal("WaitingToSend", retried.Str("status"));
        Assert.Equal(2, retried.Body.GetProperty("attemptCount").GetInt32());

        var simSigned = await api.CallAsync(HttpMethod.Post, $"/api/signing-sessions/{failId}/simulate-callback", owner,
            new { version = 3, outcome = "Signed" });
        Assert.Equal(HttpStatusCode.OK, simSigned.Status);
        Assert.Equal("Signed", simSigned.Str("status"));

        var paySigned = await api.CallAsync(HttpMethod.Get, $"/api/payments/{paymentId}", owner);
        Assert.Equal("Signed", paySigned.Str("signingStatus"));
    });

    [PostgresFact]
    public Task PaymentCancellation_approval_cancels_active_signing_session() => PaymentApiTests.RunAsync(async api =>
    {
        var owner = await api.LoginAsync("sales1");
        var reviewer = await api.LoginAsync("sales2");
        var admin = await api.LoginAsync("admin");
        var approved = await CreateApprovedPaymentAsync(api, owner, reviewer, admin);
        var paymentId = approved.GetProperty("documentId").GetGuid();

        var session = await api.CallAsync(HttpMethod.Post, "/api/signing-sessions", owner,
            new { documentType = "PaymentStatement", documentId = paymentId, signerName = "KTT", signerEmail = "ktt@example.com" },
            idempotencyKey: Guid.NewGuid().ToString());
        var sessionId = session.Body.GetProperty("id").GetGuid();
        await api.CallAsync(HttpMethod.Post, $"/api/signing-sessions/{sessionId}/dispatch", owner, new { });

        var cancelReq = await api.CallAsync(HttpMethod.Post, $"/api/payments/{paymentId}/cancellations", owner,
            new { version = 4, reason = "Hủy bảng thanh toán do sai kỳ" }, idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.Created, cancelReq.Status);
        var reqId = cancelReq.Body.GetProperty("id").GetGuid();

        await PaymentApiTests.PublishAsync(api, admin, "PaymentCancellation");
        var sub = await api.CallAsync(HttpMethod.Post, $"/api/payment-cancellations/{reqId}/submit", owner,
            new { documentVersion = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        var instId = sub.Body.GetProperty("id").GetGuid();
        var stepId = sub.Body.GetProperty("steps")[0].GetProperty("id").GetGuid();
        var dec = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instId}/decisions", reviewer,
            new { stepId, action = "Approve", documentVersion = 2, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Approved", dec.Str("status"));

        var afterSession = await api.CallAsync(HttpMethod.Get, $"/api/signing-sessions/{sessionId}", owner);
        Assert.Equal("Cancelled", afterSession.Str("status"));
        var afterPayment = await api.CallAsync(HttpMethod.Get, $"/api/payments/{paymentId}", owner);
        Assert.Equal("Cancelled", afterPayment.Str("status"));
        Assert.Equal("Cancelled", afterPayment.Str("signingStatus"));
    });

    private static async Task<ApiHarness.ApiResult> CallSignedWebhookAsync(ApiHarness.ApiContext api, string rawJson, string signature)
    {
        var httpField = typeof(ApiHarness.ApiContext).GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .First(f => f.FieldType == typeof(HttpClient));
        var http = (HttpClient)httpField.GetValue(api)!;
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/signing/webhook");
        req.Headers.Add("X-ESign-Signature", signature);
        req.Content = new StringContent(rawJson, Encoding.UTF8, "application/json");
        using var res = await http.SendAsync(req);
        var txt = await res.Content.ReadAsStringAsync();
        var json = string.IsNullOrWhiteSpace(txt) ? default : JsonDocument.Parse(txt).RootElement.Clone();
        return new ApiHarness.ApiResult(res.StatusCode, json, null);
    }

    private static async Task<JsonElement> CreateApprovedPaymentAsync(
        ApiHarness.ApiContext api, string owner, string reviewer, string admin)
    {
        var id = await PaymentApiTests.EligibleContractAsync(api, owner);
        await PaymentApiTests.GrantAccountingAsync(api);
        var created = await api.CallAsync(HttpMethod.Post, "/api/payments", owner,
            new { contractId = id, periodStart = "2026-01-01", periodEnd = "2026-01-31" },
            idempotencyKey: Guid.NewGuid().ToString());
        var paymentId = created.Str("id");
        await api.CallAsync(HttpMethod.Post, $"/api/payments/{paymentId}/reconcile", owner,
            new { version = 1 }, idempotencyKey: Guid.NewGuid().ToString());
        await PaymentApiTests.PublishAsync(api, admin, "PaymentStatement");
        var submitted = await api.CallAsync(HttpMethod.Post, $"/api/payments/{paymentId}/submit", owner,
            new { documentVersion = 2 }, idempotencyKey: Guid.NewGuid().ToString());
        var instanceId = submitted.Body.GetProperty("id").GetGuid();
        var stepId = submitted.Body.GetProperty("steps")[0].GetProperty("id").GetGuid();
        var decided = await api.CallAsync(HttpMethod.Post, $"/api/approvals/{instanceId}/decisions", reviewer,
            new { stepId, action = "Approve", documentVersion = 3, instanceVersion = 1 },
            idempotencyKey: Guid.NewGuid().ToString());
        Assert.Equal("Approved", decided.Str("status"));
        return decided.Body;
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
