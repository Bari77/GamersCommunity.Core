using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Platform;

public sealed class PlatformIdentityClientTests : IRabbitRpcClient
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly BusMessage Message = new() { Caller = new CallerIdentity { Subject = "subject" } };
    private Func<string> _answer = () => $$"""{"userPublicId":"{{User}}","banned":false}""";
    private bool _listening = true;
    private int _calls;

    [Fact]
    public async Task Platform_is_asked_once_per_caller()
    {
        var identities = new PlatformIdentityClient(this, Logger.None);

        Assert.Equal(User, await identities.FindUserPublicIdAsync(Message, default));
        Assert.Equal(User, await identities.FindUserPublicIdAsync(Message, default));
        Assert.Equal(1, _calls);
    }

    [Fact]
    public async Task An_unverified_caller_stays_unknown_until_platform_answers()
    {
        var identities = new PlatformIdentityClient(this, Logger.None);
        var answer = _answer;

        _listening = false;
        Assert.Null(await identities.FindUserPublicIdAsync(Message, default));
        Assert.Equal(0, _calls);

        _listening = true;
        _answer = () => throw new RpcException("UNAUTHORIZED");
        Assert.Null(await identities.FindUserPublicIdAsync(Message, default));
        _answer = () => throw new GatewayTimeoutException("TIMEOUT", "Too late");
        Assert.Null(await identities.FindUserPublicIdAsync(Message, default));

        _answer = answer;
        Assert.Equal(User, await identities.FindUserPublicIdAsync(Message, default));
    }

    [Fact]
    public async Task An_anonymous_caller_is_refused() =>
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => new PlatformIdentityClient(this, Logger.None).FindUserPublicIdAsync(new BusMessage(), default));

    Task<string> IRabbitRpcClient.CallAsync(string queue, string payload, CancellationToken ct)
    {
        _calls++;
        return Task.FromResult(_answer());
    }

    Task<bool> IRabbitRpcClient.HasActiveConsumerAsync(string queue, CancellationToken ct) => Task.FromResult(_listening);
}
