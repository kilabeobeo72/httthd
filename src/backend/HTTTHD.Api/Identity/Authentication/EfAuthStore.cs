using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace HTTTHD.Api.Identity.Authentication;

public sealed class EfAuthStore(AppDbContext db) : IAuthStore
{
    public async Task<AuthAccount?> FindAccountByUserNameAsync(string userName,
        CancellationToken cancellationToken = default) =>
        ToAccount(await db.UserAccounts.AsNoTracking().SingleOrDefaultAsync(
            account => account.UserName == userName, cancellationToken));

    public async Task<AuthAccount?> FindAccountByEmailAsync(string email,
        CancellationToken cancellationToken = default) =>
        ToAccount(await db.UserAccounts.AsNoTracking().SingleOrDefaultAsync(
            account => account.Email == email, cancellationToken));

    public async Task<AuthAccount?> FindAccountByIdAsync(Guid id,
        CancellationToken cancellationToken = default) =>
        ToAccount(await db.UserAccounts.AsNoTracking().SingleOrDefaultAsync(
            account => account.Id == id, cancellationToken));

    public async Task<AuthSessionRecord?> FindSessionAsync(string tokenHash,
        CancellationToken cancellationToken = default)
    {
        var session = await db.AuthSessions.AsNoTracking().SingleOrDefaultAsync(
            item => item.TokenHash == tokenHash, cancellationToken);
        return session is null ? null : ToSession(session);
    }

    public async Task<bool> TryCreateSessionAsync(AuthSessionRecord session, string expectedPasswordHash,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var account = await LockAccountAsync(session.AccountId, cancellationToken);
        if (account is null || account.IsLocked ||
            !string.Equals(account.PasswordHash, expectedPasswordHash, StringComparison.Ordinal) ||
            session.Kind != (account.RequiresPasswordChange ? AuthSessionKind.Restricted : AuthSessionKind.Normal))
            return false;

        db.AuthSessions.Add(new AuthSession
        {
            Id = session.Id, UserAccountId = session.AccountId, TokenHash = session.TokenHash,
            Kind = session.Kind.ToString(), Remembered = session.Remembered,
            CreatedAtUtc = session.CreatedAtUtc, ExpiresAtUtc = session.ExpiresAtUtc
        });
        db.AuditRecords.Add(new AuditRecord
        {
            Id = Guid.NewGuid(), ActorAccountId = account.Id, TargetAccountId = account.Id,
            TargetType = "Account", TargetId = account.Id, Action = "LOGIN_SUCCEEDED",
            OccurredAtUtc = session.CreatedAtUtc,
            AfterJson = JsonSerializer.Serialize(new { sessionKind = session.Kind.ToString() })
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> TryChangePasswordAndRevokeAsync(Guid accountId, string currentTokenHash,
        string expectedPasswordHash, string newPasswordHash, DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var account = await LockAccountAsync(accountId, cancellationToken);
        if (account is null || account.IsLocked ||
            !string.Equals(account.PasswordHash, expectedPasswordHash, StringComparison.Ordinal))
            return false;

        var currentSession = await db.AuthSessions.FromSqlInterpolated(
            $"SELECT * FROM \"AuthSessions\" WHERE \"UserAccountId\" = {accountId} AND \"TokenHash\" = {currentTokenHash} FOR UPDATE")
            .AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (currentSession is null || currentSession.RevokedAtUtc is not null ||
            currentSession.ExpiresAtUtc <= now) return false;

        var requiredChangeBefore = account.RequiresPasswordChange;
        account.PasswordHash = newPasswordHash;
        account.RequiresPasswordChange = false;
        await db.AuthSessions.Where(session => session.UserAccountId == accountId &&
            session.RevokedAtUtc == null).ExecuteUpdateAsync(setters =>
                setters.SetProperty(session => session.RevokedAtUtc, now), cancellationToken);
        db.AuditRecords.Add(new AuditRecord
        {
            Id = Guid.NewGuid(), ActorAccountId = accountId, TargetAccountId = accountId,
            TargetType = "Account", TargetId = accountId, Action = "PASSWORD_CHANGED",
            OccurredAtUtc = now,
            BeforeJson = JsonSerializer.Serialize(new { requiresPasswordChange = requiredChangeBefore }),
            AfterJson = JsonSerializer.Serialize(new { requiresPasswordChange = false })
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RevokeSessionAsync(string tokenHash, DateTimeOffset now,
        CancellationToken cancellationToken = default) =>
        await db.AuthSessions.Where(session => session.TokenHash == tokenHash &&
            session.RevokedAtUtc == null).ExecuteUpdateAsync(setters =>
                setters.SetProperty(session => session.RevokedAtUtc, now), cancellationToken) > 0;

    private Task<UserAccount?> LockAccountAsync(Guid id, CancellationToken cancellationToken) =>
        db.UserAccounts.FromSqlInterpolated($"SELECT * FROM \"UserAccounts\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

    private static AuthAccount? ToAccount(UserAccount? account) => account is null ? null : new AuthAccount(
        account.Id, account.UserName, account.Email, account.FullName, account.PasswordHash,
        account.IsLocked, account.RequiresPasswordChange);

    private static AuthSessionRecord ToSession(AuthSession session) => new(
        session.Id, session.UserAccountId, session.TokenHash,
        Enum.Parse<AuthSessionKind>(session.Kind), session.Remembered, session.CreatedAtUtc,
        session.ExpiresAtUtc, session.RevokedAtUtc);
}
