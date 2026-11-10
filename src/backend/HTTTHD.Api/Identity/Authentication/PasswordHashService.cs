using Microsoft.AspNetCore.Identity;

namespace HTTTHD.Api.Identity.Authentication;

public sealed class PasswordHashService
{
    private readonly PasswordHasher<object> _hasher = new();
    private readonly object _user = new();

    public string Hash(string password) => _hasher.HashPassword(_user, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(_user, hash, password) != PasswordVerificationResult.Failed;
}
