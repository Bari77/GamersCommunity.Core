using System.Diagnostics;
using System.Text;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Telemetry;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace GamersCommunity.Core.Events;

/// <summary>
/// Background service that binds a microservice-owned durable queue to a fanout exchange
/// and dispatches every received integration event to <see cref="HandleAsync"/>.
/// </summary>
/// <remarks>
/// <para>
/// Each subscriber owns its queue, so a microservice that is down accumulates events and catches up
/// on restart instead of losing them.
/// </para>
/// <para>
/// Delivery is at-least-once: implementations of <see cref="HandleAsync"/> must be idempotent and
/// must discard an event older than the state they already hold.
/// </para>
/// </remarks>
public abstract class IntegrationEventSubscriber(IOptions<RabbitMQSettings> opts, ILogger logger) : BackgroundService
{
    private const ushort PrefetchCount = 10;
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(3);

    private readonly ConnectionFactory _factory = new()
    {
        HostName = opts.Value.Hostname,
        UserName = opts.Value.Username,
        Password = opts.Value.Password,
    };

    /// <summary>
    /// Fanout exchange to subscribe to. See <see cref="IntegrationExchanges"/>.
    /// </summary>
    protected abstract string Exchange { get; }

    /// <summary>
    /// Durable queue owned by this microservice. Build it with
    /// <see cref="IntegrationQueues.ForMicroservice"/> so every game follows the same convention.
    /// </summary>
    protected abstract string Queue { get; }

    /// <summary>
    /// True when a missed event does not matter because the publisher repeats it. The queue then only lives as
    /// long as the connection, and every instance gets its own, so that all of them receive every event.
    /// </summary>
    protected virtual bool Transient => false;

    /// <summary>
    /// Handles one event. Unknown types should be ignored rather than throwing, so that a publisher
    /// can introduce new events without breaking existing subscribers.
    /// </summary>
    /// <param name="type">Value of the <c>type</c> discriminator.</param>
    /// <param name="json">Raw JSON payload.</param>
    /// <param name="ct">Cancellation token.</param>
    protected abstract Task HandleAsync(string type, string json, CancellationToken ct);

    /// <summary>
    /// Runs each time the queue is bound and consumed, at startup and after every reconnection. A transient subscriber
    /// can ask here for the state it missed, e.g. with
    /// <see cref="GameDiscoveryExtensions.RequestGameDiscoveryAsync"/>. A failure is logged and does not drop the subscription.
    /// </summary>
    protected virtual Task OnSubscribedAsync(CancellationToken ct) => Task.CompletedTask;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await _factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                var queue = Transient ? $"{Queue}_{Guid.NewGuid():N}" : Queue;

                await channel.ExchangeDeclareAsync(
                    exchange: Exchange,
                    type: ExchangeType.Fanout,
                    durable: true,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);

                await channel.QueueDeclareAsync(
                    queue: queue,
                    durable: !Transient,
                    exclusive: Transient,
                    autoDelete: Transient,
                    arguments: null,
                    cancellationToken: stoppingToken);

                await channel.QueueBindAsync(
                    queue: queue,
                    exchange: Exchange,
                    routingKey: string.Empty,
                    arguments: null,
                    cancellationToken: stoppingToken);

                await channel.BasicQosAsync(0, PrefetchCount, false, stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                    using var trace = BusTelemetry.StartConsumer("event", ea.BasicProperties?.Headers, Queue);
                    using var inflight = BusTelemetry.Enter(Queue);
                    var started = Stopwatch.GetTimestamp();
                    var failed = false;
                    var eventType = (string?)null;
                    try
                    {
                        var type = IntegrationEventSerializer.ReadType(json);
                        eventType = type;
                        if (string.IsNullOrWhiteSpace(type))
                        {
                            logger.Warning("Integration event without a 'type' discriminator on '{Queue}'.", Queue);
                        }
                        else
                        {
                            using var operation = GamersTelemetry.StartEvent(type);
                            try
                            {
                                await HandleAsync(type, json, stoppingToken);
                            }
                            catch (Exception ex) when (ex is not OperationCanceledException)
                            {
                                operation.Fail();
                                throw;
                            }
                        }

                        await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        failed = true;
                        trace.Activity?.SetStatus(ActivityStatusCode.Error);
                        logger.Error(ex, "Failed to handle integration event on '{Queue}'.", Queue);
                        await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, cancellationToken: stoppingToken);
                    }
                    finally
                    {
                        BusTelemetry.RecordHandled(
                            Queue,
                            failed,
                            Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                            eventType);
                    }
                };

                await channel.BasicConsumeAsync(
                    queue: queue,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                logger.Information("Subscribed to '{Exchange}' through queue '{Queue}'.", Exchange, Queue);

                try
                {
                    await OnSubscribedAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.Warning(ex, "Subscriber on '{Queue}' could not finish its startup step.", Queue);
                }

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Subscriber on '{Queue}' disconnected; retrying in {Delay}s.", Queue, ReconnectDelay.TotalSeconds);
                try
                {
                    await Task.Delay(ReconnectDelay, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
