using HTTTHD.Api.BusinessAssistant;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Authentication;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Identity.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using HTTTHD.Api.Workflow;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Pricing;
using HTTTHD.Api.Signing;

namespace HTTTHD.Tests.Customers;

/// <summary>
/// Shared HTTP test host over a throwaway PostgreSQL database: auth, customer and contract routes behind a
/// TestServer. Accounts: admin, sales1 and sales2 (role SALES), nobody (no role). Calls are sequential.
/// </summary>
internal static class ApiHarness
{
    public const string AppOrigin = "https://app.example.test";
    public const string Password = "StrongPass1";
    private static readonly IdentityBootstrapOptions Bootstrap =
        new("admin", "admin@example.com", "System Admin", "123456789012", "0123456789", Password);

    public sealed record ApiResult(HttpStatusCode Status, JsonElement Body, string? CacheControl)
    {
        public string? Str(string name) =>
            Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty(name, out var value) &&
            value.ValueKind == JsonValueKind.String ? value.GetString() : null;

        public string? Field(string name) =>
            Body.ValueKind == JsonValueKind.Object && Body.TryGetProperty("fields", out var fields) &&
            fields.TryGetProperty(name, out var value) ? value.GetString() : null;

        public List<JsonElement> Items() => Body.GetProperty("items").EnumerateArray().ToList();
    }

    public sealed class ApiContext(AppDbContext db, HttpClient client)
    {
        public AppDbContext Db { get; } = db;

        public async Task<ApiResult> CallAsync(HttpMethod method, string path, string? cookie, object? body = null,
            string origin = AppOrigin, string? idempotencyKey = null)
        {
            using var request = new HttpRequestMessage(method, path);
            if (method != HttpMethod.Get) request.Headers.Add("Origin", origin);
            if (cookie is not null) request.Headers.Add("Cookie", cookie);
            if (idempotencyKey is not null) request.Headers.Add("Idempotency-Key", idempotencyKey);
            if (body is not null) request.Content = JsonContent.Create(body);
            using var response = await client.SendAsync(request);
            var raw = await response.Content.ReadAsStringAsync();
            var json = string.IsNullOrWhiteSpace(raw) ? default : JsonDocument.Parse(raw).RootElement.Clone();
            return new ApiResult(response.StatusCode, json, response.Headers.CacheControl?.NoStore == true ? "no-store" : null);
        }

        public sealed record FileResult(HttpStatusCode Status, byte[] Bytes, string? ContentType, string? FileName,
            string? CacheControl);

        public async Task<ApiResult> CallMultipartAsync(HttpMethod method, string path, string? cookie, string? fileName,
            string? contentType, byte[]? bytes, string origin = AppOrigin)
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add("Origin", origin);
            if (cookie is not null) request.Headers.Add("Cookie", cookie);
            var form = new MultipartFormDataContent();
            if (bytes is not null)
            {
                var part = new ByteArrayContent(bytes);
                if (contentType is not null) part.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
                form.Add(part, "file", fileName ?? "file.pdf");
            }
            else form.Add(new StringContent("x"), "other");
            request.Content = form;
            using var response = await client.SendAsync(request);
            var raw = await response.Content.ReadAsStringAsync();
            var json = string.IsNullOrWhiteSpace(raw) ? default : JsonDocument.Parse(raw).RootElement.Clone();
            return new ApiResult(response.StatusCode, json, response.Headers.CacheControl?.NoStore == true ? "no-store" : null);
        }

