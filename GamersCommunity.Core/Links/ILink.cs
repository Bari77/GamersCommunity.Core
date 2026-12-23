using GamersCommunity.Core.Database;

namespace GamersCommunity.Core.Links;

/// <summary>
/// Shared shape of the tables holding the links pinned on a page (player, guild, team), so one service can serve them all.
/// </summary>
public interface ILink : IKeyTable
{
    Guid PublicId { get; set; }

    string Url { get; set; }

    string Label { get; set; }

    /// <summary>
    /// Social network key backing the card icon, such as <c>discord</c>; null for the generic link icon.
    /// </summary>
    string? Icon { get; set; }

    /// <summary>Rank inside the owner's list; ties are broken by creation date.</summary>
    int Position { get; set; }
}
