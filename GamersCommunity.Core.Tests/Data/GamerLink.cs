using GamersCommunity.Core.Links;

namespace GamersCommunity.Core.Tests.Data;

public sealed class GamerLink : ILink
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }

    public string Url { get; set; } = "";

    public string Label { get; set; } = "";

    public string? Icon { get; set; }

    public int Position { get; set; }

    public int IdPlayer { get; set; }
}
