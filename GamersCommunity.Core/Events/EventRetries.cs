using System.Globalization;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace GamersCommunity.Core.Events;

/// <summary>
/// Waiting queues of a subscriber: one per retry delay, which gives the event back when the delay ends, and one for the
/// events that failed every time.
/// </summary>
/// <remarks>
/// The subscriber's own queue keeps its arguments, since RabbitMQ refuses to declare an existing queue differently.
/// </remarks>
internal sealed class EventRetries : IAsyncDisposable
{
    private const string AttemptHeader = "x-gc-attempt";
    private readonly IChannel _channel;
    private readonly string _queue;
    private readonly IReadOnlyList<TimeSpan> _delays;

    private EventRetries(IChannel channel, string queue, IReadOnlyList<TimeSpan> delays)
    {
        _channel = channel;
        _queue = queue;
        _delays = delays;
    }

    public static string FailedQueue(string queue) => $"{queue}.failed";

    public static string RetryQueue(string queue, TimeSpan delay) =>
        string.Create(CultureInfo.InvariantCulture, $"{queue}.retry.{(long)delay.TotalMilliseconds}ms");

    public static async Task<EventRetries> OpenAsync(
        IConnection connection,
        string queue,
        IReadOnlyList<TimeSpan> delays,
        CancellationToken ct)
    {
        var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            ct);
        foreach (var delay in delays)
        {
            await channel.QueueDeclareAsync(
                RetryQueue(queue, delay),
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-message-ttl"] = (long)delay.TotalMilliseconds,
                    ["x-dead-letter-exchange"] = string.Empty,
                    ["x-dead-letter-routing-key"] = queue,
                },
                cancellationToken: ct);
        }

        await channel.QueueDeclareAsync(FailedQueue(queue), durable: true, exclusive: false, autoDelete: false, cancellationToken: ct);
        return new EventRetries(channel, queue, delays);
    }

    /// <summary>
    /// Copies the event to the queue of its next attempt.
    /// </summary>
    /// <returns>The pause before the next attempt, or null when there is none left.</returns>
    public async Task<TimeSpan?> SetAsideAsync(BasicDeliverEventArgs ea, CancellationToken ct)
    {
        var headers = new Dictionary<string, object?>(ea.BasicProperties.Headers ?? new Dictionary<string, object?>());
        var attempt = headers.TryGetValue(AttemptHeader, out var value) && value is int done ? done : 0;
        TimeSpan? delay = attempt < _delays.Count ? _delays[attempt] : null;

        // Back to zero in the failed queue, so an event moved back by hand gets all its attempts again.
        headers[AttemptHeader] = delay is null ? 0 : attempt + 1;
        await _channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: delay is { } pause ? RetryQueue(_queue, pause) : FailedQueue(_queue),
            mandatory: true,
            basicProperties: new BasicProperties(ea.BasicProperties) { Headers = headers, DeliveryMode = DeliveryModes.Persistent },
            body: ea.Body,
            cancellationToken: ct);
        return delay;
    }

    public ValueTask DisposeAsync() => _channel.DisposeAsync();
}
