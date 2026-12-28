using System.Security.Cryptography;
using System.Text;

namespace HTTTHD.Api.Signing;

public sealed record ESignDispatchContext(
    Guid SessionId,
    string SessionCode,
    string DocumentType,
    Guid DocumentId,
    string DocumentCode,
    int DocumentVersion,
    string SignerName,
    string SignerEmail,
    string PayloadFileName,
    string PayloadSha256,
    int AttemptCount);

public sealed record ESignDispatchResult(
    bool Accepted,
    string? ExternalTransactionId,
    string? SigningUrl,
    string? ErrorCode,
    string? ErrorMessage);

public interface IESignProvider
{
    string Code { get; }
    Task<ESignDispatchResult> DispatchAsync(ESignDispatchContext context, CancellationToken ct);
    bool VerifyWebhookSignature(string rawPayload, string? signatureHeader);
}

public sealed class MockESignOptions
{
    public const string DefaultSecret = "httthd-mock-esign-webhook-secret-v1";
    public string WebhookSecret { get; set; } = DefaultSecret;
    public bool SimulateTransientError { get; set; }
}

/// <summary>
/// Mock asynchronous e-sign provider adapter. Normal requests return a pending Signing session
/// and external transaction ID for asynchronous callback/webhook completion. Signer emails containing
/// "+fail-dispatch" return a provider rejection; "+transient-error" throws an IO/HTTP failure so outbox
/// retry behavior can be tested without corrupting approved documents (APR-07).
/// </summary>
public sealed class MockESignProvider(MockESignOptions options) : IESignProvider
{
    public string Code => "MockESign";

    public Task<ESignDispatchResult> DispatchAsync(ESignDispatchContext context, CancellationToken ct)
    {
        if (options.SimulateTransientError ||
            context.SignerEmail.Contains("+transient-error", StringComparison.OrdinalIgnoreCase))
        {
            throw new HttpRequestException("Simulated upstream e-sign service unavailable.");
        }

        if (context.SignerEmail.Contains("+fail-dispatch", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new ESignDispatchResult(
                false, null, null, "ESIGN_PROVIDER_REJECTED",
                "Dịch vụ ký điện tử từ chối hồ sơ do thông tin người ký không hợp lệ."));
        }

        var txId = $"MOCK-{context.SessionCode}-A{context.AttemptCount}";
        var url = $"/mock-esign/sessions/{txId}";
        return Task.FromResult(new ESignDispatchResult(true, txId, url, null, null));
    }

    public bool VerifyWebhookSignature(string rawPayload, string? signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader)) return false;
        var expected = ComputeSignature(rawPayload, options.WebhookSecret);
        var actual = signatureHeader.Trim();
        if (actual.Length != expected.Length) return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(actual.ToLowerInvariant()),
            Encoding.UTF8.GetBytes(expected));
    }

    public static string ComputeSignature(string rawPayload, string secret = MockESignOptions.DefaultSecret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(rawPayload));
        return Convert.ToHexStringLower(hash);
    }
}
