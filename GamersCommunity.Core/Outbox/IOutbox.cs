using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Outbox;

/// <summary>
/// Sends messages through the service's database, so that a RabbitMQ outage or a crash does not lose them.
/// </summary>
/// <remarks>
/// A message added before the caller's own <c>SaveChangesAsync</c> is saved with it: both happen, or neither.
/// Delivery is at least once, so the receiver must accept the same message twice.
/// </remarks>
public interface IOutbox
{
    /// <summary>
    /// Queues an integration event for a fanout exchange. Sent once the <c>DbContext</c> of the scope is saved.
    /// </summary>
    void Add(string exchange, IntegrationEvent integrationEvent);

    /// <summary>
    /// Queues a request to another service whose answer does not matter. Sent once the <c>DbContext</c> of the scope is saved.
    /// </summary>
    void Add(string queue, BusMessage request);

    /// <summary>
    /// Saves the <c>DbContext</c> of the scope, for a caller with nothing else to save.
    /// </summary>
    Task SaveAsync(CancellationToken ct = default);
}
