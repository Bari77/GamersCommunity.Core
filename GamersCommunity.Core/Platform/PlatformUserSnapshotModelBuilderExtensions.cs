using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// Maps the copy of the Platform users in a game's database.
/// </summary>
public static class PlatformUserSnapshotModelBuilderExtensions
{
    /// <summary>
    /// Adds the <c>PlatformUserSnapshot</c> table. Call it in <c>OnModelCreating</c>.
    /// </summary>
    public static ModelBuilder AddPlatformUserSnapshots(this ModelBuilder modelBuilder) =>
        modelBuilder.Entity<PlatformUserSnapshot>(entity =>
        {
            entity.ToTable("PlatformUserSnapshot");
            entity.HasKey(e => e.PlatformUserPublicId);
            entity.Property(e => e.PlatformUserPublicId).ValueGeneratedNever();
            entity.Property(e => e.Nickname).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Discriminator).HasMaxLength(8).IsRequired();
            entity.Property(e => e.AvatarUrl).HasMaxLength(512).IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnType("datetime");
        });
}
