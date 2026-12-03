using Xunit;

namespace HTTTHD.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HTTTHD_TEST_POSTGRES")))
            Skip = "Set HTTTHD_TEST_POSTGRES to run PostgreSQL migration and seed tests.";
    }
}
