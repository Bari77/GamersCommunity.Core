using GamersCommunity.Core.Rabbit;
using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Tests.Data;

public sealed class GamerDbContext(DbContextOptions<GamerDbContext> options) : DbContext(options)
{
    public DbSet<Gamer> Gamers { get; set; } = null!;

    public DbSet<GamerPicture> Pictures { get; set; } = null!;

    public DbSet<GamerLink> Links { get; set; } = null!;

    public static GamerDbContext CreateEmpty() =>
        new(new DbContextOptionsBuilder<GamerDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public static BusMessage From(Gamer? caller, string action, string? data = null, Guid? publicId = null) => new()
    {
        Action = action,
        Data = data,
        PublicId = publicId,
        Caller = caller is null ? null : new CallerIdentity { Subject = caller.IdKeycloak.ToString() },
    };

    public Gamer AddGamer()
    {
        var gamer = new Gamer { PublicId = Guid.NewGuid(), IdKeycloak = Guid.NewGuid() };
        Gamers.Add(gamer);
        SaveChanges();
        return gamer;
    }
}
