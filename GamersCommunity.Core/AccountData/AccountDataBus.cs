using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.AccountData;

/// <summary>
/// The message the Platform sends to a game's queue to read what the game holds about the caller.
/// </summary>
/// <remarks>
/// The resource is an <see cref="BusServiceTypeEnum.INFRA"/> one that no manifest lists, so the Gateway never
/// exposes it: only another microservice can ask for it.
/// </remarks>
public static class AccountDataBus
{
    public const string Resource = "AccountData";

    public const string ExportAction = "Export";

    public const string LeadershipsAction = "ListLeaderships";

    /// <param name="caller">Identity of the player, as the Gateway read it from their token. Never one named by the browser.</param>
    public static BusMessage CreateExportRequest(CallerIdentity caller) => CreateRequest(ExportAction, caller);

    /// <param name="caller">Identity of the player, as the Gateway read it from their token. Never one named by the browser.</param>
    public static BusMessage CreateLeadershipsRequest(CallerIdentity caller) => CreateRequest(LeadershipsAction, caller);

    private static BusMessage CreateRequest(string action, CallerIdentity caller) => new()
    {
        Type = BusServiceTypeEnum.INFRA,
        Resource = Resource,
        Action = action,
        Caller = caller,
    };
}
