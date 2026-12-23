using System.Diagnostics;
using System.Text;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Telemetry;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace GamersCommunity.Core.Rabbit;

/// <summary>
/// Base class for RabbitMQ service consumers that read messages from a queue
/// and dispatch them (typically via a <c>BusRouter</c> in derived classes).
/// </summary>
/// <remarks>
/// <para>
/// Holds the RabbitMQ connection factory and generic routing information
/// (<see cref="EXCHANGE"/>, <see cref="QUEUE"/>). It does not open the connection
/// by itself; derived classes usually call an initialization method and start
/// the consume loop.
/// </para>
/// <para>
/// Connection parameters are read from options bound to the <c>RabbitMQ</c> section
/// (<c>Hostname</c>, <c>Username</c>, <c>Password</c>).
/// </para>
/// </remarks>
/// <param name="opts">
/// Options containing RabbitMQ settings (bound from the <c>RabbitMQ</c> configuration section).
/// </param>
/// <param name="router">
/// Router used by consumers to dispatch messages to the appropriate type/ressource/action handlers.
/// </param>
/// <param name="logger">
/// Logger of main service
/// </param>
/// <example>
/// <code>
/// public sealed class UsersConsumer : BasicServiceConsumer
/// {
///     public UsersConsumer(IOptions&lt;RabbitMQSettings&gt; opts, BusRouter router)
///         : base(opts, router)
///     {
///         QUEUE = "users_queue";
///         EXCHANGE = "users_exchange"; // optional
///     }
/// }
/// </code>
/// </example>
public abstract class BasicServiceConsumer(IOptions<RabbitMQSettings> opts, BusRouter router, ILogger logger)
{
    /// <summary>
    /// Optional RabbitMQ exchange name the consumer queue may be bound to.
    /// Leave empty to use the default exchange.
    /// </summary>
    /// <remarks>
    /// Derived classes can override or set this value during construction to
    /// bind the queue to a specific exchange (e.g., a direct exchange for RPC).
    /// </remarks>
    public virtual string EXCHANGE { get; set; } = string.Empty;

    /// <summary>
    /// The name of the RabbitMQ queue to consume from.
    /// </summary>
    /// <remarks>
    /// Must be set (non-empty) by the derived class before starting the consumer.
    /// If the queue does not exist, the initialization logic declares it with
    /// durable/non-exclusive/non-auto-delete semantics.
    /// </remarks>
    public virtual string QUEUE { get; set; } = string.Empty;

    /// <summary>
    /// RabbitMQ connection factory built from options.
    /// </summary>
    private readonly ConnectionFactory _factory = new()
    {
        HostName = opts.Value.Hostname,
        UserName = opts.Value.Username,
        Password = opts.Value.Password,
    };

    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(3);

    /// <summary>Stays under the 10 s a container gets between the stop signal and the kill.</summary>
    private static readonly TimeSpan StopGrace = TimeSpan.FromSeconds(7);
    private static readonly TimeSpan AbortGrace = TimeSpan.FromSeconds(1);

    private static readonly string[] ReadActions = ["List", "Get", "Search", "Resolve", "Options", "Count"];

    private int MaxConcurrency { get; } = Math.Clamp(opts.Value.MaxConcurrency, 1, 500);

