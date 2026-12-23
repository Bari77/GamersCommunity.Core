using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GamersCommunity.Core.Tests;

/// <summary>
/// What the container of every game must hold. The real host is built but not started, so these run everywhere.
/// </summary>
/// <typeparam name="TContext">Database of the game.</typeparam>
/// <param name="main">Entry point of the consumer.</param>
public abstract class ConsumerCompositionTests<TContext>(Func<string[], Task> main)
    where TContext : DbContext
{
    [Fact]
    public async Task Manifest_and_registered_services_match()
    {
        using var host = await ConsumerProcess.BuildHostAsync(main);
        using var scope = host.Services.CreateScope();
        var services = scope.ServiceProvider.GetServices<IBusService>()
            .Select(s => (s.Type.ToString(), s.Resource)).ToList();
        var manifest = GameManifestFile.Load().Resources.Select(r => (r.Type.ToString(), r.Name)).ToList();

        Assert.Equal(services.Distinct(), services);
        Assert.Empty(manifest.Except(services));
        Assert.Empty(services.Where(s => s.Item1 == nameof(BusServiceTypeEnum.DATA)).Except(manifest));
    }

    [Fact]
    public async Task Model_has_no_change_without_a_migration()
    {
        using var host = await ConsumerProcess.BuildHostAsync(main);
        using var scope = host.Services.CreateScope();

        Assert.False(scope.ServiceProvider.GetRequiredService<TContext>().Database.HasPendingModelChanges());
    }
}
