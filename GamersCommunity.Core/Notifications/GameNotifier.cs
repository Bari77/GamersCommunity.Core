using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Outbox;
using Serilog;

namespace GamersCommunity.Core.Notifications;

/// <summary>
/// Publishes <see cref="GameNotificationRequestedEvent"/> on <see cref="IntegrationExchanges.GameNotifications"/>, through
/// the outbox when the game has one.
/// </summary>
public sealed class GameNotifier(GameManifest manifest, IIntegrationEventPublisher publisher, ILogger logger, IOutbox? outbox = null) : IGameNotifier
{
    public async Task NotifyAsync(GameNotification notification, CancellationToken ct = default)
    {
        var recipients = notification.Recipients.Where(r => r != Guid.Empty).Distinct().ToList();
        if (recipients.Count == 0)
            return;

        notification = notification with { Recipients = recipients };
        var errors = GameNotificationValidator.Validate(notification, manifest);
        if (errors.Count > 0)
        {
            logger.Error("Dropped notification '{Kind}': {Errors}", notification.Kind, string.Join(" ", errors));
            return;
        }

        try
        {
            var request = new GameNotificationRequestedEvent { Game = manifest.Slug, Notification = notification };
            if (outbox is null)
            {
                await publisher.PublishAsync(IntegrationExchanges.GameNotifications, request, ct);
                return;
            }

            outbox.Add(IntegrationExchanges.GameNotifications, request);
            await outbox.SaveAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Error(ex, "Could not send notification '{Kind}' to the Platform.", notification.Kind);
        }
    }
}
