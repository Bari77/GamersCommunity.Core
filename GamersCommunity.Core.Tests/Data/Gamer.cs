using GamersCommunity.Core.Players;

namespace GamersCommunity.Core.Tests.Data;

public sealed class Gamer : IGamePlayer
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }

    public Guid? IdKeycloak { get; set; }

    public Guid? PlatformUserPublicId { get; set; }
}
