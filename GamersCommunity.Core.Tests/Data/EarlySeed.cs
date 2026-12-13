using GamersCommunity.Core.Database.Seed;
using Microsoft.Extensions.Logging;

namespace GamersCommunity.Core.Tests.Data;

public sealed class EarlySeed : IReferenceTableSeed<GadgetDbContext>
{
    public int Order => 1;

    public Task<SeedTotals> EnsureAsync(GadgetDbContext db, ILogger logger, CancellationToken ct = default) =>
        Task.FromResult(SeedTotals.Zero);
}
