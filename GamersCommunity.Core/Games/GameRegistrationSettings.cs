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
    /// Time between two announcements. The Gateway and the Platform forget nothing while they run; this only
    /// bounds how long they need to find the game again after a restart.
    /// </summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(10);
}
