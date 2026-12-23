namespace GamersCommunity.Core.Links;

/// <summary>
/// The player, guild or team a list of links belongs to.
/// </summary>
public readonly record struct LinkOwner(int Id, Guid PublicId);
