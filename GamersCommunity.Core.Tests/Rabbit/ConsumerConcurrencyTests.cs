using System.Diagnostics;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using GamersCommunity.Core.Tests.Support;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Rabbit;

/// <summary>
/// What a consumer does with several messages at once, and with the ones it holds when it stops.
/// </summary>
public sealed class ConsumerConcurrencyTests : IAsyncLifetime
{
    private readonly string _queue = $"gc_core_tests_{Guid.NewGuid():N}";
    private readonly RabbitRpcClient _client = new(Options.Create(Settings(8)), Logger.None);
    private readonly SlowBusService _slow = new(TimeSpan.FromMilliseconds(300));

    private string OtherQueue => $"{_queue}_other";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _client.DisposeAsync();
        await using var connection = await ConnectAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.QueueDeleteAsync(_queue);
        await channel.QueueDeleteAsync(OtherQueue);
    }

    [RabbitFact]
    public async Task Reads_run_side_by_side_up_to_the_limit()
    {
        await using var consumer = await ListenAsync(_slow, maxConcurrency: 4);

        var answers = await SendAsync("List", 8);

        Assert.Equal(Ids(8), answers);
        Assert.Equal(4, _slow.MostAtOnce);
    }

    [RabbitFact]
    public async Task Writes_run_one_by_one_without_holding_the_reads()
    {
        await using var consumer = await ListenAsync(_slow);

        var writes = SendAsync("Update", 5);
        await WaitForAsync(() => !_slow.Started.IsEmpty);
        var started = Stopwatch.GetTimestamp();
        await SendAsync("List", 3);
        var reads = Stopwatch.GetElapsedTime(started);
        await writes;

        Assert.Equal(1, _slow.MostWritesAtOnce);
        Assert.True(reads < TimeSpan.FromSeconds(1), $"The reads waited {reads}.");
    }

    [RabbitFact]
    public async Task Writes_keep_their_arrival_order()
    {
        await using var connection = await ConnectAsync();
        await using var channel = await connection.CreateChannelAsync();
        var quick = new SlowBusService(TimeSpan.FromMilliseconds(5));
        await using var consumer = await ListenAsync(quick);

        foreach (var id in Ids(30))
            await channel.BasicPublishAsync(string.Empty, _queue, System.Text.Encoding.UTF8.GetBytes(Payload("Update", id)));
        await WaitForAsync(() => quick.Finished.Count == 30);

        Assert.Equal(Ids(30), quick.Finished);
    }

    [RabbitFact]
    public async Task A_limit_of_one_handles_messages_one_by_one()
    {
        await using var consumer = await ListenAsync(_slow, maxConcurrency: 1);

        await SendAsync("List", 3);

        Assert.Equal(1, _slow.MostAtOnce);
    }

    [RabbitFact]
    public async Task Stopping_finishes_what_started_and_leaves_the_rest_in_the_queue()
    {
        var consumer = await ListenAsync(_slow, maxConcurrency: 2);
        var calls = SendAsync("List", 10);
        await WaitForAsync(() => _slow.Started.Count >= 2);

        await consumer.DisposeAsync();
        Assert.Equal(_slow.Started.Count, _slow.Finished.Count);
        Assert.True(_slow.Finished.Count < 10);

        await using var next = await ListenAsync(_slow);
        Assert.Equal(Ids(10), await calls);
        Assert.Equal(10, _slow.Started.Count);
    }

    [RabbitFact]
    public async Task Two_services_can_call_each_other_at_the_same_time()
    {
        await using var consumer = await ListenAsync(new Relay(_client, OtherQueue));
        await using var otherConsumer = await ListenAsync(new Relay(_client, _queue), queue: OtherQueue);

        var answers = await Task.WhenAll(
            _client.CallAsync(_queue, Payload("Update", "a")),
            _client.CallAsync(OtherQueue, Payload("Update", "b")));

        Assert.Equal(["pong", "pong"], answers);
    }

    private static string Payload(string action, string? data) => JsonSafe.Serialize(new BusMessage { Resource = "Slow", Action = action, Data = data });

    private static string[] Ids(int count) => [.. Enumerable.Range(0, count).Select(i => $"{i}")];

    private static RabbitMQSettings Settings(int maxConcurrency)
    {
        var settings = RabbitFactAttribute.Broker;
        settings.MaxConcurrency = maxConcurrency;
        return settings;
    }

    private static Task<IConnection> ConnectAsync()
    {
        var broker = RabbitFactAttribute.Broker;
        return new ConnectionFactory { HostName = broker.Hostname, UserName = broker.Username, Password = broker.Password }
            .CreateConnectionAsync();
    }

    private static async Task WaitForAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
            await Task.Delay(25);
        Assert.True(condition());
    }

    private Task<string[]> SendAsync(string action, int count) =>
        Task.WhenAll(Ids(count).Select(id => _client.CallAsync(_queue, Payload(action, id))));

    private async Task<RunningConsumer> ListenAsync(IBusService service, int maxConcurrency = 8, string? queue = null)
    {
        var consumer = new RunningConsumer(queue ?? _queue, new BusRouter([service]), Settings(maxConcurrency));
        for (var i = 0; i < 100 && !await _client.HasActiveConsumerAsync(queue ?? _queue); i++)
            await Task.Delay(50);
        return consumer;
    }

    private sealed class RunningConsumer : BasicServiceConsumer, IAsyncDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly Task _listening;

        public RunningConsumer(string queue, BusRouter router, RabbitMQSettings settings)
            : base(Options.Create(settings), router, Logger.None)
        {
            QUEUE = queue;
            _listening = StartListeningAsync(_stop.Token);
        }

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            await _listening;
            _stop.Dispose();
        }
    }

    /// <summary>A write that needs a read from the other service, as a game asking Platform for a sanction.</summary>
    private sealed class Relay(IRabbitRpcClient rpc, string other) : IBusService
    {
        public Enums.BusServiceTypeEnum Type => Enums.BusServiceTypeEnum.DATA;

        public string Resource => "Slow";

        public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
        {
            if (message.Action == "Get")
                return "pong";

            await Task.Delay(200, ct);
            return await rpc.CallAsync(other, Payload("Get", null), ct);
        }
    }
}
