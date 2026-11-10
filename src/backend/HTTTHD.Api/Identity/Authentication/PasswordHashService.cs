using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;

namespace HTTTHD.Api.Identity.Authentication;

public interface IPasswordHashService
{
    string DummyHash { get; }
    string Hash(string password);
    bool Verify(string hash, string password);
}

public sealed class PasswordHashService : IPasswordHashService
{
    private readonly PasswordHasher<object> _hasher = new();
    private readonly object _user = new();

    public string DummyHash { get; }

    public PasswordHashService()
    {
        DummyHash = Hash(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
    }

    public string Hash(string password) => _hasher.HashPassword(_user, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(_user, hash, password) != PasswordVerificationResult.Failed;
}
