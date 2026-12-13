using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;

namespace GamersCommunity.Core.Tests.Support;

public sealed class StubRpcClient(Func<BusMessage, string> reply) : IRabbitRpcClient
{
    public List<(string Queue, BusMessage Message)> Calls { get; } = [];

    public Task<string> CallAsync(string queue, string payload, CancellationToken ct = default)
    {
        var message = JsonSafe.Deserialize<BusMessage>(payload)!;
        Calls.Add((queue, message));
        return Task.FromResult(reply(message));
    }

    public Task<bool> HasActiveConsumerAsync(string queue, CancellationToken ct = default) => Task.FromResult(true);
}
