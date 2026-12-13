using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Tests.Data;

public sealed class GadgetDbContext(DbContextOptions<GadgetDbContext> options) : DbContext(options)
{
    public DbSet<Gadget> Gadgets { get; set; } = null!;
}
