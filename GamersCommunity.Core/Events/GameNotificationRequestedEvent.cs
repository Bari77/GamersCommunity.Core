using GamersCommunity.Core.Notifications;

namespace GamersCommunity.Core.Events;

/// <summary>
/// Published by a game (see <see cref="IGameNotifier"/>) for the Platform to store and push a notification.
/// </summary>
public sealed record GameNotificationRequestedEvent : IntegrationEvent
{
    public override string Type => IntegrationEventTypes.GameNotificationRequested;

    /// <summary>
    /// Slug of the sending game. The Platform checks the kind against that game's stored manifest.
    /// </summary>
    public string Game { get; init; } = string.Empty;

    public GameNotification Notification { get; init; } = new();
}
