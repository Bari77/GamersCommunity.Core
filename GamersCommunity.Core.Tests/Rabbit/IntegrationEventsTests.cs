using System.Collections.Concurrent;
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
            foreach (var queue in new[] { $"{_exchange}_a", $"{_exchange}_b" })
            {
                foreach (var name in new[] { queue, $"{queue}.failed", $"{queue}.retry.10000ms", $"{queue}.retry.60000ms", $"{queue}.retry.600000ms", $"{queue}.retry.3600000ms" })
                    await channel.QueueDeleteAsync(name);
            }

            await channel.ExchangeDeleteAsync(_exchange);
        }
    }

    [RabbitFact]
    public async Task A_failed_event_is_tried_again_then_kept_aside()
    {
        var queue = $"{_exchange}_retry";
        using var subscriber = new FlakySubscriber(_exchange, queue);
        await using var publisher = new RabbitIntegrationEventPublisher(Options.Create(RabbitFactAttribute.Broker), Logger.None);
        await using var connection = await ConnectAsync();
        await using var channel = await connection.CreateChannelAsync();
        await subscriber.StartAsync(default);
        await subscriber.Ready.Task.WaitAsync(TimeSpan.FromSeconds(15));

        try
        {
            await publisher.PublishAsync(_exchange, new UserIdentityChangedEvent { Nickname = "poison" });
            await publisher.PublishAsync(_exchange, new UserIdentityChangedEvent { Nickname = "flaky" });
            await publisher.PublishAsync(_exchange, new UserIdentityChangedEvent { Nickname = "fine" });

            BasicGetResult? failed = null;
            for (var i = 0; i < 100 && (failed is null || !subscriber.Handled.Contains("flaky")); i++)
            {
                await Task.Delay(100);
                failed ??= await channel.BasicGetAsync($"{queue}.failed", autoAck: true);
            }

            Assert.Equal(["fine", "flaky"], subscriber.Handled);
            Assert.Equal(3, subscriber.Attempts("poison"));
            Assert.Contains("poison", System.Text.Encoding.UTF8.GetString(failed!.Body.Span), StringComparison.Ordinal);
            Assert.Null(await channel.BasicGetAsync($"{queue}.failed", autoAck: true));
        }
        finally
        {
            await subscriber.StopAsync(default);
            foreach (var name in new[] { queue, $"{queue}.failed", $"{queue}.retry.200ms", $"{queue}.retry.400ms" })
                await channel.QueueDeleteAsync(name);
            await channel.ExchangeDeleteAsync(_exchange);
        }
    }

    private static Task<IConnection> ConnectAsync()
    {
        var broker = RabbitFactAttribute.Broker;
        return new ConnectionFactory { HostName = broker.Hostname, UserName = broker.Username, Password = broker.Password }
            .CreateConnectionAsync();
    }

    private sealed class FlakySubscriber(string exchange, string queue)
        : IntegrationEventSubscriber(Options.Create(RabbitFactAttribute.Broker), Logger.None)
    {
        private readonly ConcurrentQueue<string> _attempts = new();

        public ConcurrentQueue<string> Handled { get; } = new();

        public TaskCompletionSource Ready { get; } = new();

        protected override string Exchange => exchange;

        protected override string Queue => queue;

        protected override IReadOnlyList<TimeSpan> RetryDelays { get; } = [TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(400)];

        public int Attempts(string name) => _attempts.Count(a => a == name);

        protected override Task OnSubscribedAsync(CancellationToken ct)
        {
            Ready.TrySetResult();
            return Task.CompletedTask;
        }

        protected override Task HandleAsync(string type, string json, CancellationToken ct)
        {
            var name = IntegrationEventSerializer.Deserialize<UserIdentityChangedEvent>(json)!.Nickname;
            _attempts.Enqueue(name);
            if (name == "poison" || (name == "flaky" && Attempts(name) < 3))
                throw new InvalidOperationException("Not now.");

            Handled.Enqueue(name);
            return Task.CompletedTask;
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
