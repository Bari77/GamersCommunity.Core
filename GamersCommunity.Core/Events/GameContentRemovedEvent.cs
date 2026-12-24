using System.Net;
using System.Text.RegularExpressions;
using GamersCommunity.Core.Moderation;

namespace GamersCommunity.Core.Events;

/// <summary>
/// Published by a game on <see cref="IntegrationExchanges.GameNotifications"/> when someone else than its author takes a
/// content down. The Platform tells the author what was removed, why, and how to contest it.
/// </summary>
/// <remarks>
/// Add it to the outbox before saving the removal, so that the author is told whenever the content is gone. Not a
/// notification kind of the game: the author cannot turn it off.
/// </remarks>
public sealed partial record GameContentRemovedEvent : IntegrationEvent
{
    public const int MaxExcerptLength = 500;

    public override string Type => IntegrationEventTypes.GameContentRemoved;

    /// <summary>
    /// Slug of the sending game.
    /// </summary>
    public string Game { get; init; } = string.Empty;

    /// <summary>
    /// Platform account of the author.
    /// </summary>
    public Guid AuthorPlatformUserPublicId { get; init; }

    /// <summary>
    /// What was removed, in plain text, cut to <see cref="MaxExcerptLength"/>. See <see cref="ExcerptOf"/>.
    /// </summary>
    public string Excerpt { get; init; } = string.Empty;

    /// <summary>
    /// Broken rule, one of <see cref="ConductRules"/>.
    /// </summary>
    public string Rule { get; init; } = string.Empty;

    public string Explanation { get; init; } = string.Empty;

    /// <summary>
    /// Plain text of a message or of a rich text post.
    /// </summary>
    /// <param name="body">Body as stored by the game.</param>
    /// <param name="isHtml">True for a rich text post.</param>
    public static string ExcerptOf(string body, bool isHtml = false)
    {
        var text = isHtml ? WebUtility.HtmlDecode(Tags().Replace(body, " ")) : body;
        text = Spaces().Replace(text, " ").Trim();
        return text.Length <= MaxExcerptLength ? text : $"{text[..(MaxExcerptLength - 1)]}…";
    }

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tags();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
