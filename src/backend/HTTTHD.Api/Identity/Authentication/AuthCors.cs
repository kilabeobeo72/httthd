namespace HTTTHD.Api.Identity.Authentication;

public static class AuthCors
{
    public const string PolicyName = "AuthFrontend";

    public static IServiceCollection AddAuthCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Auth:AllowedOrigins").GetChildren()
            .Select(entry => entry.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Cast<string>()
            .ToArray();
        services.AddCors(options => options.AddPolicy(PolicyName, policy =>
        {
            if (origins.Length > 0) policy.WithOrigins(origins);
            policy.WithMethods("GET", "POST").AllowAnyHeader().AllowCredentials();
        }));
        return services;
    }
}
