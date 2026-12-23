using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Tests.Data;

namespace GamersCommunity.Core.Tests.Players;

public sealed class PlayerAccountsTests : IPlatformIdentityClient
{
    private readonly GamerDbContext _context = GamerDbContext.CreateEmpty();
    private Guid? _verified = Guid.NewGuid();

    [Fact]
    public async Task A_new_caller_gets_one_sheet_linked_to_the_verified_account()
    {
        var message = Message(Guid.NewGuid());

        var created = await LoadAsync(message);
        var loaded = await LoadAsync(message);

        Assert.Equal(_verified, created.PlatformUserPublicId);
        Assert.Equal(created.Id, loaded.Id);
        Assert.Single(_context.Gamers);
    }

    [Fact]
    public async Task A_sheet_opened_while_the_platform_is_away_is_linked_later_and_never_unlinked()
    {
        var message = Message(Guid.NewGuid());
        var account = _verified;

        _verified = null;
        Assert.Null((await LoadAsync(message)).PlatformUserPublicId);

        _verified = account;
        Assert.Equal(account, (await LoadAsync(message)).PlatformUserPublicId);

        _verified = null;
        Assert.Equal(account, (await LoadAsync(message)).PlatformUserPublicId);
    }

    [Fact]
    public async Task An_account_held_by_another_sheet_goes_back_to_its_owner()
    {
        var usurper = _context.AddGamer();
        usurper.PlatformUserPublicId = _verified;
        await _context.SaveChangesAsync();

        var owner = await LoadAsync(Message(Guid.NewGuid()));

        Assert.Equal(_verified, owner.PlatformUserPublicId);
        Assert.Null(usurper.PlatformUserPublicId);
    }

    [Fact]
    public async Task Public_reads_accept_anonymous_visitors_and_the_others_refuse_them()
    {
        var gamer = _context.AddGamer();
        gamer.PlatformUserPublicId = _verified;
        await _context.SaveChangesAsync();
        var known = Message(gamer.IdKeycloak!.Value);
        var anonymous = new BusMessage();

        Assert.Equal(gamer.Id, await CallerAuth.FindPlayerIdAsync<Gamer>(_context, known, default));
        Assert.Equal(_verified, await CallerAuth.FindPlatformUserPublicIdAsync<Gamer>(_context, known, default));
        Assert.Equal(gamer.Id, (await CallerAuth.RequirePlayerAsync<Gamer>(_context, known, default)).Id);

        Assert.Null(await CallerAuth.FindPlayerIdAsync<Gamer>(_context, anonymous, default));
        Assert.Null(await CallerAuth.FindPlatformUserPublicIdAsync<Gamer>(_context, anonymous, default));
        await Assert.ThrowsAsync<UnauthorizedException>(() => CallerAuth.RequirePlayerAsync<Gamer>(_context, anonymous, default));
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => CallerAuth.RequirePlayerAsync<Gamer>(_context, Message(Guid.NewGuid()), default));
    }

    public Task<Guid?> FindUserPublicIdAsync(BusMessage message, CancellationToken ct) => Task.FromResult(_verified);

    private static BusMessage Message(Guid subject) => new() { Caller = new CallerIdentity { Subject = subject.ToString() } };

    private Task<Gamer> LoadAsync(BusMessage message) =>
        PlayerAccounts.GetOrCreateAsync<Gamer>(_context, this, message, default);
}
