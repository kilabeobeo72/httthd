namespace HTTTHD.Api.Identity.Data;

public sealed class UserAccount
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string CitizenId { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsLocked { get; set; }
    public bool RequiresPasswordChange { get; set; }
    public bool IsBootstrapAdmin { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}
