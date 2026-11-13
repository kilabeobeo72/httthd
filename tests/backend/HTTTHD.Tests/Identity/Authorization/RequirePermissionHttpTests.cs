using System.Net;
using System.Net.Http.Json;
using HTTTHD.Api.Identity.Authentication;
using HTTTHD.Api.Identity.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace HTTTHD.Tests.Identity.Authorization;

// T09.2 (guard half): HTTP behaviour of RequirePermission with in-memory fakes. No database needed.
public sealed class RequirePermissionHttpTests
{
    [Fact]
    public async Task MissingOrUnknownCookieReturns401()
    {
        await using var h = await GuardHarness.CreateAsync();

        var none = await h.GetAsync("/test/view", null);
        var unknown = await h.GetAsync("/test/view", "httthd.session=not-a-real-token");

        Assert.Equal(HttpStatusCode.Unauthorized, none.StatusCode);
        Assert.Contains("SESSION_INVALID", await none.Content.ReadAsStringAsync());
        Assert.Equal("no-store", none.Headers.CacheControl?.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
    }

    [Fact]
    public async Task LoggedOutSessionReturns401()
    {
        await using var h = await GuardHarness.CreateAsync();
        h.Permissions.Grant("USER_VIEW");
        var cookie = await h.LoginAsync();
        await h.PostAsync("/api/auth/logout", cookie);

        var response = await h.GetAsync("/test/view", cookie);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AccountWithoutPermissionReturns403Forbidden()
    {
        await using var h = await GuardHarness.CreateAsync();
        var cookie = await h.LoginAsync();

        var response = await h.GetAsync("/test/view", cookie);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("FORBIDDEN", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PermissionForAnotherCodeDoesNotOpenTheRoute()
    {
        await using var h = await GuardHarness.CreateAsync();
        h.Permissions.Grant("USER_CREATE");
        var cookie = await h.LoginAsync();

        var response = await h.GetAsync("/test/view", cookie);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GrantedPermissionReachesHandlerAndExposesActor()
    {
        await using var h = await GuardHarness.CreateAsync();
        h.Permissions.Grant("USER_VIEW");
        var cookie = await h.LoginAsync();

        var response = await h.GetAsync("/test/view", cookie);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(h.Store.Account.Id.ToString(), (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task ARouteCanAllowEitherViewingOrAssigningRoles()
    {
        await using var h = await GuardHarness.CreateAsync();
        var cookie = await h.LoginAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await h.GetAsync("/test/view-or-assign", cookie)).StatusCode);

        h.Permissions.Grant("ROLE_ASSIGN");
        Assert.Equal(HttpStatusCode.OK, (await h.GetAsync("/test/view-or-assign", cookie)).StatusCode);

        h.Permissions.Revoke("ROLE_ASSIGN");
        h.Permissions.Grant("ROLE_VIEW");
        Assert.Equal(HttpStatusCode.OK, (await h.GetAsync("/test/view-or-assign", cookie)).StatusCode);
    }

    [Fact]
    public async Task LockedAccountReturns423EvenWithPermission()
    {
        await using var h = await GuardHarness.CreateAsync();
        h.Permissions.Grant("USER_VIEW");
        var cookie = await h.LoginAsync();
        h.Store.Account = h.Store.Account with { IsLocked = true };

        var response = await h.GetAsync("/test/view", cookie);

        Assert.Equal((HttpStatusCode)423, response.StatusCode);
        Assert.Contains("ACCOUNT_LOCKED", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RestrictedSessionReturns403BeforePermissionIsChecked()
    {
        await using var h = await GuardHarness.CreateAsync(requiresPasswordChange: true);
        h.Permissions.Grant("USER_VIEW");
        var cookie = await h.LoginAsync();

        var response = await h.GetAsync("/test/view", cookie);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("SESSION_RESTRICTED", await response.Content.ReadAsStringAsync());
        Assert.Equal(0, h.Permissions.Calls);
    }

    [Fact]
    public async Task GrantAndRevokeTakeEffectOnTheVeryNextRequestWithTheSameCookie()
    {
        await using var h = await GuardHarness.CreateAsync();
        var cookie = await h.LoginAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await h.GetAsync("/test/view", cookie)).StatusCode);

        h.Permissions.Grant("USER_VIEW");
        Assert.Equal(HttpStatusCode.OK, (await h.GetAsync("/test/view", cookie)).StatusCode);

        h.Permissions.Revoke("USER_VIEW");
        Assert.Equal(HttpStatusCode.Forbidden, (await h.GetAsync("/test/view", cookie)).StatusCode);
    }

    [Fact]
    public async Task StateChangingRouteRejectsMissingOriginBeforeAnythingElse()
    {
        await using var h = await GuardHarness.CreateAsync();
        h.Permissions.Grant("USER_CREATE");
        var cookie = await h.LoginAsync();

        var noOrigin = await h.PostAsync("/test/create", cookie, origin: null);
        var badOrigin = await h.PostAsync("/test/create", cookie, origin: "https://evil.example.test");
        var good = await h.PostAsync("/test/create", cookie);

        Assert.Equal(HttpStatusCode.Forbidden, noOrigin.StatusCode);
        Assert.Contains("CSRF_ORIGIN_INVALID", await noOrigin.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, badOrigin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
    }

    [Fact]
    public async Task GetActorWithoutGuardThrows()
    {
        var context = new DefaultHttpContext();
        await Task.CompletedTask;
        Assert.Throws<InvalidOperationException>(() => context.GetActor());
    }

    private sealed class FakePermissionService : IPermissionService
    {
        private readonly HashSet<string> _codes = new(StringComparer.Ordinal);
        public int Calls { get; private set; }
        public void Grant(string code) => _codes.Add(code);
        public void Revoke(string code) => _codes.Remove(code);

        public Task<IReadOnlySet<string>> GetEffectivePermissionsAsync(Guid accountId,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult<IReadOnlySet<string>>(_codes.ToHashSet(StringComparer.Ordinal));
        }

        public async Task<bool> HasPermissionAsync(Guid accountId, string permissionCode,
            CancellationToken cancellationToken = default) =>
            (await GetEffectivePermissionsAsync(accountId, cancellationToken)).Contains(permissionCode);
    }

    private sealed class GuardHarness : IAsyncDisposable
    {
        private const string Origin = "https://app.example.test";
        private readonly WebApplication _app;
        private readonly HttpClient _client;
        public FakePermissionService Permissions { get; }
        public GuardAuthStore Store { get; }

        private GuardHarness(WebApplication app, HttpClient client, FakePermissionService permissions,
            GuardAuthStore store)
        {
            _app = app;
            _client = client;
            Permissions = permissions;
            Store = store;
        }

        public static async Task<GuardHarness> CreateAsync(bool requiresPasswordChange = false)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Environment.EnvironmentName = "Testing";
            builder.WebHost.UseTestServer();
            var passwords = new PasswordHashService();
            var store = new GuardAuthStore(new AuthAccount(Guid.NewGuid(), "duong", "duong@example.com",
                "Dương", passwords.Hash("ValidPass1"), false, requiresPasswordChange));
            var permissions = new FakePermissionService();
            builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
            builder.Services.AddAuthCors(builder.Configuration);
            builder.Services.AddSingleton<IPasswordHashService>(passwords);
            builder.Services.AddSingleton<IAuthStore>(store);
            builder.Services.AddSingleton(new AuthSessionOptions(TimeSpan.FromHours(8),
                TimeSpan.FromDays(7), TimeSpan.FromMinutes(30)));
            builder.Services.AddScoped<AuthService>();
            builder.Services.AddSingleton<IPermissionService>(permissions);
            var app = builder.Build();
            app.UseCors(AuthCors.PolicyName);
            app.MapAuthEndpoints();
            app.MapGet("/test/view", (HttpContext context) => Results.Ok(context.GetActor().AccountId))
                .RequirePermission("USER_VIEW");
            app.MapPost("/test/create", () => Results.Ok()).RequirePermission("USER_CREATE");
            app.MapGet("/test/view-or-assign", () => Results.Ok())
                .RequireAnyPermission("ROLE_VIEW", "ROLE_ASSIGN");
            await app.StartAsync();
            var client = app.GetTestClient();
            client.BaseAddress = new Uri(Origin);
            return new GuardHarness(app, client, permissions, store);
        }

        public async Task<string> LoginAsync()
        {
            var response = await PostAsync("/api/auth/login", null,
                JsonContent.Create(new { identifier = "duong", password = "ValidPass1", rememberSession = false }));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';')[0];
        }

        public Task<HttpResponseMessage> GetAsync(string path, string? cookie)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (cookie is not null) request.Headers.Add("Cookie", cookie);
            return _client.SendAsync(request);
        }

        public Task<HttpResponseMessage> PostAsync(string path, string? cookie, HttpContent? body = null,
            string? origin = Origin)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = body };
            if (origin is not null) request.Headers.Add("Origin", origin);
            if (cookie is not null) request.Headers.Add("Cookie", cookie);
            return _client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            _client.Dispose();
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }

    private sealed class GuardAuthStore(AuthAccount account) : IAuthStore
    {
        public AuthAccount Account { get; set; } = account;
        private readonly List<AuthSessionRecord> _sessions = [];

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
        public Task<AuthSessionRecord?> FindSessionAsync(string tokenHash,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_sessions.SingleOrDefault(session => session.TokenHash == tokenHash));
        public Task<bool> TryCreateSessionAsync(AuthSessionRecord session, string expectedPasswordHash,
            CancellationToken cancellationToken = default)
        {
            if (Account.IsLocked || Account.PasswordHash != expectedPasswordHash) return Task.FromResult(false);
            _sessions.Add(session);
            return Task.FromResult(true);
        }
        public Task<bool> TryChangePasswordAndRevokeAsync(Guid accountId, string currentTokenHash,
            string expectedPasswordHash, string newPasswordHash, DateTimeOffset now,
            CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> RevokeSessionAsync(string tokenHash, DateTimeOffset now,
            CancellationToken cancellationToken = default)
        {
            var index = _sessions.FindIndex(s => s.TokenHash == tokenHash && s.RevokedAtUtc is null);
            if (index < 0) return Task.FromResult(false);
            _sessions[index] = _sessions[index] with { RevokedAtUtc = now };
            return Task.FromResult(true);
        }
    }
}
