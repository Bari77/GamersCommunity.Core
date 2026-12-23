using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Platform;

public interface IPlatformModeratorsClient
{
    /// <summary>
    /// Refuses the call unless the caller moderates the game on Platform: administrators and moderators
    /// of the site, and those of this game.
    /// </summary>
    /// <param name="message">Request whose caller is checked.</param>
    /// <param name="gameId">Microservice id of the game (<see cref="Games.GameManifest.Id"/>).</param>
    /// <param name="ct">Cancellation token.</param>
    Task EnsureGameModeratorAsync(BusMessage message, string gameId, CancellationToken ct = default);
}
