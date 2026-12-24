namespace GamersCommunity.Core.AccountData;

/// <summary>
/// A guild or team the player leads, and who leads it once their account is deleted. Shown before they confirm.
/// </summary>
public sealed record AccountLeadership
{
    /// <summary>Name of the guild or team, as its members know it.</summary>
    public required string Group { get; init; }

    /// <summary>Name of the next leader, or null when nobody is left and the group is disbanded.</summary>
    public string? Successor { get; init; }
}
