using System.Text;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Outbox;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Tests.Data;
using GamersCommunity.Core.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Outbox;

public sealed class OutboxTests
{
    private readonly string _name = $"gc_core_tests_{Guid.NewGuid():N}";

    [RabbitFact]
    public async Task Saved_messages_are_sent_in_order_then_removed()
    {
        await using var connection = await ConnectAsync();
        await using var channel = await connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(_name, ExchangeType.Fanout, durable: true);
        await channel.QueueDeclareAsync(_name, durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(_name, _name, string.Empty);
        await using var services = Services(RabbitFactAttribute.Broker);
        var relay = services.GetServices<IHostedService>().Single();
        await relay.StartAsync(default);

        try
        {
            await using (var scope = services.CreateAsyncScope())
            {
                var outbox = scope.ServiceProvider.GetRequiredService<IOutbox>();
                scope.ServiceProvider.GetRequiredService<GadgetDbContext>().Gadgets.Add(new Gadget { Name = "saved" });
                outbox.Add(_name, new UserIdentityChangedEvent { Nickname = "Éowyn" });
                outbox.Add(_name, new BusMessage { Resource = "Conversations", Action = "DELETE_GUILD" });
                await outbox.SaveAsync();
            }

            Assert.Equal("Éowyn", IntegrationEventSerializer.Deserialize<UserIdentityChangedEvent>(await ReceiveAsync(channel))!.Nickname);
            Assert.Equal("DELETE_GUILD", JsonSafe.Deserialize<BusMessage>(await ReceiveAsync(channel))!.Action);
            await WaitForAsync(async () => await CountAsync(services) == 0);
        }
        finally
        {
            await relay.StopAsync(default);
            await channel.QueueDeleteAsync(_name);
            await channel.ExchangeDeleteAsync(_name);
        }
    }

    [Fact]
    public async Task Messages_wait_in_the_database_while_the_broker_is_unreachable()
    {
        await using var services = Services(new RabbitMQSettings { Hostname = "unused.invalid", Username = "", Password = "", Timeout = 1 });
        var relay = services.GetServices<IHostedService>().Single();
        await relay.StartAsync(default);

        await using (var scope = services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<IPlatformConversationsClient>().DeleteManagedChannelAsync("key");
        await Task.Delay(300);
        await relay.StopAsync(default);

        await using var check = services.CreateAsyncScope();
        var waiting = Assert.Single(await check.ServiceProvider.GetRequiredService<GadgetDbContext>().Set<OutboxMessage>().ToListAsync());
        Assert.Equal(PlatformQueues.Default, waiting.RoutingKey);
        Assert.Equal("Conversations.DELETE_GUILD", waiting.Type);
    }

    [Fact]
    public async Task Nothing_is_kept_when_the_work_is_not_saved()
    {
        await using var services = Services(new RabbitMQSettings { Hostname = "unused.invalid", Username = "", Password = "", Timeout = 1 });

        await using (var scope = services.CreateAsyncScope())
            scope.ServiceProvider.GetRequiredService<IOutbox>().Add(_name, new UserIdentityChangedEvent());

        Assert.Equal(0, await CountAsync(services));
    }

    private static Task<IConnection> ConnectAsync()
    {
        var broker = RabbitFactAttribute.Broker;
        return new ConnectionFactory { HostName = broker.Hostname, UserName = broker.Username, Password = broker.Password }
            .CreateConnectionAsync();
    }

    private static async Task<int> CountAsync(ServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<GadgetDbContext>().Set<OutboxMessage>().CountAsync();
    }

    private static async Task WaitForAsync(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 100 && !await condition(); i++)
            await Task.Delay(50);
        Assert.True(await condition());
    }

    private ServiceProvider Services(RabbitMQSettings broker)
    {
        var services = new ServiceCollection();
        services.AddDbContext<GadgetDbContext>(o => o.UseInMemoryDatabase(_name));
        services.AddSingleton<ILogger>(Logger.None);
        services.AddSingleton(Options.Create(broker));
        services.AddPlatformRpcClients();
        services.AddOutbox<GadgetDbContext>();
        return services.BuildServiceProvider(validateScopes: true);
    }

    private async Task<string> ReceiveAsync(IChannel channel)
    {
        BasicGetResult? result = null;
        await WaitForAsync(async () => (result ??= await channel.BasicGetAsync(_name, autoAck: true)) is not null);
        return Encoding.UTF8.GetString(result!.Body.Span);
    }
}
