using GamersCommunity.Core.Database.Seed;
using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Tests.Data;

public sealed class GadgetSeed : KeyTableSeed<GadgetDbContext, Gadget>
{
    public override int Order => 2;

    protected override string TableName => "Gadgets";

    protected override IReadOnlyList<Gadget> Rows { get; } =
    [
        new() { Id = 1, PublicId = GadgetDataset.FirstPublicId, Name = "seeded" },
    ];

    protected override DbSet<Gadget> GetSet(GadgetDbContext db) => db.Gadgets;
}
