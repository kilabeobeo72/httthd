namespace HTTTHD.Api.Identity.Data;

public sealed class AuthSession
{
    public Guid Id { get; set; }
    public Guid UserAccountId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public bool Remembered { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
}
