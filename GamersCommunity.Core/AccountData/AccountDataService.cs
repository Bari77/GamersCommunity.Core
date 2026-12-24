using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;

namespace GamersCommunity.Core.AccountData;

/// <summary>
/// Answers <see cref="AccountDataBus"/> with the data of the game's <see cref="IAccountDataProvider"/>.
/// </summary>
public sealed class AccountDataService(IAccountDataProvider provider) : IBusService
{
    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.INFRA;

    public string Resource => AccountDataBus.Resource;

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        if (message.Action.Equals(AccountDataBus.LeadershipsAction, StringComparison.OrdinalIgnoreCase))
            return JsonSafe.Serialize(await provider.ListLeadershipsAsync(CallerAuth.RequireKeycloakId(message), ct));

        if (!message.Action.Equals(AccountDataBus.ExportAction, StringComparison.OrdinalIgnoreCase))
            throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented");

        var data = await provider.ExportAsync(CallerAuth.RequireKeycloakId(message), ct);
        return data is null ? "null" : JsonSafe.Serialize(data);
    }
}
