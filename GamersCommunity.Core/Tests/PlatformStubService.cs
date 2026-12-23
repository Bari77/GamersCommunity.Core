using System.Collections.Concurrent;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;

namespace GamersCommunity.Core.Tests;

internal sealed class PlatformStubService(string resource, ConcurrentQueue<string> calls, Func<BusMessage, string> answer) : IBusService
{
    public BusServiceTypeEnum Type => BusServiceTypeEnum.DATA;

    public string Resource => resource;

    public Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        calls.Enqueue($"{message.Resource}.{message.Action}");
        return Task.FromResult(answer(message));
    }
}
