namespace GamersCommunity.Core.Outbox;

/// <summary>
/// A message waiting in the service's own database until RabbitMQ has it. Mapped by
/// <see cref="OutboxModelBuilderExtensions.AddOutbox"/>.
/// </summary>
public class OutboxMessage
{
    /// <summary>Sending order.</summary>
    public long Id { get; set; }

    /// <summary>Fanout exchange, or empty to send straight to the queue named by <see cref="RoutingKey"/>.</summary>
    public string Exchange { get; set; } = string.Empty;

    public string RoutingKey { get; set; } = string.Empty;

    /// <summary>Stays the same if the message is sent twice, so receivers can recognise it.</summary>
    public string MessageId { get; set; } = string.Empty;

    /// <summary>Name shown in the logs: event type, or resource and action.</summary>
    public string Type { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
