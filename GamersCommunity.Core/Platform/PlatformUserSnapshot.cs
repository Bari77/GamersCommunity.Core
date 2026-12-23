namespace GamersCommunity.Core.Platform;

/// <summary>
/// Copy of a Platform user's identity in a game's database, fed by <see cref="PlatformUserSnapshotSubscriber{TContext}"/>,
/// so a page shows a name without calling Platform.
/// </summary>
/// <remarks>
/// Platform owns this data. The copy holds no authorization state: roles, bans and mutes are always read from Platform.
/// </remarks>
public class PlatformUserSnapshot
{
    /// <summary>
    /// Public identifier of the Platform user, and primary key.
    /// </summary>
    public Guid PlatformUserPublicId { get; set; }

    public string Nickname { get; set; } = null!;

    public string Discriminator { get; set; } = null!;

    public string AvatarUrl { get; set; } = null!;

    /// <summary>
    /// <c>OccurredAt</c> of the event this row was built from. An older event is ignored.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}
