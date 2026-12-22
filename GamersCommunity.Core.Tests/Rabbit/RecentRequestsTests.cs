using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Tests.Rabbit;

public sealed class RecentRequestsTests : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UnixEpoch;

    [Fact]
    public void A_request_is_taken_once_until_it_is_forgotten()
    {
        var recent = new RecentRequests(this);

        Assert.True(recent.TryTake("a"));
        Assert.True(recent.TryTake("b"));
        Assert.False(recent.TryTake("a"));

        _now += TimeSpan.FromMinutes(11);
        Assert.True(recent.TryTake("a"));
    }

    [Fact]
    public void A_request_without_an_id_is_always_new()
    {
        var recent = new RecentRequests(this);

        Assert.True(recent.TryTake(null));
        Assert.True(recent.TryTake(null));
    }

    public override DateTimeOffset GetUtcNow() => _now;
}
