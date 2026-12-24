using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Platform;

public interface IPlatformReportsClient
{
    /// <summary>
    /// Sends a message written in a game to the moderators' queue of Platform, on behalf of the caller. The game
    /// quotes its own copy, so the reporter cannot make up what was written.
    /// </summary>
    /// <param name="message">Request of the player who reports.</param>
    /// <param name="authorPlatformUserPublicId">Platform account of the author.</param>
    /// <param name="source">Where it was written, as shown to the moderators.</param>
    /// <param name="body">What was written; a long text is cut.</param>
    /// <param name="linkUrl">Page of the site showing it.</param>
    /// <param name="ct">Cancellation token.</param>
    Task ReportMessageAsync(
        BusMessage message,
        Guid authorPlatformUserPublicId,
        string source,
        string body,
        string? linkUrl,
        CancellationToken ct = default);

    /// <summary>
    /// Same as <see cref="ReportMessageAsync"/>, with the rule the reporter chose and their own words.
    /// </summary>
    /// <param name="message">Request of the player who reports.</param>
    /// <param name="content">What is reported, and why.</param>
    /// <param name="ct">Cancellation token.</param>
    Task ReportContentAsync(BusMessage message, ReportedContent content, CancellationToken ct = default) =>
        ReportMessageAsync(message, content.AuthorPlatformUserPublicId, content.Source, content.Body, content.LinkUrl, ct);
}
