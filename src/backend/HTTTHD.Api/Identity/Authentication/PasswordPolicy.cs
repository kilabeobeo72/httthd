namespace HTTTHD.Api.Identity.Authentication;

public static class PasswordPolicy
{
    public static bool IsValid(string? value) =>
        value is { Length: >= 8 } &&
        value.Any(char.IsUpper) &&
        value.Any(char.IsLower) &&
        value.Any(char.IsDigit);
}
