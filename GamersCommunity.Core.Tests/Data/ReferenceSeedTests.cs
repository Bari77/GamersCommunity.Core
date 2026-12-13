using GamersCommunity.Core.Database.Seed;
using Microsoft.Extensions.Logging.Abstractions;

namespace GamersCommunity.Core.Tests.Data;

/// <summary>
/// The insert path needs SQL Server (IDENTITY_INSERT); the consumers cover it when they boot.
/// </summary>
public class ReferenceSeedTests
{
    [Fact]
    public void Seeds_are_discovered_in_order()
    {
        var seeds = ReferenceTableSeedDiscovery.Discover<GadgetDbContext>(typeof(GadgetSeed).Assembly);

        Assert.Equal([typeof(EarlySeed), typeof(GadgetSeed)], seeds.Select(s => s.GetType()));
    }

    [Fact]
    public async Task Changed_rows_are_updated_once()
    {
        var context = new GadgetDataset().CreateFakeContext();
        var seed = new GadgetSeed();

        Assert.Equal(new SeedTotals(0, 1, 0), await seed.EnsureAsync(context, NullLogger.Instance));
        context.ChangeTracker.Clear();
        Assert.Equal("seeded", (await context.Gadgets.FindAsync(1))?.Name);
        Assert.Equal(new SeedTotals(0, 0, 1), await seed.EnsureAsync(context, NullLogger.Instance));
    }

    [Fact]
    public void Totals_add_up_and_report_changes()
    {
        Assert.Equal(new SeedTotals(5, 7, 9), new SeedTotals(1, 2, 3) + new SeedTotals(4, 5, 6));
        Assert.False(new SeedTotals(0, 0, 4).HasChanges);
        Assert.True(new SeedTotals(1, 0, 0).HasChanges);
        Assert.True(new SeedTotals(0, 1, 0).HasChanges);
    }
}
