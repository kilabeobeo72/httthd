using System.Net;
using System.Net.Http.Json;
using HTTTHD.Api.Identity.Authentication;
using HTTTHD.Api.Identity.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace HTTTHD.Tests.Identity;

public sealed class AuthEndpointTests
{
    [Fact]
    public async Task RememberedLoginSetsPersistentProtectedCookieAndSessionResponse()
    {
        await using var harness = await AuthApiHarness.CreateAsync();

        var login = await harness.LoginAsync("cuong", "ValidPass1", true);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = harness.CookieFrom(login);
        Assert.Contains("httthd.session=", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=604800", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ValidPass1", await login.Content.ReadAsStringAsync());

        var current = await harness.GetSessionAsync(cookie);
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        Assert.Contains("\"kind\":\"normal\"", await current.Content.ReadAsStringAsync());
        Assert.Contains("\"displayName\":\"Cường\"", await current.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OrdinarySessionCookieHasNoPersistenceAndServerExpiresAtEightHours()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        var login = await harness.LoginAsync("cuong", "ValidPass1", false);
        var cookie = harness.CookieFrom(login);

        Assert.DoesNotContain("max-age", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expires=", cookie, StringComparison.OrdinalIgnoreCase);
        harness.Clock.Advance(TimeSpan.FromHours(8));
        Assert.Equal(HttpStatusCode.Unauthorized, (await harness.GetSessionAsync(cookie)).StatusCode);
    }

    [Fact]
    public async Task RestrictedSessionIsNotRememberedAndCannotUseProtectedRoute()
    {
        await using var harness = await AuthApiHarness.CreateAsync(requiresPasswordChange: true);
        var login = await harness.LoginAsync("cuong", "ValidPass1", true);
        var cookie = harness.CookieFrom(login);

        Assert.DoesNotContain("max-age", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"kind\":\"restricted\"", await login.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await harness.GetProtectedAsync(cookie)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await harness.ChangePasswordAsync(cookie, "ValidPass1", "NewValid2")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await harness.GetSessionAsync(cookie)).StatusCode);
    }

    [Fact]
    public async Task BadCredentialsAndLockedAccountDoNotIssueCookie()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        var bad = await harness.LoginAsync("cuong", "WrongPass1", true);
        Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        Assert.False(bad.Headers.Contains("Set-Cookie"));

        harness.Store.Account = harness.Store.Account with { IsLocked = true };
        var locked = await harness.LoginAsync("cuong", "ValidPass1", true);
        Assert.Equal((HttpStatusCode)423, locked.StatusCode);
        Assert.False(locked.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task LogoutClearsCookieAndRejectsOldSession()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        var cookie = harness.CookieFrom(await harness.LoginAsync("cuong", "ValidPass1", true));

        var logout = await harness.LogoutAsync(cookie);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Contains("expires=Thu, 01 Jan 1970", harness.CookieFrom(logout), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Unauthorized, (await harness.GetSessionAsync(cookie)).StatusCode);
    }

    [Fact]
    public async Task LogoutWithoutCookieStillClearsIt()
    {
        await using var harness = await AuthApiHarness.CreateAsync();

        var response = await harness.LogoutAsync(null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("expires=Thu, 01 Jan 1970", harness.CookieFrom(response), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LogoutAfterSessionExpiryStillClearsCookie()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        var cookie = harness.CookieFrom(await harness.LoginAsync("cuong", "ValidPass1", false));
        harness.Clock.Advance(TimeSpan.FromHours(8));

        var response = await harness.LogoutAsync(cookie);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("expires=Thu, 01 Jan 1970", harness.CookieFrom(response), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Unauthorized, (await harness.GetSessionAsync(cookie)).StatusCode);
    }

    [Fact]
    public async Task RepeatedLogoutIsSafeAndClearsCookieAgain()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        var cookie = harness.CookieFrom(await harness.LoginAsync("cuong", "ValidPass1", true));
        Assert.Equal(HttpStatusCode.NoContent, (await harness.LogoutAsync(cookie)).StatusCode);

        var repeated = await harness.LogoutAsync(cookie);

        Assert.Equal(HttpStatusCode.NoContent, repeated.StatusCode);
        Assert.Contains("expires=Thu, 01 Jan 1970", harness.CookieFrom(repeated), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CookiePostRejectsForeignOriginWithoutCreatingSession()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { identifier = "cuong", password = "ValidPass1", rememberSession = true })
        };
        request.Headers.Add("Origin", "https://evil.example");

        var response = await harness.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(harness.Store.Sessions);
    }

    [Fact]
    public async Task ExplicitFrontendOriginCanLoginAcrossOrigins()
    {
        await using var harness = await AuthApiHarness.CreateAsync(allowedOrigin: "https://ui.example.test");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { identifier = "cuong", password = "ValidPass1", rememberSession = false })
        };
        request.Headers.Add("Origin", "https://ui.example.test");

