using System.Diagnostics;
using Microsoft.Extensions.Hosting;

namespace GamersCommunity.Core.Tests;

/// <summary>
/// Runs the real program of a game in the test process and hands over the host it builds.
/// </summary>
public sealed class ConsumerProcess : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>
{
    private readonly TaskCompletionSource<IHost> _host = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<IDisposable> _subscriptions = [];
    private readonly bool _stopOnceBuilt;

    private ConsumerProcess(bool stopOnceBuilt) => _stopOnceBuilt = stopOnceBuilt;

    /// <summary>
    /// Completes when the consumer stops. The program logs its failures instead of throwing them.
    /// </summary>
    public Task Completion { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Builds the host and stops before the migrations: no infrastructure is needed.
    /// </summary>
    public static async Task<IHost> BuildHostAsync(Func<string[], Task> main) =>
        (await StartAsync(main, stopOnceBuilt: true)).Host;

    public static async Task<(ConsumerProcess Process, IHost Host)> StartAsync(
        Func<string[], Task> main,
        bool stopOnceBuilt,
        params string[] args)
    {
        var process = new ConsumerProcess(stopOnceBuilt);
        process._subscriptions.Add(DiagnosticListener.AllListeners.Subscribe(process));

        // Development validates the scopes and every constructor when the container is built.
        process.Completion = Task.Run(() => main(
            [$"--contentRoot={AppContext.BaseDirectory}", "--environment=Development", .. args]));
        await Task.WhenAny(process._host.Task, process.Completion);
        foreach (var subscription in process._subscriptions)
            subscription.Dispose();

        if (!process._host.Task.IsCompleted)
        {
            await process.Completion;
            throw new InvalidOperationException("The consumer stopped before its host was built; see the log above.");
        }

        return (process, await process._host.Task);
    }

    void IObserver<DiagnosticListener>.OnNext(DiagnosticListener listener)
    {
        if (listener.Name == "Microsoft.Extensions.Hosting")
            _subscriptions.Add(listener.Subscribe(this));
    }

    void IObserver<KeyValuePair<string, object?>>.OnNext(KeyValuePair<string, object?> message)
    {
        if (message is not { Key: "HostBuilt", Value: IHost host })
            return;

        _host.TrySetResult(host);
        if (_stopOnceBuilt)
            throw new HostAbortedException();
    }

    void IObserver<DiagnosticListener>.OnCompleted()
    {
    }

    void IObserver<DiagnosticListener>.OnError(Exception error)
    {
    }

    void IObserver<KeyValuePair<string, object?>>.OnCompleted()
    {
    }

    void IObserver<KeyValuePair<string, object?>>.OnError(Exception error)
    {
    }
}
