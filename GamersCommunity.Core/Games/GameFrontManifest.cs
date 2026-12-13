namespace GamersCommunity.Core.Games;

/// <summary>
/// Where the shell finds the pages and the static files of a game.
/// </summary>
public sealed record GameFrontManifest
{
    /// <summary>
    /// Public base URL of the game's front. Depends on the environment: it comes from the
    /// <see cref="GameRegistrationSettings"/>, not from <c>game.json</c>.
    /// </summary>
    public string Url { get; init; } = string.Empty;

    /// <summary>
    /// Native Federation remote name, e.g. <c>worldOfWarcraft</c>.
    /// </summary>
    public string Remote { get; init; } = string.Empty;

    /// <summary>
    /// Exposed module holding the routes.
    /// </summary>
    public string Module { get; init; } = "./Routes";

    /// <summary>
    /// Name of the routes constant exported by <see cref="Module"/>.
    /// </summary>
    public string Export { get; init; } = string.Empty;

    /// <summary>
    /// Path of the logo, relative to <see cref="Url"/>.
    /// </summary>
    public string Logo { get; init; } = string.Empty;
}
