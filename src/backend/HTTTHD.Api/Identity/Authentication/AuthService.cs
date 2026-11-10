using System.Security.Cryptography;
using System.Text;

namespace HTTTHD.Api.Identity.Authentication;

public sealed class AuthService(
    IAuthStore store,
    IPasswordHashService passwords,
    TimeProvider clock,
    AuthSessionOptions options)
{
    public async Task<LoginOutcome> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Identifier) || string.IsNullOrWhiteSpace(command.Password))
            return new LoginOutcome(LoginStatus.InvalidInput);

        var identifier = command.Identifier.Trim();
        var account = identifier.Contains('@')
            ? await store.FindAccountByEmailAsync(identifier, cancellationToken)
            : await store.FindAccountByUserNameAsync(identifier, cancellationToken);
        var hash = account?.PasswordHash ?? passwords.DummyHash;
        var passwordMatches = passwords.Verify(hash, command.Password);
        if (account is null || !passwordMatches)
            return new LoginOutcome(LoginStatus.InvalidCredentials);
        if (account.IsLocked)
            return new LoginOutcome(LoginStatus.Locked);

        var kind = account.RequiresPasswordChange ? AuthSessionKind.Restricted : AuthSessionKind.Normal;
        var remembered = kind == AuthSessionKind.Normal && command.RememberSession;
        var now = clock.GetUtcNow();
        var lifetime = kind == AuthSessionKind.Restricted ? options.RestrictedLifetime :
            remembered ? options.RememberedLifetime : options.StandardLifetime;
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var session = new AuthSessionRecord(Guid.NewGuid(), account.Id, HashToken(token), kind,
            remembered, now, now.Add(lifetime));
        if (!await store.TryCreateSessionAsync(session, account.PasswordHash, cancellationToken))
            return new LoginOutcome(LoginStatus.InvalidCredentials);

        return new LoginOutcome(LoginStatus.Success,
            new AuthSessionView(account.Id, session.Id, kind, account.DisplayName, remembered, session.ExpiresAtUtc),
            token);
    }

    public async Task<SessionOutcome> GetSessionAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token)) return new SessionOutcome(SessionStatus.Invalid);
        var session = await store.FindSessionAsync(HashToken(token), cancellationToken);
        if (session is null || session.RevokedAtUtc is not null || clock.GetUtcNow() >= session.ExpiresAtUtc)
            return new SessionOutcome(SessionStatus.Invalid);
        var account = await store.FindAccountByIdAsync(session.AccountId, cancellationToken);
        if (account is null) return new SessionOutcome(SessionStatus.Invalid);
        if (account.IsLocked) return new SessionOutcome(SessionStatus.Locked);
        return new SessionOutcome(SessionStatus.Valid,
            new AuthSessionView(account.Id, session.Id, session.Kind, account.DisplayName,
                session.Remembered, session.ExpiresAtUtc));
    }

    public async Task<ChangePasswordStatus> ChangePasswordAsync(string? token, string currentPassword,
        string newPassword, CancellationToken cancellationToken = default)
    {
        var session = await GetSessionAsync(token, cancellationToken);
        if (session.Status == SessionStatus.Locked) return ChangePasswordStatus.Locked;
        if (session.Status != SessionStatus.Valid) return ChangePasswordStatus.InvalidSession;
        var account = await store.FindAccountByIdAsync(session.Session!.AccountId, cancellationToken);
        if (account is null) return ChangePasswordStatus.InvalidSession;
        if (!passwords.Verify(account.PasswordHash, currentPassword))
            return ChangePasswordStatus.InvalidCurrentPassword;
        if (!PasswordPolicy.IsValid(newPassword)) return ChangePasswordStatus.WeakPassword;
        if (string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
            return ChangePasswordStatus.SameAsCurrent;

        var newHash = passwords.Hash(newPassword);
        return await store.TryChangePasswordAndRevokeAsync(account.Id, HashToken(token!), account.PasswordHash,
            newHash, clock.GetUtcNow(), cancellationToken)
            ? ChangePasswordStatus.Success : ChangePasswordStatus.InvalidSession;
    }

    public async Task<bool> LogoutAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        return await store.RevokeSessionAsync(HashToken(token), clock.GetUtcNow(), cancellationToken);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
