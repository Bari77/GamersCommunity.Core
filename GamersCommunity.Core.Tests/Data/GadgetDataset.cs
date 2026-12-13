using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Tests.Data;

public sealed class GadgetDataset : IFakeDataset<GadgetDbContext>
{
    public static readonly Guid FirstPublicId = Guid.Parse("7d1f1b1e-6c0f-4c55-9d11-0a6f0f1f2a3b");

    public GadgetDbContext CreateFakeContext()
    {
        var context = new GadgetDbContext(new DbContextOptionsBuilder<GadgetDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Gadgets.AddRange(
            new Gadget { Id = 1, PublicId = FirstPublicId, Name = "first" },
            new Gadget { Id = 2, PublicId = Guid.NewGuid(), Name = "second" });
        context.SaveChanges();
        context.ChangeTracker.Clear();
        return context;
    }
}
