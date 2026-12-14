namespace GamersCommunity.Core.Events;

/// <summary>
/// Published by the Platform at startup, on each <see cref="GameDiscoveryRequestedEvent"/>, at a slow regular interval, and
/// whenever a game is registered, enabled or disabled.
/// </summary>
/// <remarks>
/// Always carries the full list, so a subscriber only needs the latest one.
/// </remarks>
public sealed record GameCatalogEvent : IntegrationEvent
{
    public override string Type => IntegrationEventTypes.GameCatalog;

    /// <summary>
    /// Microservice identifiers of the games open to the public.
    /// </summary>
    public IReadOnlyList<string> EnabledGameIds { get; init; } = [];
}
