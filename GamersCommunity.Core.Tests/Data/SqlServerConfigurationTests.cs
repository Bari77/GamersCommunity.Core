using System.Net.Sockets;
using GamersCommunity.Core.Database;
using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Tests.Data;

/// <summary>
/// Checks the SQL Server provider without opening a connection.
/// </summary>
public class SqlServerConfigurationTests
{
    [Fact]
    public void Uses_sql_server_with_retries()
    {
        using var context = CreateContext();

        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);
        Assert.IsType<SqlServerRetryingExecutionStrategy>(context.Database.CreateExecutionStrategy());
    }

    [Fact]
    public void Translates_the_generic_lookup_to_sql()
    {
        using var context = CreateContext();
        var id = Guid.Parse("7d1f1b1e-6c0f-4c55-9d11-0a6f0f1f2a3b");

        var sql = context.Gadgets.Where(e => EF.Property<Guid>(e, "PublicId") == id).ToQueryString();

        Assert.Contains("FROM [Gadgets] AS [g]", sql);
        Assert.Contains("[g].[PublicId] = @", sql);
    }

    [Fact]
    public async Task An_unreachable_server_is_reported_as_unavailable()
    {
        await using var context = CreateContext();

        var error = await Assert.ThrowsAnyAsync<Exception>(() => context.Database.OpenConnectionAsync());

        Assert.True(SqlConnectivity.IsUnavailable(error), error.ToString());
        Assert.NotEmpty(SqlConnectivity.GetErrorMessage(error));
    }

    [Fact]
    public void Only_connectivity_errors_are_retried()
    {
        Assert.True(SqlConnectivity.IsUnavailable(new InvalidOperationException("x", new SocketException())));
        Assert.True(SqlConnectivity.IsUnavailable(new InvalidOperationException("likely due to a transient failure")));
        Assert.False(SqlConnectivity.IsUnavailable(new InvalidOperationException("There is already an object named 'Users'")));
        Assert.Equal("inner", SqlConnectivity.GetErrorMessage(new InvalidOperationException("outer", new ArgumentException("inner"))));
    }

    private static GadgetDbContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<GadgetDbContext>();
        builder.UseGamersCommunitySqlServer("Server=tcp:127.0.0.1,1;Database=none;User Id=none;Password=none;Connect Timeout=1;ConnectRetryCount=0;TrustServerCertificate=true");
        return new GadgetDbContext(builder.Options);
    }
}
