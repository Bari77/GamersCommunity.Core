namespace GamersCommunity.Core.Games;

/// <summary>
/// Environment-specific part of a game's registration (<c>GameRegistration</c> configuration section).
/// </summary>
public sealed class GameRegistrationSettings
{
    public const string SectionName = "GameRegistration";

    /// <summary>
    /// False keeps the game out of the platform, e.g. for the template repository.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Public base URL of the game's front, as seen from the reader's browser.
    /// </summary>
    public string FrontUrl { get; set; } = string.Empty;

    /// <summary>
    /// Time between two periodic announcements. A restarted Gateway or Platform asks the games to announce themselves
    /// at once, so this is only a safety net, e.g. for a discovery request lost while the broker restarted.
    /// </summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(5);
}
