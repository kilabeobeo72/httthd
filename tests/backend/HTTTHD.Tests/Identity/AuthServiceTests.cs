using HTTTHD.Api.Identity.Authentication;

namespace HTTTHD.Tests.Identity;

public sealed class AuthServiceTests
{
    [Theory]
    [InlineData("cuong", "Cường")]
    [InlineData("CUONG@EXAMPLE.COM", "Cường")]
    public async Task LoginAcceptsUsernameOrEmail(string identifier, string expectedName)
    {
        var (service, store, _, _) = CreateFixture();

        var result = await service.LoginAsync(new LoginCommand($" {identifier} ", "ValidPass1", false));

        Assert.Equal(LoginStatus.Success, result.Status);
        Assert.Equal(expectedName, result.Session?.DisplayName);
        Assert.Equal(AuthSessionKind.Normal, result.Session?.Kind);
        Assert.NotNull(result.Token);
        Assert.Single(store.Sessions);
        Assert.NotEqual(result.Token, store.Sessions[0].TokenHash);
        Assert.Equal(64, store.Sessions[0].TokenHash.Length);
    }

    [Theory]
    [InlineData("unknown", "ValidPass1")]
    [InlineData("cuong", "WrongPass1")]
    public async Task BadCredentialsHaveOneFailureAndCreateNoSession(string identifier, string password)
    {
        var (service, store, _, _) = CreateFixture();

        var result = await service.LoginAsync(new LoginCommand(identifier, password, true));

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Null(result.Token);
        Assert.Empty(store.Sessions);
    }

    [Fact]
    public async Task UnknownIdentifierStillRunsPasswordHashVerification()
    {
        var passwords = new CountingPasswords();
        var account = new AuthAccount(Guid.NewGuid(), "cuong", "cuong@example.com", "Cường",
            passwords.Hash("ValidPass1"), false, false);
        var store = new FakeAuthStore(account);
        var service = new AuthService(store, passwords,
            new ManualClock(new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero)),
            new AuthSessionOptions(TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromMinutes(30)));

        var unknown = await service.LoginAsync(new LoginCommand("absent", "WrongPass1", false));
        var knownWrongPassword = await service.LoginAsync(new LoginCommand("cuong", "WrongPass1", false));

