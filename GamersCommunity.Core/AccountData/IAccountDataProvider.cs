namespace GamersCommunity.Core.AccountData;

/// <summary>
/// Gives back, then erases, what a game holds about one player. Each game implements it on its own database: the
/// Platform never touches a game's tables. Both live together so that a new table is not forgotten in one of them.
/// </summary>
public interface IAccountDataProvider
{
    /// <param name="accountId">Account of the caller, taken from their token (<c>IGamePlayer.IdKeycloak</c>).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The data, serialized as it is, or null when the player never used the game.</returns>
    Task<object?> ExportAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Guilds and teams the player leads, with the leader <see cref="EraseAsync"/> would give them today.
    /// </summary>
    /// <param name="accountId">Account of the caller, taken from their token (<c>IGamePlayer.IdKeycloak</c>).</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<AccountLeadership>> ListLeadershipsAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Erases the player for good, and saves. Called again after a failure, or for a player who never used the
    /// game: it must then do nothing.
    /// </summary>
    /// <param name="accountId">Account that was deleted (<c>IGamePlayer.IdKeycloak</c>).</param>
    /// <param name="userPublicId">Platform user that was deleted (<c>IGamePlayer.PlatformUserPublicId</c>).</param>
    /// <param name="ct">Cancellation token.</param>
    Task EraseAsync(Guid accountId, Guid userPublicId, CancellationToken ct = default);
}
