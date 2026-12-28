using HTTTHD.Api.BusinessAssistant;
using HTTTHD.Api.Agent;
using HTTTHD.Api.Common;
using HTTTHD.Api.Contracts;
using HTTTHD.Api.Conversations;
using HTTTHD.Api.Customers;
using HTTTHD.Api.Data;
using HTTTHD.Api.Identity.Accounts;
using HTTTHD.Api.Identity.Audit;
using HTTTHD.Api.Identity.Data;
using HTTTHD.Api.Identity.Authentication;
using HTTTHD.Api.Identity.Authorization;
using HTTTHD.Api.Identity.Roles;
using HTTTHD.Api.Workflow;
using HTTTHD.Api.Payments;
using HTTTHD.Api.Pricing;
using HTTTHD.Api.Signing;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings:Postgres is required.");
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IdentitySeeder>();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHashService, PasswordHashService>();
var restrictedMinutes = builder.Configuration.GetValue("Auth:RestrictedMinutes", 30);
if (restrictedMinutes <= 0) throw new InvalidOperationException("Auth:RestrictedMinutes must be positive.");
builder.Services.AddSingleton(new AuthSessionOptions(
    TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromMinutes(restrictedMinutes)));
builder.Services.AddScoped<IAuthStore, EfAuthStore>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<AccountAdminService>();
builder.Services.AddScoped<RoleAdminService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<CodeSequenceService>();
builder.Services.AddScoped<RecordScopeService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<ContractService>();
builder.Services.AddSingleton<IContractFileStore>(new LocalContractFileStore(
    builder.Configuration["Contracts:FileRoot"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "contract-files")));
builder.Services.AddScoped<ContractAttachmentService>();
builder.Services.AddWorkflowServices();
builder.Services.AddContractLifecycle();
builder.Services.AddPaymentServices(
    builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Payments:SampleBillingSource:Enabled"));
builder.Services.AddPricingServices();
builder.Services.AddSigningServices(builder.Configuration);
builder.Services.AddBusinessAssistantServices();
builder.Services.AddHostedService<WorkflowOutboxWorker>();
builder.Services.AddHostedService<ContractLifecycleWorker>();
builder.Services.AddAuthCors(builder.Configuration);
builder.Services.AddScoped<IConversationRepository, EfConversationRepository>();
builder.Services.AddScoped<ConversationService>();
builder.Services.AddSingleton(new AgentOptions(
    builder.Configuration["Agent:BaseUrl"] ?? "https://api.openai.com/v1",
    builder.Configuration["Agent:ApiKey"] ?? string.Empty,
    builder.Configuration["Agent:Model"] ?? string.Empty,
    builder.Configuration["Agent:SystemPrompt"] ?? "You are a helpful assistant. Reply in the user's language."));
builder.Services.AddHttpClient<IAgentClient, OpenAiCompatibleAgentClient>(client =>
    client.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<IdentitySeeder>().SeedAsync(new IdentityBootstrapOptions(
        builder.Configuration["Identity:BootstrapAdmin:UserName"],
        builder.Configuration["Identity:BootstrapAdmin:Email"],
        builder.Configuration["Identity:BootstrapAdmin:FullName"],
        builder.Configuration["Identity:BootstrapAdmin:CitizenId"],
        builder.Configuration["Identity:BootstrapAdmin:PhoneNumber"],
        builder.Configuration["Identity:BootstrapAdmin:Password"]), new IdentityDemoSeedOptions(
        app.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Identity:DemoAccounts:Enabled"),
        builder.Configuration["Identity:DemoAccounts:Password"]));
}

if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.UseCors(AuthCors.PolicyName);
app.MapAuthEndpoints();
app.MapAccountEndpoints();
app.MapRoleEndpoints();
app.MapAuditEndpoints();
app.MapCustomerEndpoints();
app.MapContractEndpoints();
app.MapContractChangeEndpoints();
app.MapWorkflowEndpoints();
app.MapPaymentEndpoints();
app.MapPricingEndpoints();
app.MapSigningEndpoints();
app.MapBusinessAssistantEndpoints();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/agent/chat", async (ChatRequest request, ConversationService service, CancellationToken cancellationToken) =>
{
    try
    {
        var result = await service.ChatAsync(request.ConversationId, request.Message, cancellationToken);
        return Results.Ok(result);
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound(new { error = "Conversation not found." });
    }
    catch (AgentUnavailableException exception)
    {
        return Results.Problem(exception.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapGet("/api/conversations/{id:guid}", async (Guid id, IConversationRepository repository, CancellationToken cancellationToken) =>
{
    var conversation = await repository.GetAsync(id, cancellationToken);
    return conversation is null
        ? Results.NotFound()
        : Results.Ok(new ConversationResponse(
            conversation.Id,
            conversation.CreatedAtUtc,
            conversation.Messages.OrderBy(message => message.Position)
                .Select(message => new MessageResponse(message.Role, message.Content, message.CreatedAtUtc))));
});

app.Run();

public sealed record ChatRequest(Guid? ConversationId, string? Message);
public sealed record MessageResponse(string Role, string Content, DateTimeOffset CreatedAtUtc);
public sealed record ConversationResponse(Guid Id, DateTimeOffset CreatedAtUtc, IEnumerable<MessageResponse> Messages);

public partial class Program;
