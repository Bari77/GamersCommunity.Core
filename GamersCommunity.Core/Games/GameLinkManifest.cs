namespace GamersCommunity.Core.Games;

/// <summary>
/// Link the shell shows for a game.
/// </summary>
public sealed record GameLinkManifest
{
    /// <summary>
    /// Path inside the game, e.g. <c>/search</c>.
    /// </summary>
    public string Path { get; init; } = string.Empty;

    /// <summary>
    /// Query parameters added to <see cref="Path"/>.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Query { get; init; }

    /// <summary>
    /// Path inside the game under which the link is also shown as active.
    /// </summary>
    public string? ActivePrefix { get; init; }

    /// <summary>
    /// Text by language code. <c>en</c> is required and used when the reader's language is missing.
    /// </summary>
    public IReadOnlyDictionary<string, string> Label { get; init; } = new Dictionary<string, string>();
}