        var response = await harness.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("https://ui.example.test",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
        Assert.Single(harness.Store.Sessions);
    }

    [Fact]
    public async Task AllowedFrontendOriginPassesCookiePostPreflight()
    {
        await using var harness = await AuthApiHarness.CreateAsync(allowedOrigin: "https://ui.example.test");
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        request.Headers.Add("Origin", "https://ui.example.test");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await harness.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("https://ui.example.test",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task MissingSessionAndWeakPasswordReturnSafeErrors()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await harness.GetSessionAsync()).StatusCode);
        var cookie = harness.CookieFrom(await harness.LoginAsync("cuong", "ValidPass1", false));

        var weak = await harness.ChangePasswordAsync(cookie, "ValidPass1", "weak");

        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Contains("WEAK_PASSWORD", await weak.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await harness.GetSessionAsync(cookie)).StatusCode);
    }

    [Fact]
    public async Task SessionResponseIsNotCacheable()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        var cookie = harness.CookieFrom(await harness.LoginAsync("cuong", "ValidPass1", false));

        var response = await harness.GetSessionAsync(cookie);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task NormalSessionReturnsCurrentEffectivePermissions()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        harness.Permissions.Codes = ["USER_VIEW", "ROLE_VIEW"];
        var login = await harness.LoginAsync("cuong", "ValidPass1", false);
        var loginBody = await login.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.Equal(["ROLE_VIEW", "USER_VIEW"], loginBody!.Permissions);

        harness.Permissions.Codes = ["USER_VIEW"];
        var session = await harness.GetSessionAsync(harness.CookieFrom(login));
        var sessionBody = await session.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.Equal(["USER_VIEW"], sessionBody!.Permissions);
    }

    [Fact]
    public async Task RestrictedSessionDoesNotExposeManagementPermissions()
    {
        await using var harness = await AuthApiHarness.CreateAsync(requiresPasswordChange: true);
        harness.Permissions.Codes = ["USER_VIEW"];
        var login = await harness.LoginAsync("cuong", "ValidPass1", false);
        var response = await login.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.Empty(response!.Permissions);
    }

    private sealed record SessionResponse(string Kind, string DisplayName, string[] Permissions);

    [Fact]
    public async Task SamePasswordGetsSpecificValidationErrorAndKeepsSession()
    {
        await using var harness = await AuthApiHarness.CreateAsync();
        var cookie = harness.CookieFrom(await harness.LoginAsync("cuong", "ValidPass1", false));

        var response = await harness.ChangePasswordAsync(cookie, "ValidPass1", "ValidPass1");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("PASSWORD_UNCHANGED", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await harness.GetSessionAsync(cookie)).StatusCode);
    }

    private sealed class AuthApiHarness : IAsyncDisposable
    {
        private const string Origin = "https://app.example.test";
        private readonly WebApplication _app;
        public HttpClient Client { get; }
        public ApiClock Clock { get; }
        public ApiAuthStore Store { get; }
        public ApiPermissionService Permissions { get; }

        private AuthApiHarness(WebApplication app, HttpClient client, ApiClock clock, ApiAuthStore store,
            ApiPermissionService permissions)
        {
            _app = app;
            Client = client;
            Clock = clock;
            Store = store;
            Permissions = permissions;
        }

        public static async Task<AuthApiHarness> CreateAsync(bool requiresPasswordChange = false,
            string? allowedOrigin = null)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Environment.EnvironmentName = "Testing";
            if (allowedOrigin is not null) builder.Configuration["Auth:AllowedOrigins:0"] = allowedOrigin;
            builder.WebHost.UseTestServer();
            var clock = new ApiClock();
            var passwords = new PasswordHashService();
            var store = new ApiAuthStore(new AuthAccount(Guid.NewGuid(), "cuong", "cuong@example.com",
                "Cường", passwords.Hash("ValidPass1"), false, requiresPasswordChange));
            var permissions = new ApiPermissionService();
            builder.Services.AddSingleton<TimeProvider>(clock);
            builder.Services.AddAuthCors(builder.Configuration);
            builder.Services.AddSingleton<IPasswordHashService>(passwords);
            builder.Services.AddSingleton<IAuthStore>(store);
            builder.Services.AddSingleton<IPermissionService>(permissions);
            builder.Services.AddSingleton(new AuthSessionOptions(TimeSpan.FromHours(8),
                TimeSpan.FromDays(7), TimeSpan.FromMinutes(30)));
            builder.Services.AddScoped<AuthService>();
            var app = builder.Build();
            app.UseCors(AuthCors.PolicyName);
            app.MapAuthEndpoints();
            app.MapGet("/test/protected", () => Results.Ok()).AddEndpointFilter<NormalSessionFilter>();
            await app.StartAsync();
            var client = app.GetTestClient();
            client.BaseAddress = new Uri(Origin);
            return new AuthApiHarness(app, client, clock, store, permissions);
        }

        public Task<HttpResponseMessage> LoginAsync(string identifier, string password, bool rememberSession) =>
            PostAsync("/api/auth/login", null, new { identifier, password, rememberSession });

        public Task<HttpResponseMessage> ChangePasswordAsync(string cookie, string currentPassword,
            string newPassword) => PostAsync("/api/auth/change-password", cookie, new { currentPassword, newPassword });

        public Task<HttpResponseMessage> LogoutAsync(string? cookie) => PostAsync("/api/auth/logout", cookie, null);

        public Task<HttpResponseMessage> GetSessionAsync(string? cookie = null) => GetAsync("/api/auth/session", cookie);
        public Task<HttpResponseMessage> GetProtectedAsync(string cookie) => GetAsync("/test/protected", cookie);

        private Task<HttpResponseMessage> GetAsync(string path, string? cookie)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (cookie is not null) request.Headers.Add("Cookie", cookie.Split(';')[0]);
            return Client.SendAsync(request);
        }

        private Task<HttpResponseMessage> PostAsync(string path, string? cookie, object? body)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path);
            request.Headers.Add("Origin", Origin);
            if (cookie is not null) request.Headers.Add("Cookie", cookie.Split(';')[0]);
            if (body is not null) request.Content = JsonContent.Create(body);
            return Client.SendAsync(request);
        }

        public string CookieFrom(HttpResponseMessage response) =>
            Assert.Single(response.Headers.GetValues("Set-Cookie"));

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _app.DisposeAsync();
        }
    }

    private sealed class ApiClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan span) => _now = _now.Add(span);
    }

    private sealed class ApiPermissionService : IPermissionService
    {
        public HashSet<string> Codes { get; set; } = [];

        public Task<IReadOnlySet<string>> GetEffectivePermissionsAsync(Guid accountId,
            CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlySet<string>>(Codes);

        public Task<bool> HasPermissionAsync(Guid accountId, string permissionCode,
            CancellationToken cancellationToken = default) => Task.FromResult(Codes.Contains(permissionCode));
    }

    private sealed class ApiAuthStore(AuthAccount account) : IAuthStore
    {
        public AuthAccount Account { get; set; } = account;
        public List<AuthSessionRecord> Sessions { get; } = [];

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
        public Task<AuthSessionRecord?> FindSessionAsync(string tokenHash, CancellationToken cancellationToken = default) =>
            Task.FromResult(Sessions.SingleOrDefault(session => session.TokenHash == tokenHash));
        public Task<bool> TryCreateSessionAsync(AuthSessionRecord session, string expectedPasswordHash,
            CancellationToken cancellationToken = default)
        {
            if (Account.IsLocked || Account.PasswordHash != expectedPasswordHash) return Task.FromResult(false);
            Sessions.Add(session);
            return Task.FromResult(true);
        }
        public Task<bool> TryChangePasswordAndRevokeAsync(Guid accountId, string currentTokenHash,
            string expectedPasswordHash,
            string newPasswordHash, DateTimeOffset now, CancellationToken cancellationToken = default)
        {
            if (!Sessions.Any(session => session.TokenHash == currentTokenHash &&
                    session.RevokedAtUtc is null && now < session.ExpiresAtUtc))
                return Task.FromResult(false);
            if (accountId != Account.Id || Account.IsLocked || Account.PasswordHash != expectedPasswordHash)
                return Task.FromResult(false);
            Account = Account with { PasswordHash = newPasswordHash, RequiresPasswordChange = false };
            for (var i = 0; i < Sessions.Count; i++) Sessions[i] = Sessions[i] with { RevokedAtUtc = now };
            return Task.FromResult(true);
        }
        public Task<bool> RevokeSessionAsync(string tokenHash, DateTimeOffset now,
            CancellationToken cancellationToken = default)
        {
            var index = Sessions.FindIndex(session => session.TokenHash == tokenHash && session.RevokedAtUtc is null);
            if (index < 0) return Task.FromResult(false);
            Sessions[index] = Sessions[index] with { RevokedAtUtc = now };
            return Task.FromResult(true);
        }
    }
}
