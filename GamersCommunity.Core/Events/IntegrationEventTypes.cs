namespace GamersCommunity.Core.Events;

/// <summary>
/// Discriminator values carried by the <c>type</c> property of every integration event.
/// </summary>
public static class IntegrationEventTypes
{
    public const string UserIdentityChanged = "user.identity.changed";

    public const string UserDeleted = "user.deleted";

    public const string GameAnnounced = "game.announced";

    public const string GameCatalog = "game.catalog";
    public const string GameDiscoveryRequested = "game.discovery.requested";

    public const string GameNotificationRequested = "game.notification.requested";

    public const string GameContentRemoved = "game.content.removed";
}
