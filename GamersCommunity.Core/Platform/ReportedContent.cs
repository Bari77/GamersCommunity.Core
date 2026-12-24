using GamersCommunity.Core.Moderation;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// A content written in a game, sent to the moderators' queue of Platform. The game quotes its own copy, so the
/// reporter cannot make up what was written.
/// </summary>
public sealed record ReportedContent
{
    /// <summary>Platform account of the author.</summary>
    public Guid AuthorPlatformUserPublicId { get; init; }

    /// <summary>Where it was written, as shown to the moderators.</summary>
    public string Source { get; init; } = "";

    /// <summary>What was written; a long text is cut.</summary>
    public string Body { get; init; } = "";

    /// <summary>Page of the site showing it.</summary>
    public string? LinkUrl { get; init; }

    /// <summary>Rule the reporter chose, one of <see cref="ConductRules"/>. Platform refuses another value.</summary>
    public string? Rule { get; init; }

    /// <summary>Words of the reporter, optional.</summary>
    public string? Details { get; init; }
}
