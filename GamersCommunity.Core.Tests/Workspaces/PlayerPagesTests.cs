using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Workspaces;

namespace GamersCommunity.Core.Tests.Workspaces;

public sealed class PlayerPagesTests : IPlatformFriendsClient
{
    private const string Layout = """{"pages":[{"id":"open"},{"id":"public","visibility":"public"},{"id":"friends","visibility":"friends"},{"id":"private","visibility":"private"}]}""";
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Friend = Guid.NewGuid();
    private int _calls;

    [Fact]
    public async Task Each_visitor_gets_the_pages_open_to_them()
    {
        var forFriend = await PlayerPages.ForVisitorAsync(Layout, this, Friend, Owner);
        var forStranger = await PlayerPages.ForVisitorAsync(Layout, this, Guid.NewGuid(), Owner);
        var forAnonymous = await PlayerPages.ForVisitorAsync(Layout, this, null, Owner);

        Assert.Equal("""{"pages":[{"id":"open"},{"id":"public","visibility":"public"},{"id":"friends","visibility":"friends"}]}""", forFriend);
        Assert.Equal("""{"pages":[{"id":"open"},{"id":"public","visibility":"public"}]}""", forStranger);
        Assert.Equal(forStranger, forAnonymous);
        Assert.Equal(2, _calls);
    }

    [Fact]
    public async Task Platform_is_not_asked_when_no_page_is_for_friends()
    {
        await PlayerPages.ForVisitorAsync("""{"pages":[{"id":"a","visibility":"private"}]}""", this, Friend, Owner);

        Assert.Equal(0, _calls);
    }

    Task<bool> IPlatformFriendsClient.AreFriendsAsync(Guid firstUserPublicId, Guid secondUserPublicId, CancellationToken ct)
    {
        _calls++;
        return Task.FromResult(firstUserPublicId == Friend && secondUserPublicId == Owner);
    }
}
