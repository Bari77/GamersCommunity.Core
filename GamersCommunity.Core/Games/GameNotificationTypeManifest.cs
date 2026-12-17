namespace GamersCommunity.Core.Games;

/// <summary>
/// Kind of notification a game may send through the platform notification center. Players see each declared kind
/// in their notification preferences and can turn it off.
/// </summary>
public sealed record GameNotificationTypeManifest
{
    /// <summary>
    /// Identifier of the kind, unique within the game, e.g. <c>guild_application</c>. Never change it once released:
    /// the players' preferences are stored against it.
    /// </summary>
    public string Key { get; init; } = string.Empty;

    /// <summary>
    /// Name shown in the preferences, by language code. <c>en</c> is required and used when the reader's language is missing.
    /// </summary>
    public IReadOnlyDictionary<string, string> Label { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Optional sentence under the name, by language code.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Description { get; init; }

    /// <summary>
    /// Whether players who never touched their preferences receive this kind.
    /// </summary>
    public bool EnabledByDefault { get; init; } = true;
}
