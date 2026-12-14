using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;

namespace GamersCommunity.Core.Stats;

/// <summary>
/// Answers <see cref="GameStatsBus"/> with the figures of the game's <see cref="IGameStatsProvider"/>.
/// </summary>
public sealed class GameStatsService(IGameStatsProvider provider, TimeProvider clock) : IBusService
{
    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.INFRA;

    public string Resource => GameStatsBus.Resource;

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        if (!message.Action.Equals(GameStatsBus.Action, StringComparison.OrdinalIgnoreCase))
            throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented");

        return JsonSafe.Serialize(await provider.CollectAsync(clock.GetUtcNow().UtcDateTime, ct));
    }
}
