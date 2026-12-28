using System.Text;
using HTTTHD.Api.Signing;

namespace HTTTHD.Tests.Signing;

public sealed class SigningUnitTests
{
    [Fact]
    public void PdfBuilder_generates_valid_pdf_and_deterministic_sha256()
    {
        var (bytes1, hash1) = SignedDocumentPdfBuilder.Build(
            "OFFICIAL ISSUED DOCUMENT - PH-2026-000001",
            ["Document: HD-2026-000001", "Khách hàng: Công ty Đặng Văn A", "Signed At: 2026-12-28T08:00:00Z"]);
        var (bytes2, hash2) = SignedDocumentPdfBuilder.Build(
            "OFFICIAL ISSUED DOCUMENT - PH-2026-000001",
            ["Document: HD-2026-000001", "Khách hàng: Công ty Đặng Văn A", "Signed At: 2026-12-28T08:00:00Z"]);

        var text = Encoding.ASCII.GetString(bytes1);
        Assert.StartsWith("%PDF-1.4\n", text);
        Assert.Contains("%%EOF", text);
        Assert.Contains("Cong ty Dang Van A", text);
        Assert.Equal(64, hash1.Length);
        Assert.Equal(hash1, hash2);
        Assert.Equal(SignedDocumentPdfBuilder.Sha256Hex(bytes1), hash1);
    }

    [Fact]
    public async Task MockESignProvider_supports_accepted_rejected_transient_and_hmac_verification()
    {
        var provider = new MockESignProvider(new MockESignOptions());
        var okCtx = new ESignDispatchContext(
            Guid.NewGuid(), "KS-2026-000001", SigningDocumentTypes.Contract, Guid.NewGuid(),
            "HD-2026-000001", 2, "Nguyen Van A", "signer@example.com", "HD.pdf", new string('a', 64), 1);

        var ok = await provider.DispatchAsync(okCtx, CancellationToken.None);
        Assert.True(ok.Accepted);
        Assert.Equal("MOCK-KS-2026-000001-A1", ok.ExternalTransactionId);
        Assert.NotNull(ok.SigningUrl);

        var rejected = await provider.DispatchAsync(
            okCtx with { SignerEmail = "user+fail-dispatch@example.com" }, CancellationToken.None);
        Assert.False(rejected.Accepted);
        Assert.Equal("ESIGN_PROVIDER_REJECTED", rejected.ErrorCode);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            provider.DispatchAsync(okCtx with { SignerEmail = "user+transient-error@example.com" }, CancellationToken.None));

        const string body = "{\"outcome\":\"Signed\"}";
        var sig = MockESignProvider.ComputeSignature(body);
        Assert.True(provider.VerifyWebhookSignature(body, sig));
        Assert.True(provider.VerifyWebhookSignature(body, sig.ToUpperInvariant()));
        Assert.False(provider.VerifyWebhookSignature(body, "invalid-sig"));
        Assert.False(provider.VerifyWebhookSignature(body + " ", sig));
        Assert.False(provider.VerifyWebhookSignature(body, null));
    }

    [Fact]
    public void DocumentType_permissions_and_status_sets_match_specification()
    {
        Assert.Equal("CONTRACT_VIEW", SigningDocumentTypes.ViewPermission(SigningDocumentTypes.Contract));
        Assert.Equal("CONTRACT_VIEW", SigningDocumentTypes.ViewPermission(SigningDocumentTypes.ContractAddendum));
        Assert.Equal("PAYMENT_VIEW", SigningDocumentTypes.ViewPermission(SigningDocumentTypes.PaymentStatement));
        Assert.Equal("PAYMENT_VIEW", SigningDocumentTypes.ViewPermission(SigningDocumentTypes.PaymentAdjustment));
        Assert.Throws<InvalidOperationException>(() => SigningDocumentTypes.ViewPermission("Unknown"));

        Assert.Contains(SigningStatus.WaitingToSend, SigningStatus.Active);
        Assert.Contains(SigningStatus.Signing, SigningStatus.Active);
        Assert.DoesNotContain(SigningStatus.Signed, SigningStatus.Active);
        Assert.Contains(SigningStatus.Signed, SigningStatus.OpenOrSigned);
    }
}
