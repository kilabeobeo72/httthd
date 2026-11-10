using HTTTHD.Api.Data;

namespace HTTTHD.Tests.Identity;

public sealed class AuthPostgresTests
{
    [Fact]
    public void EfAuthStoreIsAvailableForRuntime()
    {
        Assert.NotNull(typeof(AppDbContext).Assembly.GetType(
            "HTTTHD.Api.Identity.Authentication.EfAuthStore"));
    }
}
