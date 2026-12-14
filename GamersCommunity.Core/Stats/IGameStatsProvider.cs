namespace GamersCommunity.Core.Stats;

/// <summary>
/// Computes the figures a game shows on the administration dashboard. Each game implements it on its own
/// database: the Platform never reads a game's tables.
/// </summary>
public interface IGameStatsProvider
{
    /// <param name="now">Reference time, in UTC, for every "last 30 days" figure.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<GameStat>> CollectAsync(DateTime now, CancellationToken ct = default);
}
