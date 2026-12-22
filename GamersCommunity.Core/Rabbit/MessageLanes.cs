namespace GamersCommunity.Core.Rabbit;

/// <summary>
/// Runs messages side by side, except the exclusive ones, which run one after the other in arrival order.
/// </summary>
internal sealed class MessageLanes(int maxConcurrency) : IDisposable
{
    private readonly Lock _sync = new();
    private readonly HashSet<Task> _running = [];
    private readonly SemaphoreSlim _slots = new(maxConcurrency, maxConcurrency);
    private readonly SemaphoreSlim _exclusive = new(1, 1);

    /// <summary>
    /// Queues a message and returns at once. When <paramref name="stopping"/> fires, what has not started never will.
    /// </summary>
    /// <param name="exclusive">Whether the message must wait for the previous exclusive one.</param>
    /// <param name="handle">Handles the message. Must not throw.</param>
    /// <param name="stopping">Fires when the consumer stops.</param>
    public void Run(bool exclusive, Func<Task> handle, CancellationToken stopping)
    {
        // Called synchronously up to the first wait: that is what keeps the exclusive messages in arrival order.
        var task = RunAsync(exclusive || maxConcurrency == 1, handle, stopping);
        lock (_sync)
            _running.Add(task);

        task.ContinueWith(Forget, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    /// <summary>
    /// Waits for the started messages, at most <paramref name="grace"/>.
    /// </summary>
    /// <returns>Whether they all finished.</returns>
    public async Task<bool> DrainAsync(TimeSpan grace)
    {
        Task[] running;
        lock (_sync)
            running = [.. _running];

        var all = Task.WhenAll(running);
        return await Task.WhenAny(all, Task.Delay(grace)) == all;
    }

    public void Dispose()
    {
        _slots.Dispose();
        _exclusive.Dispose();
    }

    private async Task RunAsync(bool exclusive, Func<Task> handle, CancellationToken stopping)
    {
        try
        {
            if (exclusive)
                await _exclusive.WaitAsync(stopping);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        try
        {
            await _slots.WaitAsync(stopping);
            try
            {
                // Leaves the RabbitMQ dispatcher free to deliver the next message.
                await Task.Yield();
                if (!stopping.IsCancellationRequested)
                    await handle();
            }
            finally
            {
                _slots.Release();
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // Not started: the broker gives the message to the next consumer.
        }
        finally
        {
            if (exclusive)
                _exclusive.Release();
        }
    }

    private void Forget(Task task)
    {
        lock (_sync)
            _running.Remove(task);
    }
}
