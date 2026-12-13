using GamersCommunity.Core.Database;

namespace GamersCommunity.Core.Tests.Data;

public sealed class Gadget : IKeyTable, IHasPublicId
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public string Name { get; set; } = "";

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }
}
