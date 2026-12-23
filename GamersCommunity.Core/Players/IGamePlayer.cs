using GamersCommunity.Core.Database;

namespace GamersCommunity.Core.Players;

/// <summary>
/// What every game stores about the owner of a player sheet.
/// </summary>
public interface IGamePlayer : IKeyTable
{
    Guid PublicId { get; set; }

    /// <summary>Subject of the owner's token.</summary>
    Guid? IdKeycloak { get; set; }

    /// <summary>Platform account of the owner, null until Platform vouches for it.</summary>
    Guid? PlatformUserPublicId { get; set; }
}
