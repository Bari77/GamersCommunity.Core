namespace GamersCommunity.Core.Rabbit;

/// <summary>
/// Remembers the requests this process already took, so a message the broker delivers again after a lost
/// connection is not handled twice.
/// </summary>
/// <remarks>Used from the RabbitMQ dispatcher only, which delivers one message at a time.</remarks>
internal sealed class RecentRequests(TimeProvider time)
{
    private static readonly TimeSpan Retention = TimeSpan.FromMinutes(10);
    private readonly HashSet<string> _ids = [];
    private readonly Queue<(string Id, DateTimeOffset At)> _history = new();

    /// <summary>
    /// Records a request.
    /// </summary>
    /// <returns>False when it was already taken. A request without an id is always new.</returns>
    public bool TryTake(string? id)
    {
        var now = time.GetUtcNow();
        while (_history.TryPeek(out var oldest) && now - oldest.At > Retention)
            _ids.Remove(_history.Dequeue().Id);

        if (string.IsNullOrEmpty(id))
            return true;

        if (!_ids.Add(id))
            return false;

        _history.Enqueue((id, now));
        return true;
    }
}
