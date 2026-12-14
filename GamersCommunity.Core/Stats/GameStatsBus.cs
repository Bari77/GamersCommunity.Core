using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Stats;

/// <summary>
/// The message the Platform sends to a game's queue to read its figures.
/// </summary>
/// <remarks>
/// The resource is an <see cref="BusServiceTypeEnum.INFRA"/> one that no manifest lists, so the Gateway never
/// exposes it: only another microservice can ask for it.
/// </remarks>
public static class GameStatsBus
{
    public const string Resource = "Stats";

    public const string Action = "Collect";

    public static BusMessage CreateRequest() => new()
    {
        Type = BusServiceTypeEnum.INFRA,
        Resource = Resource,
        Action = Action,
    };
}
