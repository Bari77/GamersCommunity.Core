using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Outbox;

/// <summary>
/// Maps the outbox table in a service's database.
/// </summary>
public static class OutboxModelBuilderExtensions
{
    /// <summary>
    /// Adds the <c>OutboxMessage</c> table. Call it in <c>OnModelCreating</c>, then generate a migration.
    /// </summary>
    public static ModelBuilder AddOutbox(this ModelBuilder modelBuilder) => modelBuilder.Entity<OutboxMessage>(entity =>
    {
        entity.ToTable("OutboxMessage");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Exchange).HasMaxLength(255);
        entity.Property(e => e.RoutingKey).HasMaxLength(255);
        entity.Property(e => e.MessageId).HasMaxLength(64);
        entity.Property(e => e.Type).HasMaxLength(255);
    });
}
