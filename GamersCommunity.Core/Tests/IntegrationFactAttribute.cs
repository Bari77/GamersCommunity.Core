using Xunit;

namespace GamersCommunity.Core.Tests;

/// <summary>
/// Test that boots the consumer on a real SQL Server and a real RabbitMQ broker. Set <c>SQL_TEST_CONNECTION</c>
/// (no database name) and <c>RABBITMQ_TEST_HOST</c> to run it. Use a broker of its own: the consumer listens on its usual queue.
/// It is skipped on a workstation without them, and never skipped in CI.
/// </summary>
public sealed class IntegrationFactAttribute : FactAttribute
{
    public IntegrationFactAttribute()
    {
        if (!IsEnabled)
        {
            Skip = "Set SQL_TEST_CONNECTION and RABBITMQ_TEST_HOST to run the consumer on real infrastructure.";
        }
    }

    public static bool IsEnabled => Environment.GetEnvironmentVariable("CI") is not null
        || (Environment.GetEnvironmentVariable("SQL_TEST_CONNECTION") is not null
            && Environment.GetEnvironmentVariable("RABBITMQ_TEST_HOST") is not null);
}
