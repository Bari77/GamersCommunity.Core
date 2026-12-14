using GamersCommunity.Core.Games;

namespace GamersCommunity.Core.Events;

/// <summary>
/// Published by every game at startup, on each <see cref="GameDiscoveryRequestedEvent"/>, and at a slow regular interval while it runs.
/// </summary>
/// <remarks>
/// Silence never means that a game was removed: only the Platform decides that, see <see cref="GameCatalogEvent"/>.
/// </remarks>
public sealed record GameAnnouncedEvent : IntegrationEvent
{
    public override string Type => IntegrationEventTypes.GameAnnounced;

    public GameManifest Game { get; init; } = new();
}
