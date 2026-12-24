using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Platform;

public sealed class PlatformUserSnapshotSubscriberTests : IDisposable
{
    private static readonly DateTime Noon = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private readonly Guid _user = Guid.NewGuid();
    private readonly Eraser _eraser = new();
    private readonly ServiceProvider _services;
    private readonly Subscriber _subscriber;

    public PlatformUserSnapshotSubscriberTests()
    {
        var database = Guid.NewGuid().ToString();
        _services = new ServiceCollection().AddDbContext<GadgetDbContext>(o => o.UseInMemoryDatabase(database))
            .AddSingleton<IAccountDataProvider>(_eraser)
            .BuildServiceProvider();
        _subscriber = new Subscriber(_services.GetRequiredService<IServiceScopeFactory>());
    }

    public void Dispose()
    {
        _subscriber.Dispose();
        _services.Dispose();
    }

    [Fact]
    public void Each_game_reads_its_own_queue() => Assert.Equal("platform_events_chess", _subscriber.QueueName);

    [Fact]
    public async Task The_most_recent_identity_wins_whatever_the_order()
    {
        await _subscriber.ReceiveAsync(Identity("Frodo", Noon));
        await _subscriber.ReceiveAsync(Identity("Underhill", Noon.AddHours(1)));
        await _subscriber.ReceiveAsync(Identity("Late", Noon.AddMinutes(30)));

        Assert.Equal("Underhill", Assert.Single(await SnapshotsAsync()).Nickname);
    }

    [Fact]
    public async Task Unknown_events_and_empty_users_are_ignored()
    {
        await _subscriber.ReceiveAsync(new GameDiscoveryRequestedEvent());
        await _subscriber.ReceiveAsync(new UserIdentityChangedEvent { Nickname = "Nobody" });

        Assert.Empty(await SnapshotsAsync());
    }

    [Fact]
    public async Task A_deleted_user_is_erased_and_a_late_identity_does_not_bring_the_name_back()
    {
        var account = Guid.NewGuid();
        await _subscriber.ReceiveAsync(Identity("Frodo", Noon));

        await _subscriber.ReceiveAsync(new UserDeletedEvent { UserPublicId = _user, AccountId = account, OccurredAt = Noon.AddHours(1) });
        await _subscriber.ReceiveAsync(Identity("Frodo", Noon.AddMinutes(30)));

        Assert.Equal((account, _user), Assert.Single(_eraser.Erased));
        Assert.Equal("", Assert.Single(await SnapshotsAsync()).Nickname);
    }

    [Fact]
    public async Task A_deletion_that_names_nobody_erases_nothing()
    {
        await _subscriber.ReceiveAsync(new UserDeletedEvent { UserPublicId = _user });

        Assert.Empty(_eraser.Erased);
        Assert.Empty(await SnapshotsAsync());
    }

    private UserIdentityChangedEvent Identity(string nickname, DateTime at) => new()
    {
        UserPublicId = _user,
        Nickname = nickname,
        Discriminator = "0001",
        AvatarUrl = "",
        OccurredAt = at,
    };

    private async Task<List<PlatformUserSnapshot>> SnapshotsAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<GadgetDbContext>().Set<PlatformUserSnapshot>().ToListAsync();
    }

    private sealed class Eraser : IAccountDataProvider
    {
        public List<(Guid AccountId, Guid UserPublicId)> Erased { get; } = [];

        public Task<object?> ExportAsync(Guid accountId, CancellationToken ct = default) => Task.FromResult<object?>(null);

        public Task<IReadOnlyList<AccountLeadership>> ListLeadershipsAsync(Guid accountId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<AccountLeadership>>([]);

        public Task EraseAsync(Guid accountId, Guid userPublicId, CancellationToken ct = default)
        {
            Erased.Add((accountId, userPublicId));
            return Task.CompletedTask;
        }
    }

    private sealed class Subscriber(IServiceScopeFactory scopes) : PlatformUserSnapshotSubscriber<GadgetDbContext>(
        "chess",
        Options.Create(new RabbitMQSettings { Hostname = "", Username = "", Password = "", Timeout = 1 }),
        scopes,
        Logger.None)
    {
        public string QueueName => Queue;

        public Task ReceiveAsync(IntegrationEvent received) =>
            HandleAsync(received.Type, IntegrationEventSerializer.Serialize((object)received), default);
    }
}
