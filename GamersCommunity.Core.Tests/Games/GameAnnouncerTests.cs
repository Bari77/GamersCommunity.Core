using System.Threading.Channels;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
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
        using var announcer = new GameAnnouncer(Game, publisher, settings, Logger.None);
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
    public void A_disabled_registration_needs_no_manifest()
    {
        var services = new ServiceCollection();

        services.AddGameRegistration(Configuration("false"), "missing.json");

        Assert.Empty(services);
    }

    [Fact]
    public void A_missing_manifest_stops_the_startup() =>
        Assert.Throws<InvalidOperationException>(
            () => new ServiceCollection().AddGameRegistration(Configuration("true"), "missing.json"));

    private static IConfiguration Configuration(string enabled) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["GameRegistration:Enabled"] = enabled })
            .Build();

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
