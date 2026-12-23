using System.Collections.Concurrent;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.Options;

namespace GamersCommunity.Core.Tests;

/// <summary>
/// Answers on the Platform queue: nobody is sanctioned, only <see cref="Moderator"/> moderates,
/// everybody is friends, every Whispers channel is accepted.
/// </summary>
public sealed class PlatformStub : IAsyncDisposable
{
    /// <summary>
    /// Caller who moderates every game.
    /// </summary>
    public static readonly Guid Moderator = Guid.NewGuid();

    private readonly ConcurrentQueue<string> _calls = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _listening;

    public PlatformStub(RabbitMQSettings broker)
    {
        var router = new BusRouter(
        [
            new PlatformStubService("Users", _calls, m => $$"""{"userPublicId":"{{UserOf(Guid.Parse(m.Caller!.Subject!))}}","banned":false,"activeMute":null,"isModerator":{{(m.Caller.Subject == Moderator.ToString() ? "true" : "false")}}}"""),
            new PlatformStubService("Friends", _calls, _ => """{"areFriends":true}"""),
            new PlatformStubService("Reports", _calls, _ => "{}"),
            new PlatformStubService("Conversations", _calls, _ => "true"),
        ]);
        _listening = new PlatformStubConsumer(Options.Create(broker), router) { QUEUE = PlatformQueues.Default }
            .StartListeningAsync(_stop.Token);
    }

    public IReadOnlyCollection<string> Calls => _calls;

    /// <summary>
    /// Platform account of a caller: another id than the token subject, as in production.
    /// </summary>
    public static Guid UserOf(Guid caller)
    {
        var bytes = caller.ToByteArray();
        bytes[0] ^= 0xFF;
        return new Guid(bytes);
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _listening;
        _stop.Dispose();
    }
}
