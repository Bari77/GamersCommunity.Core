using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Notifications;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Notifications;

public class GameNotifierTests
{
    private static readonly GameManifest Game = new()
    {
        Slug = "chess-arena",
        Notifications =
        [
            new GameNotificationTypeManifest { Key = "club_invite", Label = new Dictionary<string, string> { ["en"] = "Club invitations" } },
        ],
    };

    private static readonly Guid Alice = Guid.NewGuid();

    private static GameNotification Valid() => new()
    {
        Kind = "club_invite",
        Recipients = [Alice, Alice, Guid.Empty],
        Title = new Dictionary<string, string> { ["en"] = "You are invited", ["fr"] = "Vous êtes invité" },
        Path = "/clubs/7",
    };

    [Fact]
    public async Task Publishes_a_declared_kind_once_per_recipient()
    {
        var publisher = new RecordingPublisher();

        await new GameNotifier(Game, publisher, Logger.None).NotifyAsync(Valid());

        var (exchange, sent) = Assert.Single(publisher.Sent);
        var request = Assert.IsType<GameNotificationRequestedEvent>(sent);
        Assert.Equal(IntegrationExchanges.GameNotifications, exchange);
        Assert.Equal("chess-arena", request.Game);
        Assert.Equal([Alice], request.Notification.Recipients);
    }

    [Theory]
    [InlineData("unknown_kind", "/clubs/7")]
    [InlineData("club_invite", "https://evil.example")]
    [InlineData("club_invite", "//evil.example")]
    public async Task Drops_a_notification_that_breaks_a_rule(string kind, string path)
    {
        var publisher = new RecordingPublisher();

        await new GameNotifier(Game, publisher, Logger.None).NotifyAsync(Valid() with { Kind = kind, Path = path });

        Assert.Empty(publisher.Sent);
    }

    [Fact]
    public async Task Sends_nothing_without_recipients()
    {
        var publisher = new RecordingPublisher();

        await new GameNotifier(Game, publisher, Logger.None).NotifyAsync(Valid() with { Recipients = [Guid.Empty] });

        Assert.Empty(publisher.Sent);
    }

    [Fact]
    public async Task Never_fails_the_caller_when_the_bus_is_down()
    {
        await new GameNotifier(Game, new BrokenPublisher(), Logger.None).NotifyAsync(Valid());
    }

    [Fact]
    public void Requires_an_english_title_and_short_texts()
    {
        var errors = GameNotificationValidator.Validate(
            Valid() with
            {
                Title = new Dictionary<string, string> { ["fr"] = "Titre" },
                Body = new Dictionary<string, string> { ["en"] = new string('x', GameNotificationValidator.MaxBodyLength + 1) },
            },
            Game);

        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void Survives_the_trip_on_the_bus()
    {
        var json = IntegrationEventSerializer.Serialize((object)new GameNotificationRequestedEvent { Game = "chess-arena", Notification = Valid() });

        var received = IntegrationEventSerializer.Deserialize<GameNotificationRequestedEvent>(json)!;

        Assert.Equal(IntegrationEventTypes.GameNotificationRequested, IntegrationEventSerializer.ReadType(json));
        Assert.Equal("Vous êtes invité", received.Notification.Title["fr"]);
        Assert.Equal("/clubs/7", received.Notification.Path);
        Assert.Empty(GameNotificationValidator.Validate(received.Notification, Game));
    }

    [Theory]
    [InlineData("Club-Invite")]
    [InlineData("club__invite")]
    [InlineData("")]
    public void Refuses_a_manifest_with_a_malformed_notification_key(string key)
    {
        var manifest = Game with
        {
            Notifications = [new GameNotificationTypeManifest { Key = key, Label = new Dictionary<string, string> { ["en"] = "x" } }],
        };

        Assert.Contains(GameManifestValidator.Validate(manifest), e => e.Contains("Notification key", StringComparison.Ordinal));
    }

    [Fact]
    public void Refuses_a_manifest_that_declares_a_notification_twice_or_without_label()
    {
        var manifest = Game with
        {
            Notifications =
            [
                .. Game.Notifications,
                new GameNotificationTypeManifest { Key = "club_invite", Label = new Dictionary<string, string> { ["fr"] = "x" } },
            ],
        };

        var errors = GameManifestValidator.Validate(manifest);

        Assert.Contains(errors, e => e.Contains("declared twice", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("needs an 'en' label", StringComparison.Ordinal));
    }

    private sealed class RecordingPublisher : IIntegrationEventPublisher
    {
        public List<(string Exchange, IntegrationEvent Event)> Sent { get; } = [];

        public Task PublishAsync(string exchange, IntegrationEvent integrationEvent, CancellationToken ct = default)
        {
            Sent.Add((exchange, integrationEvent));
            return Task.CompletedTask;
        }
    }

    private sealed class BrokenPublisher : IIntegrationEventPublisher
    {
        public Task PublishAsync(string exchange, IntegrationEvent integrationEvent, CancellationToken ct = default)
            => throw new InvalidOperationException("Broker unreachable");
    }
}
