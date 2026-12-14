using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Serilog;

namespace GamersCommunity.Core.Games;

/// <summary>
/// Registration of the services that answer discovery requests.
/// </summary>
public static class GameDiscoveryServiceCollectionExtensions
{
    /// <summary>
    /// Listens to discovery requests and exposes them through the <see cref="GameDiscoveryRequests"/> singleton, which
    /// the service's periodic publisher waits on.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="microserviceId">Identifier of the listening microservice, used to name its queue.</param>
    public static IServiceCollection AddGameDiscoveryResponder(this IServiceCollection services, string microserviceId)
    {
        services.TryAddSingleton<GameDiscoveryRequests>();
        services.AddHostedService(sp => new GameDiscoverySubscriber(
            sp.GetRequiredService<IOptions<RabbitMQSettings>>(),
            sp.GetRequiredService<GameDiscoveryRequests>(),
            microserviceId,
            sp.GetRequiredService<ILogger>()));
        return services;
    }
}
