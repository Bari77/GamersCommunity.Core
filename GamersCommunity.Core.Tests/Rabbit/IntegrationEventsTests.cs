using System.Threading.Channels;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Tests.Support;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Rabbit;

public sealed class IntegrationEventsTests
{
    private readonly string _exchange = $"gc_core_tests_{Guid.NewGuid():N}";

    [RabbitFact]
    public async Task Every_subscriber_receives_the_event_and_survives_a_failure()
    {
        using var first = new Subscriber(_exchange, $"{_exchange}_a");
        using var second = new Subscriber(_exchange, $"{_exchange}_b");
        var factory = new ConnectionFactory
        {
            HostName = RabbitFactAttribute.Broker.Hostname,
            UserName = RabbitFactAttribute.Broker.Username,
            Password = RabbitFactAttribute.Broker.Password,
        };
        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        // Declared up front so that nothing published below can be lost while the subscribers start.
        await channel.ExchangeDeclareAsync(_exchange, ExchangeType.Fanout, durable: true);
        foreach (var queue in new[] { $"{_exchange}_a", $"{_exchange}_b" })
        {
            await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false);
            await channel.QueueBindAsync(queue, _exchange, string.Empty);
        }

        try
        {
            await first.StartAsync(default);
            await second.StartAsync(default);
            await using var publisher = new RabbitIntegrationEventPublisher(Options.Create(RabbitFactAttribute.Broker), Logger.None);
            var poison = new UserIdentityChangedEvent { Nickname = "poison" };
            var valid = new UserIdentityChangedEvent { UserPublicId = Guid.NewGuid(), Nickname = "Éowyn" };

            await publisher.PublishAsync(_exchange, poison);
            await publisher.PublishAsync(_exchange, valid);

            Assert.Equal(valid, await first.ReceiveAsync());
            Assert.Equal(valid, await second.ReceiveAsync());
        }
        finally
        {
            await first.StopAsync(default);
            await second.StopAsync(default);
            await channel.QueueDeleteAsync($"{_exchange}_a");
            await channel.QueueDeleteAsync($"{_exchange}_b");
            await channel.ExchangeDeleteAsync(_exchange);
        }
    }

    private sealed class Subscriber(string exchange, string queue)
        : IntegrationEventSubscriber(Options.Create(RabbitFactAttribute.Broker), Logger.None)
    {
        private readonly Channel<UserIdentityChangedEvent> _received = Channel.CreateUnbounded<UserIdentityChangedEvent>();

        protected override string Exchange => exchange;

        protected override string Queue => queue;

        public async Task<UserIdentityChangedEvent> ReceiveAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            return await _received.Reader.ReadAsync(timeout.Token);
        }

        protected override Task HandleAsync(string type, string json, CancellationToken ct)
        {
            Assert.Equal(IntegrationEventTypes.UserIdentityChanged, type);
            var received = IntegrationEventSerializer.Deserialize<UserIdentityChangedEvent>(json)!;
            if (received.Nickname == "poison")
            {
                throw new InvalidOperationException("Cannot handle this one.");
            }

            _received.Writer.TryWrite(received);
            return Task.CompletedTask;
        }
    }
}
