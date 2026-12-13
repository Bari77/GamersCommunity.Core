using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;

namespace GamersCommunity.Core.Tests.Support;

public sealed class StubBusService(
    string resource,
    Func<BusMessage, string> handle,
    BusServiceTypeEnum type = BusServiceTypeEnum.DATA) : IBusService
{
    public BusServiceTypeEnum Type => type;

    public string Resource => resource;

    public Task<string> HandleAsync(BusMessage message, CancellationToken ct = default) => Task.FromResult(handle(message));
}
