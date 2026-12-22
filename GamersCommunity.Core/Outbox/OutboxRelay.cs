using System.Text;
using GamersCommunity.Core.Rabbit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog;

namespace GamersCommunity.Core.Outbox;

/// <summary>
/// Sends the saved messages to RabbitMQ in order, and removes each one once the broker confirmed it.
/// </summary>
public sealed class OutboxRelay<TContext>(
    IServiceScopeFactory scopeFactory,
    OutboxSignal signal,
    IOptions<RabbitMQSettings> opts,
    ILogger logger) : BackgroundService
    where TContext : DbContext
{
    private const int BatchSize = 50;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private readonly ConnectionFactory _factory = new()
    {
        HostName = opts.Value.Hostname,
        UserName = opts.Value.Username,
        Password = opts.Value.Password,
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        IConnection? connection = null;
        IChannel? channel = null;
        var failing = false;
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    int sent;
                    do
                    {
                        await using var scope = scopeFactory.CreateAsyncScope();
                        var context = scope.ServiceProvider.GetRequiredService<TContext>();
                        var batch = await context.Set<OutboxMessage>().OrderBy(m => m.Id).Take(BatchSize).ToListAsync(stoppingToken);
                        sent = batch.Count;
                        if (sent == 0)
                            break;

                        if (channel is not { IsOpen: true })
                        {
                            if (connection is not null)
                                await connection.DisposeAsync();
                            connection = await _factory.CreateConnectionAsync(stoppingToken);
                            channel = await connection.CreateChannelAsync(
                                new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
                                stoppingToken);
                        }

                        foreach (var message in batch)
                        {
                            await SendAsync(channel, message, stoppingToken);
                            await RemoveAsync(context, message, stoppingToken);
                        }
                    }
                    while (sent == BatchSize);

                    failing = false;
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
                {
                    // Logged once per outage: the messages wait in the database.
                    if (!failing)
                        logger.Error(ex, "Could not send the outbox; retrying every {Delay}s.", RetryDelay.TotalSeconds);
                    failing = true;
                }

                if (failing)
                    await Task.Delay(RetryDelay, stoppingToken);
                else
                    await signal.WaitAsync(PollInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is stopping: what is left goes out at the next start.
        }
        finally
        {
            if (connection is not null)
                await connection.DisposeAsync();
        }
    }

    private static async Task RemoveAsync(TContext context, OutboxMessage message, CancellationToken ct)
    {
        context.Remove(message);
        try
        {
            await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another instance, up during a deployment, sent it too.
            context.ChangeTracker.Clear();
        }
    }

    private async Task SendAsync(IChannel channel, OutboxMessage message, CancellationToken ct)
    {
        // Declared as their owners do, so a message is not dropped because the receiver never started.
        if (message.Exchange.Length > 0)
            await channel.ExchangeDeclareAsync(message.Exchange, ExchangeType.Fanout, durable: true, autoDelete: false, cancellationToken: ct);
        else
            await channel.QueueDeclareAsync(message.RoutingKey, durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);

        await channel.BasicPublishAsync(
            exchange: message.Exchange,
            routingKey: message.RoutingKey,
            mandatory: false,
            basicProperties: new BasicProperties
            {
                ContentType = "application/json",
                ContentEncoding = "utf-8",
                DeliveryMode = DeliveryModes.Persistent,
                MessageId = message.MessageId,
                CorrelationId = message.MessageId,
                Type = message.Type,
            },
            body: Encoding.UTF8.GetBytes(message.Body),
            cancellationToken: ct);

        logger.Debug("Sent '{Type}' from the outbox (messageId={MessageId}).", message.Type, message.MessageId);
    }
}
