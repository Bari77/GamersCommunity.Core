using System.Net;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Tests.Support;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Rabbit;

/// <summary>
/// Real round trips through a broker: <see cref="RabbitRpcClient"/> on one side, <see cref="BasicServiceConsumer"/> on the other.
/// </summary>
public sealed class RabbitRpcTests : IAsyncLifetime
{
    private readonly string _queue = $"gc_core_tests_{Guid.NewGuid():N}";
    private readonly CancellationTokenSource _stop = new();
    private Task _listening = Task.CompletedTask;

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _stop.CancelAsync();
        await _listening;
        _stop.Dispose();
        if (_listening != Task.CompletedTask)
        {
            await using var connection = await ConnectAsync();
            await using var channel = await connection.CreateChannelAsync();
            await channel.QueueDeleteAsync(_queue);
        }
    }

    [RabbitFact]
    public async Task Round_trips_the_message_and_the_answer()
    {
        BusMessage? received = null;
        await ListenAsync(new StubBusService("Users", m =>
        {
            received = m;
            return """[{"name":"Éowyn"}]""";
        }));
        await using var client = Client();

        var answer = await client.CallAsync(_queue, Payload("Users", "List", """{"q":"é"}"""));

        Assert.Equal("""[{"name":"Éowyn"}]""", answer);
        Assert.Equal("List", received?.Action);
        Assert.Equal("""{"q":"é"}""", received?.Data);
        Assert.Equal("subject", received?.Caller?.Subject);
    }

    [RabbitFact]
    public async Task Correlates_concurrent_calls()
    {
        await ListenAsync(new StubBusService("Echo", m => m.Data!));
        await using var client = Client();

        var answers = await Task.WhenAll(Enumerable.Range(0, 25).Select(i => client.CallAsync(_queue, Payload("Echo", "Get", $"{i}"))));

        Assert.Equal(Enumerable.Range(0, 25).Select(i => $"{i}"), answers);
    }

    [RabbitFact]
    public async Task Application_and_unexpected_errors_come_back_as_rpc_errors()
    {
        await ListenAsync(
            new StubBusService("App", _ => throw new BadRequestException("TAKEN", "Already used")),
            new StubBusService("Bug", _ => throw new InvalidOperationException("Oops")));
        await using var client = Client();

        var application = await Assert.ThrowsAsync<RpcException>(() => client.CallAsync(_queue, Payload("App", "Get")));
        var bug = await Assert.ThrowsAsync<RpcException>(() => client.CallAsync(_queue, Payload("Bug", "Get")));
        var missing = await Assert.ThrowsAsync<RpcException>(() => client.CallAsync(_queue, Payload("Nope", "Get")));
        var garbage = await Assert.ThrowsAsync<RpcException>(() => client.CallAsync(_queue, "not json"));

        Assert.Equal("TAKEN", application.Code);
        Assert.Equal("Already used", application.Message);
        Assert.True(application.IsRefusal);
        Assert.Equal(HttpStatusCode.BadRequest, application.StatusCode);
        Assert.All([bug, missing, garbage], e => Assert.Equal(HttpStatusCode.InternalServerError, e.StatusCode));
        Assert.Equal("MS_ERROR", bug.Code);
        Assert.Equal("SERVICE_NOT_FOUND", missing.Code);
        Assert.Equal("DESERIALIZE_ERROR", garbage.Code);
    }

    [Theory]
    [InlineData(400, HttpStatusCode.BadRequest)]
    [InlineData(404, HttpStatusCode.NotFound)]
    [InlineData(200, HttpStatusCode.InternalServerError)]
    [InlineData(504, HttpStatusCode.InternalServerError)]
    [InlineData(null, HttpStatusCode.InternalServerError)]
    public void Only_a_refusal_keeps_its_status(int? status, HttpStatusCode expected) =>
        Assert.Equal(expected, new RpcException("CODE", "message", null, status).StatusCode);

    [Fact]
    public void Reads_the_answer_of_a_service_that_sends_no_status()
    {
        var envelope = JsonSafe.Deserialize<RpcEnvelope<string?>>("""{"ok":false,"error":{"code":"TAKEN","message":"Already used"}}""");

        Assert.Equal("TAKEN", envelope?.Error?.Code);
        Assert.Null(envelope?.Error?.Status);
    }

    [RabbitFact]
    public async Task Detects_whether_a_consumer_is_listening()
    {
        await using var client = Client(requireActiveConsumer: true);

        Assert.False(await client.HasActiveConsumerAsync(_queue));
        var error = await Assert.ThrowsAsync<ServiceUnavailableException>(() => client.CallAsync(_queue, Payload("Users", "List")));
        Assert.Equal("UNAVAILABLE", error.Code);

        await ListenAsync(new StubBusService("Users", _ => "ok"));

        Assert.True(await client.HasActiveConsumerAsync(_queue));
        Assert.Equal("ok", await client.CallAsync(_queue, Payload("Users", "List")));
    }

    [RabbitFact]
    public async Task Times_out_without_an_answer()
    {
        await using var client = Client(timeout: 1);

        var error = await Assert.ThrowsAsync<GatewayTimeoutException>(() => client.CallAsync(_queue, Payload("Users", "List")));

        Assert.Equal("TIMEOUT", error.Code);
    }

    [Fact]
    public async Task Refuses_an_empty_queue_or_message_before_connecting()
    {
        await using var client = new RabbitRpcClient(
            Options.Create(new RabbitMQSettings { Hostname = "unused.invalid", Username = "", Password = "", Timeout = 1 }), Logger.None);

        Assert.Equal("QUEUE_NULL", (await Assert.ThrowsAsync<BadRequestException>(() => client.CallAsync(" ", "x"))).Code);
        Assert.Equal("MESSAGE_NULL", (await Assert.ThrowsAsync<BadRequestException>(() => client.CallAsync("q", " "))).Code);
        Assert.False(await client.HasActiveConsumerAsync(""));
    }

    private static string Payload(string resource, string action, string? data = null) => JsonSafe.Serialize(new BusMessage
    {
        Type = BusServiceTypeEnum.DATA,
        Resource = resource,
        Action = action,
        Data = data,
        Caller = new CallerIdentity { Subject = "subject" },
    });

    private static RabbitRpcClient Client(bool requireActiveConsumer = false, int timeout = 10)
    {
        var settings = RabbitFactAttribute.Broker;
        settings.Timeout = timeout;
        return new RabbitRpcClient(
            Options.Create(settings), Logger.None, new RabbitRpcClientOptions { RequireActiveConsumer = requireActiveConsumer });
    }

    private static Task<IConnection> ConnectAsync()
    {
        var broker = RabbitFactAttribute.Broker;
        return new ConnectionFactory { HostName = broker.Hostname, UserName = broker.Username, Password = broker.Password }
            .CreateConnectionAsync();
    }

    private async Task ListenAsync(params StubBusService[] services)
    {
        var consumer = new QueueConsumer(_queue, new BusRouter(services));
        _listening = consumer.StartListeningAsync(_stop.Token);

        await using var client = Client();
        for (var i = 0; i < 100 && !await client.HasActiveConsumerAsync(_queue); i++)
        {
            await Task.Delay(50);
        }
    }

    private sealed class QueueConsumer : BasicServiceConsumer
    {
        public QueueConsumer(string queue, BusRouter router)
            : base(Options.Create(RabbitFactAttribute.Broker), router, Logger.None) => QUEUE = queue;
    }
}
