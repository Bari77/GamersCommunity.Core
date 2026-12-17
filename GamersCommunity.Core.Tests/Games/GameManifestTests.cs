using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Hosting;
using GamersCommunity.Core.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GamersCommunity.Core.Tests.Games;

public sealed class GameManifestTests : IDisposable
{
    private const string Json = """
        {
          "slug": "chess-arena",
          "title": "Chess Arena",
          "genre": "Board",
          "front": { "remote": "chessArena", "export": "chessArenaRoutes", "logo": "logo.png" },
          "navigation": [
            { "path": "/search", "query": { "type": "clubs" }, "activePrefix": "/clubs", "label": { "en": "Clubs", "fr": "Clubs FR" } }
          ],
          "search": { "path": "/search", "label": { "en": "Search" } },
          "resources": [
            { "name": "Health", "type": "INFRA", "public": ["Check"] },
            { "name": "Clubs", "public": ["Get"], "private": ["Create"] }
          ],
          "notifications": [
            { "key": "club_invite", "label": { "en": "Club invitations", "fr": "Invitations de club" }, "enabledByDefault": false }
          ]
        }
        """;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"game-{Guid.NewGuid():N}.json");

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void Reads_the_file_and_takes_the_front_url_from_the_environment()
    {
        var game = Load(Json);

        Assert.Equal("chessarena", game.Id);
        Assert.Equal("chessarena_queue", game.Queue);
        Assert.Equal("https://chess.example", game.Front.Url);
        Assert.Equal("./Routes", game.Front.Module);
        Assert.Equal("Clubs FR", game.Navigation[0].Label["fr"]);
        Assert.Equal(BusServiceTypeEnum.INFRA, game.Resources[0].Type);
        Assert.Equal(BusServiceTypeEnum.DATA, game.Resources[1].Type);
        Assert.Equal("club_invite", game.Notifications[0].Key);
        Assert.Equal("Invitations de club", game.Notifications[0].Label["fr"]);
        Assert.False(game.Notifications[0].EnabledByDefault);
    }

    [Fact]
    public void Survives_the_trip_on_the_bus()
    {
        var json = IntegrationEventSerializer.Serialize((object)new GameAnnouncedEvent { Game = Load(Json) });

        var received = IntegrationEventSerializer.Deserialize<GameAnnouncedEvent>(json)!.Game;

        Assert.Equal(IntegrationEventTypes.GameAnnounced, IntegrationEventSerializer.ReadType(json));
        Assert.Empty(GameManifestValidator.Validate(received));
        Assert.Equal("chessarena", received.Id);
        Assert.Equal("clubs", received.Navigation[0].Query!["type"]);
        Assert.Equal(["Create"], received.Resources[1].Private);
    }

    [Fact]
    public void Carries_the_version_of_the_microservice_on_the_bus()
    {
        var json = IntegrationEventSerializer.Serialize((object)new GameAnnouncedEvent { Game = Load(Json) with { Version = "0.1.3" } });

        Assert.Equal("0.1.3", IntegrationEventSerializer.Deserialize<GameAnnouncedEvent>(json)!.Game.Version);
    }

    [Fact]
    public void Announces_the_running_version_whatever_the_file_says()
    {
        File.WriteAllText(_path, Json.Replace("\"slug\"", "\"version\": \"9.9.9\", \"slug\"", StringComparison.Ordinal));
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["GameRegistration:Enabled"] = "true",
                ["GameRegistration:FrontUrl"] = "https://chess.example",
            })
            .Build();
        var services = new ServiceCollection();

        services.AddGameRegistration(configuration, _path);

        var manifest = Assert.IsType<GameManifest>(services.Single(s => s.ServiceType == typeof(GameManifest)).ImplementationInstance);
        Assert.Equal(ServiceVersion.Current, manifest.Version);
        Assert.Equal(typeof(GameNotifier), services.Single(s => s.ServiceType == typeof(IGameNotifier)).ImplementationType);
    }

    [Theory]
    [InlineData("chess-arena", "Chess Arena", "must be lowercase")]
    [InlineData("\"Chess Arena\"", "\"\"", "Title is required")]
    [InlineData("Board", "", "Genre is required")]
    [InlineData("chess-arena", "plat-form", "reserved")]
    [InlineData("logo.png", "", "logo is required")]
    [InlineData("\"chessArena\"", "\"\"", "remote is required")]
    [InlineData("chessArenaRoutes", "", "export is required")]
    [InlineData("\"/clubs\"", "\"//evil.example\"", "active prefix")]
    [InlineData("\"path\": \"/search\", \"query\"", "\"path\": \"https://evil.example\", \"query\"", "Link path")]
    [InlineData("{ \"en\": \"Search\" }", "{ \"fr\": \"Recherche\" }", "needs an 'en' label")]
    [InlineData("\"Clubs\", \"public\"", "\"health\", \"public\"", "declared twice")]
    [InlineData("[\"Create\"]", "[\"get\"]", "declared twice")]
    [InlineData("[\"Get\"], \"private\": [\"Create\"]", "[]", "declares no action")]
    [InlineData("[\"Get\"], \"private\": [\"Create\"]", "[\"create\"]", "cannot be public")]
    [InlineData("\"genre\"", "\"gender\"", "not readable")]
    [InlineData("\"club_invite\"", "\"club-invite\"", "Notification key")]
    public void Refuses_a_manifest_that_breaks_a_rule(string valid, string broken, string expected)
    {
        Assert.Contains(valid, Json, StringComparison.Ordinal);

        var error = Assert.Throws<InvalidOperationException>(() => Load(Json.Replace(valid, broken, StringComparison.Ordinal)));

        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/relative")]
    [InlineData("ftp://chess.example")]
    public void Refuses_a_front_url_the_browser_cannot_open(string url)
    {
        File.WriteAllText(_path, Json);

        var error = Assert.Throws<InvalidOperationException>(() => GameRegistrationExtensions.LoadManifest(_path, url));

        Assert.Contains("absolute http(s) URL", error.Message, StringComparison.Ordinal);
    }

    private GameManifest Load(string json)
    {
        File.WriteAllText(_path, json);
        return GameRegistrationExtensions.LoadManifest(_path, "https://chess.example/");
    }
}