    /// <summary>
    /// Starts consuming messages from the configured queue and keeps the method alive
    /// until the provided <paramref name="ct"/> is cancelled. Per-message errors are
    /// logged and do not stop the consumer. Broker outages are retried every few seconds
    /// instead of taking the process down.
    /// </summary>
    /// <remarks>
    /// Up to <see cref="RabbitMQSettings.MaxConcurrency"/> messages run at once (see <see cref="IsReadOnly"/>). On stop,
    /// the started ones finish and the others stay in the queue.
    /// </remarks>
    /// <param name="ct">Cancellation token to stop the consumer gracefully.</param>
    /// <exception cref="InternalServerErrorException">
    /// Thrown when the queue name is null or empty.
    /// </exception>
    public async Task StartListeningAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(QUEUE))
            throw new InternalServerErrorException("QUEUE_NULL", "Queue name must not be null or empty.");

        logger.Information("Starting consumer on host '{Host}' for queue '{Queue}'.", _factory.HostName, QUEUE);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var connection = await OpenConnectionAsync(ct);
                await using var channel = await OpenChannelAsync(connection, ct);
                using var channelGate = new SemaphoreSlim(1, 1);
                using var abort = new CancellationTokenSource();
                using var lanes = new MessageLanes(MaxConcurrency);
                var recent = new RecentRequests(TimeProvider.System);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    if (ct.IsCancellationRequested)
                        return;

                    // The client reuses its buffers once this handler returns.
                    var delivery = new Delivery(channel, channelGate, ea.DeliveryTag, ea.BasicProperties, ea.Body.ToArray());
                    if (!recent.TryTake(delivery.Properties.CorrelationId) && ea.Redelivered)
                    {
                        logger.Warning("Message delivered again after a lost connection; it was already taken (corrId={CorrelationId}).", delivery.Properties.CorrelationId);
                        await AckAsync(delivery);
                        return;
                    }

                    var message = Parse(delivery.Body, out var error);
                    lanes.Run(message is not null && !IsReadOnly(message), () => HandleAsync(delivery, message, error, abort.Token), ct);
                };

                var consumerTag = await channel.BasicConsumeAsync(queue: QUEUE!, autoAck: false, consumer: consumer, cancellationToken: ct);

                try
                {
                    await Task.Delay(Timeout.Infinite, ct);
                }
                finally
                {
                    await CancelConsumerGracefullyAsync(channel, consumerTag);
                    if (!await lanes.DrainAsync(StopGrace))
                    {
                        logger.Warning("Some messages of '{Queue}' did not finish in {Grace}s; they are cancelled and stay in the queue.", QUEUE, StopGrace.TotalSeconds);
                        await abort.CancelAsync();
                        await lanes.DrainAsync(AbortGrace);
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.Error(ex, "RabbitMQ consumer on '{Queue}' disconnected; retrying in {Delay}s.", QUEUE, ReconnectDelay.TotalSeconds);
                try
                {
                    await Task.Delay(ReconnectDelay, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Whether a message may run alongside any other. The rest runs one after the other, in arrival order, so a
    /// service can check then write without another message slipping in between.
    /// </summary>
    /// <remarks>
    /// By default: INFRA messages, and actions whose name starts with List, Get, Search, Resolve, Options or Count.
    /// Such an action must not write. Override to add the other reads of a service.
    /// </remarks>
    /// <param name="message">Message about to be queued.</param>
    protected virtual bool IsReadOnly(BusMessage message) =>
        message.Type == BusServiceTypeEnum.INFRA
        || ReadActions.Any(a => message.Action?.StartsWith(a, StringComparison.OrdinalIgnoreCase) == true);

    private static BusMessage? Parse(byte[] body, out Exception? error)
    {
        error = null;
        try
        {
            return JsonConvert.DeserializeObject<BusMessage>(Encoding.UTF8.GetString(body))
                ?? throw new InvalidOperationException("Deserialized message is null.");
        }
        catch (Exception ex)
        {
            error = ex;
            return null;
        }
    }

    /// <summary>
    /// Handles, answers, then acknowledges. A message cut short by the end of the process is not acknowledged,
    /// so the broker delivers it again.
    /// </summary>
    private async Task HandleAsync(Delivery delivery, BusMessage? message, Exception? parseError, CancellationToken abort)
    {
        using var trace = BusTelemetry.StartConsumer("consume", delivery.Properties.Headers, QUEUE);
        using var inflight = BusTelemetry.Enter(QUEUE);
        var started = Stopwatch.GetTimestamp();
        var failed = false;
        object envelope;

        if (message is null)
        {
            failed = true;
            logger.Error(parseError, "Failed to deserialize incoming message. PayloadLength={Length}", delivery.Body.Length);
            envelope = Failure("DESERIALIZE_ERROR", "Invalid payload.", parseError?.Message);
        }
        else
        {
            logger.Debug("Message received: type={Type}, resource={Resource}, action={Action}.", message.Type, message.Resource, message.Action);
            try
            {
                envelope = new RpcEnvelope<string?>(true, await router.RouteAsync(message, abort), null);
            }
            catch (OperationCanceledException) when (abort.IsCancellationRequested)
            {
                return;
            }
            catch (AppException refusal) when (refusal.IsRefusal)
            {
                logger.Information(
                    "Message refused: type={Type}, resource={Resource}, action={Action}: [{Code}] {Reason}",
                    message.Type, message.Resource, message.Action, refusal.Code, refusal.Message);
                envelope = new RpcEnvelope<object>(false, null, new RpcError(refusal.Code, refusal.Message) { Status = (int)refusal.StatusCode });
            }
            catch (Exception ex)
            {
                failed = true;
                trace.Activity?.SetStatus(ActivityStatusCode.Error);
                logger.Error(ex, "Error while routing message: type={Type}, resource={Resource}, action={Action}.", message.Type, message.Resource, message.Action);
                envelope = Failure(ex is AppException app ? app.Code : "MS_ERROR", ex.Message, ex.StackTrace);
            }
        }

        BusTelemetry.RecordHandled(QUEUE, failed, Stopwatch.GetElapsedTime(started).TotalMilliseconds, eventType: null);

        try
        {
            await ReplyAsync(delivery, envelope);
        }
        catch (Exception ex)
        {
            // The work is done: running it again for a lost answer would do it twice.
            logger.Error(ex, "Could not answer a message (corrId={CorrelationId}).", delivery.Properties.CorrelationId);
        }

        await AckAsync(delivery);
    }

    private static RpcEnvelope<object> Failure(string code, string message, string? details) =>
        new(false, null, new RpcError(code, message, details));

    private async Task AckAsync(Delivery delivery)
    {
        await delivery.ChannelGate.WaitAsync();
        try
        {
            await delivery.Channel.BasicAckAsync(delivery.Tag, multiple: false);
        }
        catch (Exception ex)
        {
            logger.Warning(ex, "Could not acknowledge a message (corrId={CorrelationId}).", delivery.Properties.CorrelationId);
        }
        finally
        {
            delivery.ChannelGate.Release();
        }
    }

    private async Task CancelConsumerGracefullyAsync(IChannel channel, string consumerTag)
    {
        if (string.IsNullOrWhiteSpace(consumerTag))
            return;

        try
        {
            await channel.BasicCancelAsync(consumerTag, cancellationToken: CancellationToken.None);
            logger.Information("Consumer '{Tag}' cancelled.", consumerTag);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not TaskCanceledException)
        {
            logger.Warning(ex, "Error while cancelling RabbitMQ consumer {Tag}.", consumerTag);
        }
    }

    private static async Task ReplyAsync(Delivery delivery, object envelope)
    {
        var requestProps = delivery.Properties;
        if (string.IsNullOrWhiteSpace(requestProps.ReplyTo))
            return;

        var replyProps = new BasicProperties
        {
            CorrelationId = requestProps.CorrelationId,
            ContentType = "application/json",
            ContentEncoding = "utf-8",
            Headers = new Dictionary<string, object?>
            {
                ["x-status"] = envelope is RpcEnvelope<object> e && e.Ok ? "ok" : "error"
            }
        };

        var json = JsonSafe.Serialize(envelope);
        var bytes = Encoding.UTF8.GetBytes(json);

        // A channel does not support concurrent publishing.
        await delivery.ChannelGate.WaitAsync();
        try
        {
            await delivery.Channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: requestProps.ReplyTo,
                mandatory: false,
                basicProperties: replyProps,
                body: bytes);
        }
        finally
        {
            delivery.ChannelGate.Release();
        }
    }

    private async Task<IConnection> OpenConnectionAsync(CancellationToken ct)
    {
        logger.Debug("Opening RabbitMQ connection to {Host}...", _factory.HostName);
        return await _factory.CreateConnectionAsync(ct);
    }

    private async Task<IChannel> OpenChannelAsync(IConnection connection, CancellationToken ct)
    {
        var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        await channel.QueueDeclareAsync(
            queue: QUEUE!,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: ct
        );

        // Enough to keep every slot busy while some messages wait for their turn; the rest stays in the queue.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: (ushort)(MaxConcurrency * 8), global: false, cancellationToken: ct);

        logger.Information("RabbitMQ channel ready. Queue '{Queue}' declared (durable=true).", QUEUE);
        return channel;
    }

    private sealed record Delivery(
        IChannel Channel,
        SemaphoreSlim ChannelGate,
        ulong Tag,
        IReadOnlyBasicProperties Properties,
        byte[] Body);
}
