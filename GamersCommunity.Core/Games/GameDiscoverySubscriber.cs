using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.Options;
using Serilog;

namespace GamersCommunity.Core.Games;

/// <summary>
/// Hands every discovery request to <see cref="GameDiscoveryRequests"/>. Register it with
/// <see cref="GameDiscoveryServiceCollectionExtensions.AddGameDiscoveryResponder"/>.
/// </summary>
public sealed class GameDiscoverySubscriber(
    IOptions<RabbitMQSettings> opts,
    GameDiscoveryRequests requests,
    string microserviceId,
    ILogger logger) : IntegrationEventSubscriber(opts, logger)
{
    protected override string Exchange => IntegrationExchanges.GameDiscovery;

    protected override string Queue => IntegrationQueues.ForMicroservice(IntegrationExchanges.GameDiscovery, microserviceId);

    // A request that arrives while the service is down needs no answer: the service publishes at startup anyway.
    protected override bool Transient => true;

    protected override Task HandleAsync(string type, string json, CancellationToken ct)
    {
        if (type == IntegrationEventTypes.GameDiscoveryRequested)
            requests.Request();

        return Task.CompletedTask;
    }
}
