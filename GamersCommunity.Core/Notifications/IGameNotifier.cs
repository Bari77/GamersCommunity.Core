namespace GamersCommunity.Core.Notifications;

/// <summary>
/// Sends a game's notifications to the platform notification center. Registered by
/// <see cref="Games.GameRegistrationExtensions.AddGameRegistration"/>.
/// </summary>
/// <remarks>
/// Best effort, never throws: a notification that breaks a rule, or that the bus cannot take, is logged and dropped, so
/// that the action that caused it still succeeds. Call it after the change is saved.
/// </remarks>
public interface IGameNotifier
{
    Task NotifyAsync(GameNotification notification, CancellationToken ct = default);
}
