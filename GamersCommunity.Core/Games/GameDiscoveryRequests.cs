using System.Threading.Channels;

namespace GamersCommunity.Core.Games;

/// <summary>
/// Wakes a periodic publisher when a discovery request arrives. Requests received while one is pending count as one.
/// </summary>
public sealed class GameDiscoveryRequests
{
    private readonly Channel<bool> _pending = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    /// <summary>
    /// Asks the publisher to publish now.
    /// </summary>
    public void Request() => _pending.Writer.TryWrite(true);

    /// <summary>
    /// Waits for a request or for <paramref name="interval"/>, whichever comes first.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled.</exception>
    public async Task WaitAsync(TimeSpan interval, CancellationToken ct)
    {
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
        wait.CancelAfter(interval);
        try
        {
            await _pending.Reader.ReadAsync(wait.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // The interval elapsed.
        }
    }
}
