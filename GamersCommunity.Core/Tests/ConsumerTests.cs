using GamersCommunity.Core.Database.Seed;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Serilog.Core;
using Xunit;

namespace GamersCommunity.Core.Tests;

/// <summary>
/// What the consumer of every game must do once started.
/// </summary>
/// <typeparam name="TContext">Database of the game; its assembly holds the seeds.</typeparam>
/// <param name="consumer">Running consumer.</param>
public abstract class ConsumerTests<TContext>(ConsumerFixture<TContext> consumer)
    where TContext : DbContext
{
    /// <summary>
    /// Anything but a refusal the service decided itself: a missing action, a query SQL Server cannot run, a broken dependency.
    /// </summary>
    private static readonly string[] FaultCodes = ["ACTION_NOT_IMPLEMENTED", "SERVICE_NOT_FOUND", "MS_ERROR", "UNHANDLED", "DESERIALIZE_ERROR"];

    /// <summary>
    /// Ids no row has, sent to every action. Override them when the entities of the game have no public id.
    /// </summary>
    protected virtual (int? Id, Guid? PublicId) UnknownIds => (null, Guid.NewGuid());

    [IntegrationFact]
    public async Task Health_answers() =>
        Assert.NotEqual(default, await consumer.SendAsync("Health", "Check", type: BusServiceTypeEnum.INFRA));

    [IntegrationFact]
    public async Task Every_announced_action_is_handled()
    {
        var faults = new List<string>();
        foreach (var resource in GameManifestFile.Load().Resources)
        {
            foreach (var action in resource.Public.Concat(resource.Private))
            {
                try
                {
                    await consumer.SendAsync(
                        resource.Name,
                        action,
                        new { },
                        caller: Guid.NewGuid(),
                        publicId: UnknownIds.PublicId,
                        id: UnknownIds.Id,
                        type: resource.Type);
                }
                catch (RpcException ex) when (!FaultCodes.Contains(ex.Code))
                {
                    // Refused by a business rule: the action exists and ran.
                }
                catch (Exception ex)
                {
                    faults.Add($"{resource.Name}.{action}: {ex.Message}");
                }
            }
        }

        Assert.Empty(faults);
    }

    [IntegrationFact]
    public async Task Reference_data_is_stored_as_declared()
    {
        await using var scope = consumer.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();

        foreach (var seed in ReferenceTableSeedDiscovery.Discover<TContext>(typeof(TContext).Assembly))
        {
            var totals = await seed.EnsureAsync(context, NullLogger.Instance);

            Assert.False(totals.HasChanges, $"{seed.GetType().Name} changed rows on the second run.");
            Assert.True(totals.Unchanged > 0, $"{seed.GetType().Name} is empty.");
        }
    }

    [IntegrationFact]
    public async Task Platform_identity_events_update_the_snapshot()
    {
        var user = Guid.NewGuid();
        await using var publisher = new RabbitIntegrationEventPublisher(Options.Create(consumer.Broker), Logger.None);
        await publisher.PublishAsync(IntegrationExchanges.PlatformEvents, new UserIdentityChangedEvent
        {
            UserPublicId = user,
            Nickname = "Éowyn",
            Discriminator = "0042",
            AvatarUrl = "https://example.test/a.png",
        });

        await using var scope = consumer.Services.CreateAsyncScope();
        var snapshots = scope.ServiceProvider.GetRequiredService<TContext>().Set<PlatformUserSnapshot>().AsNoTracking();
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!await snapshots.AnyAsync(s => s.PlatformUserPublicId == user) && DateTime.UtcNow < deadline)
            await Task.Delay(100);

        var snapshot = await snapshots.SingleAsync(s => s.PlatformUserPublicId == user);
        Assert.Equal("Éowyn", snapshot.Nickname);
        Assert.Equal("0042", snapshot.Discriminator);
    }
}
