using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// Keeps the <see cref="PlatformUserSnapshot"/> table in sync with the identities Platform broadcasts, and erases the
/// players who deleted their account.
/// </summary>
/// <remarks>
/// Each game binds its own queue to the shared exchange, so a new game needs no change in Platform.
/// </remarks>
/// <param name="microserviceId">Identifier of the game, which names its queue.</param>
/// <param name="opts">RabbitMQ settings.</param>
/// <param name="scopeFactory">Gives a <typeparamref name="TContext"/> to each event.</param>
/// <param name="logger">Application logger.</param>
/// <typeparam name="TContext">Database of the game.</typeparam>
public abstract class PlatformUserSnapshotSubscriber<TContext>(
    string microserviceId,
    IOptions<RabbitMQSettings> opts,
    IServiceScopeFactory scopeFactory,
    ILogger logger) : IntegrationEventSubscriber(opts, logger)
    where TContext : DbContext
{
    private readonly ILogger _logger = logger;

    protected override string Exchange => IntegrationExchanges.PlatformEvents;

    protected override string Queue { get; } = IntegrationQueues.ForMicroservice(IntegrationExchanges.PlatformEvents, microserviceId);

    protected override async Task HandleAsync(string type, string json, CancellationToken ct)
    {
        if (string.Equals(type, IntegrationEventTypes.UserDeleted, StringComparison.OrdinalIgnoreCase))
        {
            await EraseAsync(json, ct);
            return;
        }

        if (!string.Equals(type, IntegrationEventTypes.UserIdentityChanged, StringComparison.OrdinalIgnoreCase))
        {
            // Unknown events are ignored so Platform can introduce new ones without breaking the games.
            _logger.Debug("Ignoring integration event '{Type}'.", type);
            return;
        }

        var identity = IntegrationEventSerializer.Deserialize<UserIdentityChangedEvent>(json);
        if (identity is null || identity.UserPublicId == Guid.Empty)
        {
            _logger.Warning("Invalid '{Type}' payload.", type);
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();
        var snapshot = await context.Set<PlatformUserSnapshot>()
            .FirstOrDefaultAsync(s => s.PlatformUserPublicId == identity.UserPublicId, ct);

        if (snapshot is null)
        {
            snapshot = new PlatformUserSnapshot { PlatformUserPublicId = identity.UserPublicId };
            context.Add(snapshot);
        }
        else if (identity.OccurredAt <= snapshot.UpdatedAt)
        {
            return;
        }

        snapshot.Nickname = identity.Nickname;
        snapshot.Discriminator = identity.Discriminator;
        snapshot.AvatarUrl = identity.AvatarUrl;
        snapshot.UpdatedAt = identity.OccurredAt;
        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Erases the game's data, then empties the snapshot. The row stays, without a name: its date makes an identity
    /// event that arrives late be ignored, instead of bringing the name back.
    /// </summary>
    private async Task EraseAsync(string json, CancellationToken ct)
    {
        var deleted = IntegrationEventSerializer.Deserialize<UserDeletedEvent>(json);
        if (deleted is null || deleted.UserPublicId == Guid.Empty || deleted.AccountId == Guid.Empty)
        {
            _logger.Warning("Invalid '{Type}' payload.", IntegrationEventTypes.UserDeleted);
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        scope.ServiceProvider.GetService<IPlatformIdentityClient>()?.Forget(deleted.AccountId);

        if (scope.ServiceProvider.GetService<IAccountDataProvider>() is { } data)
            await data.EraseAsync(deleted.AccountId, deleted.UserPublicId, ct);
        else
            _logger.Warning("A user deleted their account, but this service registers no {Provider}.", nameof(IAccountDataProvider));

        var context = scope.ServiceProvider.GetRequiredService<TContext>();
        var snapshot = await context.Set<PlatformUserSnapshot>()
            .FirstOrDefaultAsync(s => s.PlatformUserPublicId == deleted.UserPublicId, ct);
        if (snapshot is null)
        {
            snapshot = new PlatformUserSnapshot { PlatformUserPublicId = deleted.UserPublicId };
            context.Add(snapshot);
        }

        snapshot.Nickname = "";
        snapshot.Discriminator = "";
        snapshot.AvatarUrl = "";
        snapshot.UpdatedAt = deleted.OccurredAt;
        await context.SaveChangesAsync(ct);
    }
}
