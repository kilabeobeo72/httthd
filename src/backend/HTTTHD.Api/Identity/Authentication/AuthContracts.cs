namespace HTTTHD.Api.Identity.Authentication;

public sealed record AuthAccount(
    Guid Id,
    string UserName,
    string Email,
    string DisplayName,
    string PasswordHash,
    bool IsLocked,
    bool RequiresPasswordChange);

public enum AuthSessionKind { Normal, Restricted }

public sealed record AuthSessionRecord(
    Guid Id,
    Guid AccountId,
    string TokenHash,
    AuthSessionKind Kind,
    bool Remembered,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? RevokedAtUtc = null);

public sealed record AuthSessionView(
    Guid AccountId,
    Guid SessionId,
    AuthSessionKind Kind,
    string DisplayName,
    bool Remembered,
    DateTimeOffset ExpiresAtUtc);

public sealed record LoginCommand(string Identifier, string Password, bool RememberSession);

public enum LoginStatus { Success, InvalidInput, InvalidCredentials, Locked }
public sealed record LoginOutcome(LoginStatus Status, AuthSessionView? Session = null, string? Token = null);

public enum SessionStatus { Valid, Invalid, Locked }
public sealed record SessionOutcome(SessionStatus Status, AuthSessionView? Session = null);

public enum ChangePasswordStatus { Success, InvalidSession, Locked, InvalidCurrentPassword, WeakPassword, SameAsCurrent }

public sealed record AuthSessionOptions(
    TimeSpan StandardLifetime,
    TimeSpan RememberedLifetime,
    TimeSpan RestrictedLifetime);
