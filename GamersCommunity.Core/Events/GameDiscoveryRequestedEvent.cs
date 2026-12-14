namespace GamersCommunity.Core.Events;

/// <summary>
/// Asks every game to announce itself and the Platform to publish its catalog now.
/// </summary>
/// <remarks>
/// Sent by a service that keeps games in memory, once its transient queues are bound, so that a restart fills it again
/// in a second while the periodic emissions stay slow.
/// </remarks>
public sealed record GameDiscoveryRequestedEvent : IntegrationEvent
{
    public override string Type => IntegrationEventTypes.GameDiscoveryRequested;
}
