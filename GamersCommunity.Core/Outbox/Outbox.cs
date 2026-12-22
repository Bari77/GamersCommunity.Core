using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Outbox;

/// <summary>
/// Outbox stored next to the data of <typeparamref name="TContext"/>.
/// </summary>
public sealed class Outbox<TContext> : IOutbox
    where TContext : DbContext
{
    private readonly TContext _context;
    private bool _pending;

    public Outbox(TContext context, OutboxSignal signal)
    {
        _context = context;
        context.SavedChanges += (_, _) =>
        {
            if (!_pending)
                return;

            _pending = false;
            signal.Set();
        };
    }

    public void Add(string exchange, IntegrationEvent integrationEvent) => Add(new OutboxMessage
    {
        Exchange = exchange,
        MessageId = integrationEvent.EventId.ToString("N"),
        Type = integrationEvent.Type,
        Body = IntegrationEventSerializer.Serialize((object)integrationEvent),
    });

    public void Add(string queue, BusMessage request) => Add(new OutboxMessage
    {
        RoutingKey = queue,
        MessageId = Guid.NewGuid().ToString("N"),
        Type = $"{request.Resource}.{request.Action}",
        Body = JsonSafe.Serialize(request),
    });

    public Task SaveAsync(CancellationToken ct = default) => _context.SaveChangesAsync(ct);

    private void Add(OutboxMessage message)
    {
        message.CreatedAt = DateTime.UtcNow;
        _context.Add(message);
        _pending = true;
    }
}
