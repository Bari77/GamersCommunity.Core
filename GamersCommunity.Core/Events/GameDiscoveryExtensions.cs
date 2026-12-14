namespace GamersCommunity.Core.Events;

/// <summary>
/// Shortcut to ask the games and the Platform to publish their state now.
/// </summary>
public static class GameDiscoveryExtensions
{
    /// <summary>
    /// Publishes a <see cref="GameDiscoveryRequestedEvent"/>. Call it once the queues that read the answers are bound.
    /// </summary>
    public static Task RequestGameDiscoveryAsync(this IIntegrationEventPublisher publisher, CancellationToken ct = default) =>
        publisher.PublishAsync(IntegrationExchanges.GameDiscovery, new GameDiscoveryRequestedEvent(), ct);
}
