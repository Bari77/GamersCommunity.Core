using System.Threading.Channels;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Tests.Support;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Rabbit;

public sealed class TransientSubscriberTests
{
    private readonly string _exchange = $"gc_core_tests_{Guid.NewGuid():N}";

    [RabbitFact]
    public async Task Two_instances_sharing_a_queue_name_both_receive_the_event()
    {
        using var first = new Subscriber(_exchange);
        using var second = new Subscriber(_exchange);
        await using var publisher = new RabbitIntegrationEventPublisher(Options.Create(RabbitFactAttribute.Broker), Logger.None);

        await first.StartAsync(default);
        await second.StartAsync(default);
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var received = Task.WhenAll(first.Received.Reader.ReadAsync(timeout.Token).AsTask(), second.Received.Reader.ReadAsync(timeout.Token).AsTask());

            // Repeated, as the real publishers do: a transient queue misses what was sent before it existed.
            while (!received.IsCompleted)
            {
                await publisher.PublishAsync(_exchange, new GameCatalogEvent { EnabledGameIds = ["chessarena"] });
                await Task.WhenAny(received, Task.Delay(100));
            }

            Assert.All(await received, e => Assert.Equal(["chessarena"], e.EnabledGameIds));
        }
        finally
        {
            await first.StopAsync(default);
            await second.StopAsync(default);
            await DeleteExchangeAsync();
        }
    }

    private async Task DeleteExchangeAsync()
    {
        var factory = new ConnectionFactory
        {
            HostName = RabbitFactAttribute.Broker.Hostname,
            UserName = RabbitFactAttribute.Broker.Username,
            Password = RabbitFactAttribute.Broker.Password,
        };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeleteAsync(_exchange);
    }

    private sealed class Subscriber(string exchange)
        : IntegrationEventSubscriber(Options.Create(RabbitFactAttribute.Broker), Logger.None)
    {
        public Channel<GameCatalogEvent> Received { get; } = Channel.CreateUnbounded<GameCatalogEvent>();

        protected override string Exchange => exchange;

        protected override string Queue => $"{exchange}_shared";

        protected override bool Transient => true;

        protected override Task HandleAsync(string type, string json, CancellationToken ct)
        {
            Received.Writer.TryWrite(IntegrationEventSerializer.Deserialize<GameCatalogEvent>(json)!);
            return Task.CompletedTask;
        }
    }
}
