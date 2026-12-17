using System.Threading.Channels;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Games;

public class GameAnnouncerTests
{
    private static readonly GameManifest Game = new() { Slug = "chess-arena" };

    [Fact]
    public async Task Keeps_announcing_the_game_after_a_broker_failure()
    {
        var publisher = new FlakyPublisher();
        var settings = Options.Create(new GameRegistrationSettings { Interval = TimeSpan.FromMilliseconds(20) });
        using var announcer = new GameAnnouncer(Game, publisher, new GameDiscoveryRequests(), settings, Logger.None);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        await announcer.StartAsync(default);
        var first = await publisher.Sent.Reader.ReadAsync(timeout.Token);
        var second = await publisher.Sent.Reader.ReadAsync(timeout.Token);
        await announcer.StopAsync(default);

        Assert.Equal(IntegrationExchanges.GameAnnouncements, first.Exchange);
        Assert.Same(Game, Assert.IsType<GameAnnouncedEvent>(first.Event).Game);
        Assert.NotEqual(first.Event.EventId, second.Event.EventId);
        Assert.True(announcer.ExecuteTask!.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task Announces_again_as_soon_as_discovery_is_requested()
    {
        var publisher = new RecordingPublisher();
        var requests = new GameDiscoveryRequests();
        var settings = Options.Create(new GameRegistrationSettings { Interval = TimeSpan.FromHours(1) });
        using var announcer = new GameAnnouncer(Game, publisher, requests, settings, Logger.None);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        await announcer.StartAsync(default);
        await publisher.Sent.Reader.ReadAsync(timeout.Token);
        requests.Request();
        var second = await publisher.Sent.Reader.ReadAsync(timeout.Token);
        await announcer.StopAsync(default);

        Assert.IsType<GameAnnouncedEvent>(second.Event);
    }

    [Fact]
    public async Task Requests_received_while_one_is_pending_count_as_one()
    {
        var requests = new GameDiscoveryRequests();
        requests.Request();
        requests.Request();

        await requests.WaitAsync(TimeSpan.FromHours(1), default);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        await requests.WaitAsync(TimeSpan.FromMilliseconds(100), default);

        Assert.True(stopwatch.Elapsed >= TimeSpan.FromMilliseconds(90));
    }

    [Fact]
    public void Announces_every_five_minutes_by_default() =>
        Assert.Equal(TimeSpan.FromMinutes(5), new GameRegistrationSettings().Interval);

    [Fact]
    public void A_disabled_registration_needs_no_manifest()
    {
        var services = new ServiceCollection();

        services.AddGameRegistration(Configuration("false"), "missing.json");

        // Only the notifier stays, as a sink, so that game services that send notifications still resolve.
        var notifier = Assert.Single(services);
        Assert.Equal(typeof(IGameNotifier), notifier.ServiceType);
        Assert.Equal(typeof(NullGameNotifier), notifier.ImplementationType);
    }

    [Fact]
    public void A_missing_manifest_stops_the_startup() =>
        Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddGameRegistration(Configuration("true"), "missing.json"));

    private static IConfiguration Configuration(string enabled) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["GameRegistration:Enabled"] = enabled })
            .Build();

    private sealed class RecordingPublisher : IIntegrationEventPublisher
    {
        public Channel<(string Exchange, IntegrationEvent Event)> Sent { get; } =
            Channel.CreateUnbounded<(string Exchange, IntegrationEvent Event)>();

        public Task PublishAsync(string exchange, IntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            Sent.Writer.TryWrite((exchange, integrationEvent));
            return Task.CompletedTask;
        }
    }

    private sealed class FlakyPublisher : IIntegrationEventPublisher
    {
        private int _calls;

        public Channel<(string Exchange, IntegrationEvent Event)> Sent { get; } =
            Channel.CreateUnbounded<(string Exchange, IntegrationEvent Event)>();

        public Task PublishAsync(string exchange, IntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            if (Interlocked.Increment(ref _calls) == 1)
                throw new InvalidOperationException("Broker is down.");

            Sent.Writer.TryWrite((exchange, integrationEvent));
            return Task.CompletedTask;
        }
    }
}