        public async Task<FileResult> DownloadAsync(string path, string? cookie)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (cookie is not null) request.Headers.Add("Cookie", cookie);
            using var response = await client.SendAsync(request);
            return new FileResult(response.StatusCode, await response.Content.ReadAsByteArrayAsync(),
                response.Content.Headers.ContentType?.MediaType, response.Content.Headers.ContentDisposition?.FileName?.Trim('"'),
                response.Headers.CacheControl?.NoStore == true ? "no-store" : null);
        }

        // Returns "name=value" of the session cookie.
        public async Task<string> LoginAsync(string userName)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login");
            request.Headers.Add("Origin", AppOrigin);
            request.Content = JsonContent.Create(new { identifier = userName, password = Password, rememberSession = false });
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';')[0];
        }
    }

    public static async Task WithApiAsync(Func<ApiContext, Task> run, Action<IServiceCollection>? configureServices = null,
        TimeProvider? testClock = null)
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")) { Database = "postgres" };
        var name = "httthd_custapi_" + Guid.NewGuid().ToString("N");
        await using var admin = new NpgsqlConnection(connection.ConnectionString);
        await admin.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin))
            await create.ExecuteNonQueryAsync();
        try
        {
            connection.Database = name;
            await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(connection.ConnectionString).Options);
            await db.Database.MigrateAsync();
            await new IdentitySeeder(db).SeedAsync(Bootstrap);
            var passwords = new PasswordHashService();
            var adminAccount = await db.UserAccounts.SingleAsync(a => a.IsBootstrapAdmin);
            adminAccount.RequiresPasswordChange = false;
            var salesRole = await db.Roles.SingleAsync(role => role.Code == "SALES");
            var accountingRole = await db.Roles.SingleAsync(role => role.Code == "ACCOUNTING");
            AddAccount(db, passwords, "sales1", 1, salesRole.Id);
            AddAccount(db, passwords, "sales2", 2, salesRole.Id);
            AddAccount(db, passwords, "accounting1", 4, accountingRole.Id);
            AddAccount(db, passwords, "nobody", 3, null);
            await db.SaveChangesAsync();

            var clock = testClock ?? TimeProvider.System;
            var options = new AuthSessionOptions(TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromMinutes(30));
            var builder = WebApplication.CreateBuilder();
            builder.Environment.EnvironmentName = "Testing";
            builder.WebHost.UseTestServer();
            builder.Services.AddSingleton(clock);
            builder.Services.AddSingleton(new AuthService(new EfAuthStore(db), passwords, clock, options));
            builder.Services.AddSingleton<IPermissionService>(new PermissionService(db));
            var fileStore = new InMemoryFileStore();
            builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connection.ConnectionString));
            builder.Services.AddScoped<IPermissionService, PermissionService>();
            builder.Services.AddScoped<RecordScopeService>();
            builder.Services.AddScoped<CodeSequenceService>();
            builder.Services.AddSingleton<IContractFileStore>(fileStore);
            builder.Services.AddScoped<CustomerService>();
            builder.Services.AddScoped<ContractService>();
            builder.Services.AddScoped<ContractAttachmentService>();
            builder.Services.AddWorkflowServices();
            builder.Services.AddContractLifecycle();
            builder.Services.AddPaymentServices();
            builder.Services.AddPricingServices();
            builder.Services.AddSigningServices();
            builder.Services.AddBusinessAssistantServices();
            configureServices?.Invoke(builder.Services);
            await using var app = builder.Build();
            app.MapAuthEndpoints();
            app.MapCustomerEndpoints();
            app.MapContractEndpoints();
            app.MapContractChangeEndpoints();
            app.MapWorkflowEndpoints();
            app.MapPaymentEndpoints();
            app.MapPricingEndpoints();
            app.MapSigningEndpoints();
            app.MapBusinessAssistantEndpoints();
            await app.StartAsync();
            using var client = app.GetTestClient();
            client.BaseAddress = new Uri(AppOrigin);

            await run(new ApiContext(db, client));
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private static void AddAccount(AppDbContext db, IPasswordHashService passwords, string userName, int serial, Guid? roleId)
    {
        var account = new UserAccount
        {
            Id = Guid.NewGuid(), UserName = userName, Email = userName + "@example.com", FullName = userName,
            CitizenId = $"0000000005{serial:00}", PhoneNumber = $"00000005{serial:00}",
            PasswordHash = passwords.Hash(Password), RequiresPasswordChange = false, CreatedAtUtc = DateTimeOffset.UtcNow
        };
        db.UserAccounts.Add(account);
        if (roleId is { } id) db.UserRoles.Add(new UserRole { UserAccountId = account.Id, RoleId = id });
    }
}
