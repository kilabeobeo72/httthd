namespace HTTTHD.Api.Identity.Authentication;

public interface IAuthStore
{
    Task<AuthAccount?> FindAccountAsync(string identifier, CancellationToken cancellationToken = default);
    Task<AuthAccount?> FindAccountByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AuthSessionRecord?> FindSessionAsync(string tokenHash, CancellationToken cancellationToken = default);
    // Atomically recheck account state/credential version, create the session
    // and write the successful-login audit record.
    Task<bool> TryCreateSessionAsync(AuthSessionRecord session, string expectedPasswordHash,
        CancellationToken cancellationToken = default);
    // Atomically recheck the current session, account state and credential version,
    // then change the hash, revoke every session and write a secret-free audit record.
    Task<bool> TryChangePasswordAndRevokeAsync(Guid accountId, string currentTokenHash,
        string expectedPasswordHash,
        string newPasswordHash, DateTimeOffset now, CancellationToken cancellationToken = default);
    Task<bool> RevokeSessionAsync(string tokenHash, DateTimeOffset now,
        CancellationToken cancellationToken = default);
}
