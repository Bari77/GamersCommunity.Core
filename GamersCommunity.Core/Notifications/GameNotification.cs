namespace GamersCommunity.Core.Notifications;

/// <summary>
/// Notification a game asks the Platform to deliver to some of its users, through the platform notification center.
/// </summary>
/// <remarks>
/// Texts are written by the game, by language code: the shell shows the reader's language, or <c>en</c>.
/// </remarks>
public sealed record GameNotification
{
    /// <summary>
    /// Kind of the notification: one of the keys the game declares in the <c>notifications</c> of its manifest.
    /// </summary>
    public string Kind { get; init; } = string.Empty;

    /// <summary>
    /// Platform public ids of the users to notify. Users who turned this kind (or the whole game) off are skipped by the
    /// Platform; unknown ids are ignored.
    /// </summary>
    public IReadOnlyList<Guid> Recipients { get; init; } = [];

    /// <summary>
    /// Headline, by language code. <c>en</c> is required.
    /// </summary>
    public IReadOnlyDictionary<string, string> Title { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Optional detail line, by language code. When given, <c>en</c> is required.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Body { get; init; }

    /// <summary>
    /// Page opened when the notification is clicked: a path inside the game, e.g. <c>/guilds/42</c>. The Platform prefixes
    /// it with the game's root, so that a game can only link to its own pages.
    /// </summary>
    public string? Path { get; init; }
}
