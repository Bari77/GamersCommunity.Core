namespace GamersCommunity.Core.Events;

/// <summary>
/// Fanout exchanges used to broadcast integration events between microservices.
/// </summary>
/// <remarks>
/// Publishers do not know their subscribers: they publish once on the exchange, and each
/// interested microservice binds its own durable queue to it. Adding a new subscriber therefore
/// requires no change on the publishing side.
/// </remarks>
public static class IntegrationExchanges
{
    /// <summary>
    /// Broadcasts state owned by the Platform microservice (identity, presence, ...).
    /// </summary>
    public const string PlatformEvents = "platform_events";

    /// <summary>
    /// Carries the manifest of every running game. Sent on request and repeated, hence read through transient queues.
    /// </summary>
    public const string GameAnnouncements = "game_announcements";

    /// <summary>
    /// Carries the list of enabled games, owned by the Platform. Sent on request and repeated, hence read through transient queues.
    /// </summary>
    public const string GameCatalog = "game_catalog";

    /// <summary>
    /// Carries the requests of a Gateway or Platform that just bound its queues: every game announces itself and the
    /// Platform publishes its catalog at once, instead of waiting for their next periodic emission.
    /// </summary>
    public const string GameDiscovery = "game_discovery";

    /// <summary>
    /// Carries the notifications games ask the Platform to deliver. Read through a durable queue: a notification sent
    /// while the Platform is down is delivered when it comes back.
    /// </summary>
    public const string GameNotifications = "game_notifications";
}
