using System.Text.Json;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Outbox;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace GamersCommunity.Core.Tests;

/// <summary>
/// Boots the consumer on a throwaway database (migrations and seeds included) and talks to it through RabbitMQ,
/// as the Gateway does. The queue is the one of <c>game.json</c>.
/// </summary>
/// <typeparam name="TContext">Database of the game.</typeparam>
/// <param name="main">Entry point of the consumer.</param>
public abstract class ConsumerFixture<TContext>(Func<string[], Task> main) : IAsyncLifetime
    where TContext : DbContext
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan OutboxTimeout = TimeSpan.FromSeconds(15);
    private readonly string _queue = GameManifestFile.Load().Queue;
    private ConsumerProcess? _process;
    private IHost? _host;
    private RabbitRpcClient? _rpc;
    private PlatformStub? _platform;

    public IServiceProvider Services => _host!.Services;

    /// <summary>
    /// Actions the consumer asked Platform for so far, as <c>Resource.Action</c>. Waits for the outbox to be sent and for
    /// the stub to take it.
    /// </summary>
    public async Task<IReadOnlyCollection<string>> PlatformCallsAsync()
    {
        var deadline = DateTime.UtcNow + OutboxTimeout;
        while (await CountOutboxAsync() > 0)
        {
            Assert.True(DateTime.UtcNow < deadline, "The outbox was not sent.");
            await Task.Delay(50);
        }

        // Handled after what the outbox sent, since the stub takes writes one by one.
        await _rpc!.CallAsync(
            PlatformQueues.Default,
            JsonSafe.Serialize(new BusMessage { Type = BusServiceTypeEnum.DATA, Resource = "Conversations", Action = "BARRIER" }));
        return _platform!.Calls;
    }

    public RabbitMQSettings Broker { get; } = new()
    {
        Hostname = Environment.GetEnvironmentVariable("RABBITMQ_TEST_HOST") ?? "",
        Username = Environment.GetEnvironmentVariable("RABBITMQ_TEST_USER") ?? "guest",
        Password = Environment.GetEnvironmentVariable("RABBITMQ_TEST_PASSWORD") ?? "guest",
        Timeout = 20,
    };

    public async Task InitializeAsync()
    {
        if (!IntegrationFactAttribute.IsEnabled)
            return;

        var server = Environment.GetEnvironmentVariable("SQL_TEST_CONNECTION")
            ?? throw new InvalidOperationException("SQL_TEST_CONNECTION is required in CI.");
        _rpc = new RabbitRpcClient(Options.Create(Broker), Serilog.Core.Logger.None);
        _platform = new PlatformStub(Broker);
        (_process, _host) = await ConsumerProcess.StartAsync(
            main,
            stopOnceBuilt: false,
            $"--ConnectionStrings:Database={server};Initial Catalog={typeof(TContext).Name}_Tests_{Guid.NewGuid():N}",
            $"--RabbitMQ:Hostname={Broker.Hostname}",
            $"--RabbitMQ:Username={Broker.Username}",
            $"--RabbitMQ:Password={Broker.Password}");

        var deadline = DateTime.UtcNow + StartTimeout;
        while (!await _rpc.HasActiveConsumerAsync(_queue))
        {
            if (_process.Completion.IsCompleted || DateTime.UtcNow > deadline)
                throw new InvalidOperationException("The consumer did not start listening; see the log above.");

            await Task.Delay(250);
        }
    }

    public async Task DisposeAsync()
    {
        if (_rpc is not null)
            await _rpc.DisposeAsync();

        if (_process is null || _host is null)
            return;

        await using (var scope = _host.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<TContext>().Database.EnsureDeletedAsync();

        _host.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        await _process.Completion;
        await _platform!.DisposeAsync();
    }

    /// <summary>
    /// Sends one bus message and returns the parsed answer.
    /// </summary>
    public async Task<JsonElement> SendAsync(
        string resource,
        string action,
        object? data = null,
        Guid? caller = null,
        Guid? publicId = null,
        int? id = null,
        BusServiceTypeEnum type = BusServiceTypeEnum.DATA)
    {
        var answer = await _rpc!.CallAsync(_queue, JsonSafe.Serialize(new BusMessage
        {
            Type = type,
            Resource = resource,
            Action = action,
            Data = data is null ? null : JsonSerializer.Serialize(data, JsonSerializerOptions.Web),
            PublicId = publicId,
            Id = id,
            Caller = caller is null ? null : new CallerIdentity { Subject = caller.ToString() },
        }));

        using var document = JsonDocument.Parse(answer);
        return document.RootElement.Clone();
    }

    /// <summary>
    /// Announces that a player deleted their account, as Platform does. The game handles it some time later.
    /// </summary>
    public async Task PublishUserDeletedAsync(Guid accountId, Guid userPublicId)
    {
        await using var publisher = new RabbitIntegrationEventPublisher(Options.Create(Broker), Serilog.Core.Logger.None);
        await publisher.PublishAsync(
            IntegrationExchanges.PlatformEvents, new UserDeletedEvent { AccountId = accountId, UserPublicId = userPublicId });
    }

    private async Task<int> CountOutboxAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TContext>().Set<OutboxMessage>().CountAsync();
    }
}
