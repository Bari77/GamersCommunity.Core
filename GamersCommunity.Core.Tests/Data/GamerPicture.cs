using GamersCommunity.Core.Players;

namespace GamersCommunity.Core.Tests.Data;

public sealed class GamerPicture : IPlayerMedia
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }

    public string Url { get; set; } = "";

    public string? Caption { get; set; }

    public bool Share { get; set; }

    public int IdPlayer { get; set; }
}
