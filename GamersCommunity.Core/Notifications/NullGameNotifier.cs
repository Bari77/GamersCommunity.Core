namespace GamersCommunity.Core.Notifications;

/// <summary>
/// Stands in for <see cref="GameNotifier"/> when the game does not register itself (tests, tools): drops everything.
/// </summary>
public sealed class NullGameNotifier : IGameNotifier
{
    public Task NotifyAsync(GameNotification notification, CancellationToken ct = default) => Task.CompletedTask;
}