        Assert.Equal(LoginStatus.InvalidCredentials, unknown.Status);
        Assert.Equal(LoginStatus.InvalidCredentials, knownWrongPassword.Status);
        Assert.Equal(2, passwords.VerifyCount);
        Assert.Empty(store.Sessions);
    }

    [Fact]
    public async Task IdentifierContainingAtSignUsesEmailOnly()
    {
        var (service, store, _, _) = CreateFixture();
        store.Account = store.Account with
        {
            UserName = "cuong@example.com",
            Email = "different@example.com"
        };

        var result = await service.LoginAsync(new LoginCommand("cuong@example.com", "ValidPass1", false));

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Empty(store.Sessions);
    }

    [Fact]
    public async Task LockedAccountCannotLoginWithCorrectPassword()
    {
        var (service, store, _, _) = CreateFixture();
        store.Account = store.Account with { IsLocked = true };

        var result = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", true));

        Assert.Equal(LoginStatus.Locked, result.Status);
        Assert.Empty(store.Sessions);
    }

    [Fact]
    public async Task RememberedSessionExpiresAtOriginalSevenDayBoundary()
    {
        var (service, store, clock, _) = CreateFixture();
        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", true));

        Assert.Equal(clock.GetUtcNow().AddDays(7), login.Session?.ExpiresAtUtc);
        clock.Advance(TimeSpan.FromDays(6));
        Assert.Equal(SessionStatus.Valid, (await service.GetSessionAsync(login.Token!)).Status);
        clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(login.Token!)).Status);
        Assert.Equal(store.Sessions[0].CreatedAtUtc.AddDays(7), store.Sessions[0].ExpiresAtUtc);
    }

    [Fact]
    public async Task OrdinarySessionExpiresAfterEightHours()
    {
        var (service, _, clock, _) = CreateFixture();
        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));

        Assert.Equal(clock.GetUtcNow().AddHours(8), login.Session?.ExpiresAtUtc);
        clock.Advance(TimeSpan.FromHours(8));
        Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(login.Token!)).Status);
    }

    [Fact]
    public async Task FirstPasswordSessionIsRestrictedEvenWhenRememberRequested()
    {
        var (service, store, clock, _) = CreateFixture();
        store.Account = store.Account with { RequiresPasswordChange = true };

        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", true));

        Assert.Equal(AuthSessionKind.Restricted, login.Session?.Kind);
        Assert.Equal(clock.GetUtcNow().AddMinutes(30), login.Session?.ExpiresAtUtc);
        Assert.False(login.Session?.Remembered);
    }

    [Fact]
    public async Task ChangePasswordRevokesAllSessionsAndClearsFirstChangeFlag()
    {
        var (service, store, _, passwords) = CreateFixture();
        store.Account = store.Account with { RequiresPasswordChange = true };
        var first = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", true));
        var second = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));

        var result = await service.ChangePasswordAsync(first.Token!, "ValidPass1", "NewValid2");

        Assert.Equal(ChangePasswordStatus.Success, result);
        Assert.False(store.Account.RequiresPasswordChange);
        Assert.True(passwords.Verify(store.Account.PasswordHash, "NewValid2"));
        Assert.False(passwords.Verify(store.Account.PasswordHash, "ValidPass1"));
        Assert.All(store.Sessions, session => Assert.NotNull(session.RevokedAtUtc));
        Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(second.Token!)).Status);
        var audit = Assert.Single(store.AuditRecords);
        Assert.DoesNotContain("ValidPass1", audit);
        Assert.DoesNotContain("NewValid2", audit);
        Assert.DoesNotContain(first.Token!, audit);
        Assert.DoesNotContain(store.Account.PasswordHash, audit);
    }

    [Theory]
    [InlineData("WrongPass1", "NewValid2", ChangePasswordStatus.InvalidCurrentPassword)]
    [InlineData("ValidPass1", "short", ChangePasswordStatus.WeakPassword)]
    [InlineData("ValidPass1", "alllowercase1", ChangePasswordStatus.WeakPassword)]
    [InlineData("ValidPass1", "ALLUPPERCASE1", ChangePasswordStatus.WeakPassword)]
    [InlineData("ValidPass1", "NoDigitsHere", ChangePasswordStatus.WeakPassword)]
    public async Task FailedPasswordChangeLeavesCredentialAndSessionIntact(
        string currentPassword, string newPassword, ChangePasswordStatus expected)
    {
        var (service, store, _, _) = CreateFixture();
        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));
        var oldHash = store.Account.PasswordHash;

        var result = await service.ChangePasswordAsync(login.Token!, currentPassword, newPassword);

        Assert.Equal(expected, result);
        Assert.Equal(oldHash, store.Account.PasswordHash);
        Assert.All(store.Sessions, session => Assert.Null(session.RevokedAtUtc));
        Assert.Equal(SessionStatus.Valid, (await service.GetSessionAsync(login.Token!)).Status);
    }

    [Fact]
    public async Task StoreFailureDoesNotPartiallyChangePasswordOrSessions()
    {
        var (service, store, _, _) = CreateFixture();
        store.Account = store.Account with { RequiresPasswordChange = true };
        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));
        var oldHash = store.Account.PasswordHash;
        store.FailAfterStaging = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.ChangePasswordAsync(login.Token!, "ValidPass1", "NewValid2"));

        Assert.Equal(oldHash, store.Account.PasswordHash);
        Assert.True(store.Account.RequiresPasswordChange);
        Assert.Equal(SessionStatus.Valid, (await service.GetSessionAsync(login.Token!)).Status);
        Assert.Empty(store.AuditRecords);
    }

    [Fact]
    public async Task SessionRevokedJustBeforeCommitCannotChangePassword()
    {
        var (service, store, _, _) = CreateFixture();
        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));
        var oldHash = store.Account.PasswordHash;
        store.RevokeBeforePasswordCommit = true;

        var result = await service.ChangePasswordAsync(login.Token!, "ValidPass1", "NewValid2");

        Assert.Equal(ChangePasswordStatus.InvalidSession, result);
        Assert.Equal(oldHash, store.Account.PasswordHash);
        Assert.Empty(store.AuditRecords);
    }

    [Fact]
    public async Task CompetingPasswordChangesCommitOnlyOneNewCredential()
    {
        var (service, store, _, passwords) = CreateFixture();
        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));

        var first = Task.Run(() => service.ChangePasswordAsync(login.Token!, "ValidPass1", "NewValid2"));
        var second = Task.Run(() => service.ChangePasswordAsync(login.Token!, "ValidPass1", "OtherValid3"));
        var results = await Task.WhenAll(first, second);

        Assert.Contains(ChangePasswordStatus.Success, results);
        Assert.Contains(ChangePasswordStatus.InvalidSession, results);
        Assert.Single(store.AuditRecords);
        Assert.All(store.Sessions, session => Assert.NotNull(session.RevokedAtUtc));
        Assert.True(passwords.Verify(store.Account.PasswordHash, "NewValid2") ||
            passwords.Verify(store.Account.PasswordHash, "OtherValid3"));
    }

    [Fact]
    public async Task NewPasswordMustDifferFromCurrentPassword()
    {
        var (service, store, _, _) = CreateFixture();
        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));
        var oldHash = store.Account.PasswordHash;

        var result = await service.ChangePasswordAsync(login.Token!, "ValidPass1", "ValidPass1");

        Assert.Equal(ChangePasswordStatus.SameAsCurrent, result);
        Assert.Equal(oldHash, store.Account.PasswordHash);
        Assert.Equal(SessionStatus.Valid, (await service.GetSessionAsync(login.Token!)).Status);
    }

    [Fact]
    public async Task LogoutRevokesOnlyCurrentSession()
    {
        var (service, _, _, _) = CreateFixture();
        var first = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));
        var second = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));

        Assert.True(await service.LogoutAsync(first.Token!));
        Assert.Equal(SessionStatus.Invalid, (await service.GetSessionAsync(first.Token!)).Status);
        Assert.Equal(SessionStatus.Valid, (await service.GetSessionAsync(second.Token!)).Status);
    }

    [Fact]
    public async Task LockTakesEffectAtNextSessionRead()
    {
        var (service, store, _, _) = CreateFixture();
        var login = await service.LoginAsync(new LoginCommand("cuong", "ValidPass1", false));
        store.Account = store.Account with { IsLocked = true };

        Assert.Equal(SessionStatus.Locked, (await service.GetSessionAsync(login.Token!)).Status);
    }

    private static (AuthService Service, FakeAuthStore Store, ManualClock Clock, PasswordHashService Passwords)
        CreateFixture()
    {
        var passwords = new PasswordHashService();
        var account = new AuthAccount(Guid.NewGuid(), "cuong", "cuong@example.com", "Cường",
            passwords.Hash("ValidPass1"), false, false);
        var store = new FakeAuthStore(account);
        var clock = new ManualClock(new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));
        return (new AuthService(store, passwords, clock, new AuthSessionOptions(
            TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromMinutes(30))), store, clock, passwords);
    }

    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan span) => _now = _now.Add(span);
    }

    private sealed class CountingPasswords : IPasswordHashService
    {
        private readonly PasswordHashService _inner = new();
        public string DummyHash => _inner.DummyHash;
        public int VerifyCount { get; private set; }
        public string Hash(string password) => _inner.Hash(password);
        public bool Verify(string hash, string password)
        {
            VerifyCount++;
            return _inner.Verify(hash, password);
        }
    }

    private sealed class FakeAuthStore(AuthAccount account) : IAuthStore
    {
        private readonly object _gate = new();
        public AuthAccount Account { get; set; } = account;
        public List<AuthSessionRecord> Sessions { get; } = [];
        public List<string> AuditRecords { get; } = [];
        public bool FailAfterStaging { get; set; }
        public bool RevokeBeforePasswordCommit { get; set; }

        public Task<AuthAccount?> FindAccountByUserNameAsync(string userName,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<AuthAccount?>(string.Equals(userName, Account.UserName,
                StringComparison.OrdinalIgnoreCase) ? Account : null);

        public Task<AuthAccount?> FindAccountByEmailAsync(string email,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<AuthAccount?>(string.Equals(email, Account.Email,
                StringComparison.OrdinalIgnoreCase) ? Account : null);

        public Task<AuthAccount?> FindAccountByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<AuthAccount?>(id == Account.Id ? Account : null);

        public Task<AuthSessionRecord?> FindSessionAsync(string tokenHash, CancellationToken cancellationToken = default)
        {
            lock (_gate) return Task.FromResult(Sessions.SingleOrDefault(session => session.TokenHash == tokenHash));
        }

        public Task<bool> TryCreateSessionAsync(AuthSessionRecord session, string expectedPasswordHash,
            CancellationToken cancellationToken = default)
        {
            lock (_gate)
            {
                if (Account.IsLocked || Account.PasswordHash != expectedPasswordHash) return Task.FromResult(false);
                Sessions.Add(session);
                return Task.FromResult(true);
            }
        }

        public Task<bool> TryChangePasswordAndRevokeAsync(Guid accountId, string currentTokenHash,
            string expectedPasswordHash,
            string newPasswordHash, DateTimeOffset now, CancellationToken cancellationToken = default)
        {
            lock (_gate)
            {
                if (RevokeBeforePasswordCommit)
                {
                    for (var index = 0; index < Sessions.Count; index++)
                        Sessions[index] = Sessions[index] with { RevokedAtUtc = now };
                }
                if (!Sessions.Any(session => session.TokenHash == currentTokenHash &&
                        session.RevokedAtUtc is null && now < session.ExpiresAtUtc))
                    return Task.FromResult(false);
                if (accountId != Account.Id || Account.IsLocked || Account.PasswordHash != expectedPasswordHash)
                    return Task.FromResult(false);

                var stagedAccount = Account with { PasswordHash = newPasswordHash, RequiresPasswordChange = false };
                var stagedSessions = Sessions.Select(session => session with { RevokedAtUtc = now }).ToArray();
                var stagedAudit = $"PasswordChanged account={accountId} at={now:O}";
                if (FailAfterStaging) throw new InvalidOperationException("Simulated failure before commit");

                Account = stagedAccount;
                Sessions.Clear();
                Sessions.AddRange(stagedSessions);
                AuditRecords.Add(stagedAudit);
                return Task.FromResult(true);
            }
        }

        public Task<bool> RevokeSessionAsync(string tokenHash, DateTimeOffset now,
            CancellationToken cancellationToken = default)
        {
            lock (_gate)
            {
                var index = Sessions.FindIndex(session => session.TokenHash == tokenHash && session.RevokedAtUtc is null);
                if (index < 0) return Task.FromResult(false);
                Sessions[index] = Sessions[index] with { RevokedAtUtc = now };
                return Task.FromResult(true);
            }
        }
    }
}
