using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using GamersCommunity.Core.Stats;
using Microsoft.Extensions.DependencyInjection;

namespace GamersCommunity.Core.Tests.Stats;

public class GameStatsServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Answers_with_the_figures_of_the_provider_at_the_current_time()
    {
        var provider = new FixedProvider();
        var service = new GameStatsService(provider, new FixedClock(Now));

        var json = await service.HandleAsync(GameStatsBus.CreateRequest());

        Assert.Equal(Now, provider.AskedAt);
        Assert.Equal(
            """[{"key":"guilds.active","label":{"en":"Active guilds","fr":"Guildes actives"},"value":3.0,"unit":"count","last30Days":1.0},{"key":"lfg.answered","label":{"en":"Answered ads"},"value":50.0,"unit":"percent"}]""",
            json);
    }

    [Fact]
    public async Task Reads_back_what_it_writes()
    {
        var json = await new GameStatsService(new FixedProvider(), new FixedClock(Now)).HandleAsync(GameStatsBus.CreateRequest());

        var stats = JsonSafe.Deserialize<List<GameStat>>(json)!;

        Assert.Equal(GameStatUnit.Percent, stats[1].Unit);
        Assert.Null(stats[1].Last30Days);
        Assert.Equal("Guildes actives", stats[0].Label["fr"]);
    }

    [Fact]
    public async Task Refuses_other_actions()
    {
        var service = new GameStatsService(new FixedProvider(), new FixedClock(Now));

        await Assert.ThrowsAsync<InternalServerErrorException>(() =>
            service.HandleAsync(new BusMessage { Type = BusServiceTypeEnum.INFRA, Resource = "Stats", Action = "List" }));
    }

    [Fact]
    public async Task Is_routed_once_registered()
    {
        var services = new ServiceCollection();
        services.AddGameStats<FixedProvider>();
        await using var provider = services.BuildServiceProvider();
        var router = new BusRouter(provider.GetRequiredService<IServiceScopeFactory>());

        var json = await router.RouteAsync(GameStatsBus.CreateRequest());

        Assert.Contains("guilds.active", json, StringComparison.Ordinal);
        Assert.Single(provider.CreateScope().ServiceProvider.GetServices<IBusService>());
    }

    private sealed class FixedProvider : IGameStatsProvider
    {
        public DateTime? AskedAt { get; private set; }

        public Task<IReadOnlyList<GameStat>> CollectAsync(DateTime now, CancellationToken ct = default)
        {
            AskedAt = now;
            return Task.FromResult<IReadOnlyList<GameStat>>(
            [
                new GameStat
                {
                    Key = "guilds.active",
                    Label = new Dictionary<string, string> { ["en"] = "Active guilds", ["fr"] = "Guildes actives" },
                    Value = 3,
                    Last30Days = 1,
                },
                new GameStat
                {
                    Key = "lfg.answered",
                    Label = new Dictionary<string, string> { ["en"] = "Answered ads" },
                    Value = 50,
                    Unit = GameStatUnit.Percent,
                },
            ]);
        }
    }

    private sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now);
    }
}
