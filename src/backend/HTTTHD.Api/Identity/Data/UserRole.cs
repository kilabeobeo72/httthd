namespace HTTTHD.Api.Identity.Data;

public sealed class UserRole
{
    public Guid UserAccountId { get; set; }
    public Guid RoleId { get; set; }
}
