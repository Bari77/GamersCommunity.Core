namespace GamersCommunity.Core.Games;

/// <summary>
/// Everything the platform needs to know about a game. Each game ships its own (<c>game.json</c>) and
/// announces it on the bus, so that nothing outside the game's repository has to name the game.
/// </summary>
public sealed record GameManifest
{
    /// <summary>
    /// Root segment of the game in the shell URLs, e.g. <c>world-of-warcraft</c>. Never change it once released:
    /// it identifies the game.
    /// </summary>
    public string Slug { get; init; } = string.Empty;

    /// <summary>
    /// Microservice identifier used by the Gateway: the slug without its dashes, e.g. <c>worldofwarcraft</c>.
    /// </summary>
    public string Id => Slug.Replace("-", string.Empty, StringComparison.Ordinal);

    /// <summary>
    /// Bus queue of the game's microservice. Derived from <see cref="Id"/> so that a game cannot point at
    /// the queue of another microservice.
    /// </summary>
    public string Queue => $"{Id}_queue";

    public string Title { get; init; } = string.Empty;

    /// <summary>
    /// Genre the game is listed under, e.g. <c>MMORPG</c>. Created by the platform when it is new.
    /// </summary>
    public string Genre { get; init; } = string.Empty;

    public GameFrontManifest Front { get; init; } = new();

    public IReadOnlyList<GameLinkManifest> Navigation { get; init; } = [];

    /// <summary>
    /// Search box of the context bar, or null when the game has none.
    /// </summary>
    public GameLinkManifest? Search { get; init; }

    /// <summary>
    /// Resources the Gateway exposes for this game. Anything not listed here is unreachable.
    /// </summary>
    public IReadOnlyList<GameResourceManifest> Resources { get; init; } = [];

    /// <summary>
    /// Kinds of notification the game sends through the platform notification center (see
    /// <see cref="Notifications.IGameNotifier"/>). A notification of an undeclared kind is refused.
    /// </summary>
    public IReadOnlyList<GameNotificationTypeManifest> Notifications { get; init; } = [];

    /// <summary>
    /// Version of the game's microservice (<see cref="Hosting.ServiceVersion"/>), filled at startup: never written in
    /// <c>game.json</c>. Null when unknown, and from games built before Core 10.5.0.
    /// </summary>
    public string? Version { get; init; }
}
