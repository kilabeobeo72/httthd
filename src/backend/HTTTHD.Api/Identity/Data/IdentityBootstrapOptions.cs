namespace HTTTHD.Api.Identity.Data;

public sealed record IdentityBootstrapOptions(
    string? UserName,
    string? Email,
    string? FullName,
    string? CitizenId,
    string? PhoneNumber,
    string? Password);
