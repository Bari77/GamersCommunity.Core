using System.Collections.Concurrent;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;

namespace GamersCommunity.Core.Tests.Support;

/// <summary>
/// Takes its time, and records what ran and how much ran at once.
/// </summary>
public sealed class SlowBusService(TimeSpan duration) : IBusService
{
    private int _running;
    private int _runningWrites;

    public ConcurrentQueue<string?> Started { get; } = new();

    public ConcurrentQueue<string?> Finished { get; } = new();

    public int MostAtOnce { get; private set; }

    public int MostWritesAtOnce { get; private set; }

    public BusServiceTypeEnum Type => BusServiceTypeEnum.DATA;

    public string Resource => "Slow";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        var write = !message.Action.StartsWith("List", StringComparison.Ordinal);
        lock (Started)
        {
            MostAtOnce = Math.Max(MostAtOnce, ++_running);
            if (write)
                MostWritesAtOnce = Math.Max(MostWritesAtOnce, ++_runningWrites);
        }

        Started.Enqueue(message.Data);
        await Task.Delay(duration, ct);
        Finished.Enqueue(message.Data);

        lock (Started)
        {
            _running--;
            if (write)
                _runningWrites--;
        }

        return message.Data ?? "";
    }
}
