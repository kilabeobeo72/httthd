namespace HTTTHD.Api.Identity.Authentication;

public interface IAuthStore
{
    Task<AuthAccount?> FindAccountAsync(string identifier, CancellationToken cancellationToken = default);
    Task<AuthAccount?> FindAccountByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AuthSessionRecord?> FindSessionAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task<bool> TryCreateSessionAsync(AuthSessionRecord session, string expectedPasswordHash,
        CancellationToken cancellationToken = default);
    Task<bool> TryChangePasswordAndRevokeAsync(Guid accountId, string expectedPasswordHash,
        string newPasswordHash, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<bool> RevokeSessionAsync(string tokenHash, DateTimeOffset now,
        CancellationToken cancellationToken = default);
}
