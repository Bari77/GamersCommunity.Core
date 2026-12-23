namespace GamersCommunity.Core.Moderation;

/// <summary>
/// Settings of <see cref="MessageRules"/>, read from the <c>MessageRules</c> section. Every list adds to the
/// defaults of the code, so a word or a site can be handled without a release.
/// </summary>
public sealed class MessageRulesOptions
{
    public const string SectionName = "MessageRules";

    /// <summary>
    /// Words or expressions refused on top of <see cref="BlockedWords.Default"/>.
    /// </summary>
    public List<string> BlockedWords { get; set; } = [];

    /// <summary>
    /// Words of the default list to let through.
    /// </summary>
    public List<string> AllowedWords { get; set; } = [];

    /// <summary>
    /// Sites a message may link to, subdomains included (<c>example.com</c>). Any other link is refused.
    /// </summary>
    public List<string> AllowedLinkHosts { get; set; } = [];

    public int RepeatWindowMinutes { get; set; } = 60;
}
