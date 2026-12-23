using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Tests.Data;

namespace GamersCommunity.Core.Tests.Players;

public sealed class PlayerMediaServiceTests
{
    private readonly GamerDbContext _context = GamerDbContext.CreateEmpty();
    private readonly Gamer _owner;
    private readonly Gamer _visitor;

    public PlayerMediaServiceTests()
    {
        _owner = _context.AddGamer();
        _visitor = _context.AddGamer();
    }

    [Fact]
    public async Task Visitors_only_see_the_shared_entries()
    {
        await CreateAsync(share: true);
        await CreateAsync(share: false);

        Assert.Equal(2, (await ListAsync(_owner)).Count);
        Assert.True(Assert.Single(await ListAsync(_visitor)).Share);
        Assert.Single(await ListAsync(null));
    }

    [Fact]
    public async Task An_update_only_changes_what_it_was_sent()
    {
        var media = await CreateAsync(share: true);

        var updated = await SendAsync<PlayerMediaDto>(_owner, "Update", """{"caption":" new "}""", media.PublicId);

        Assert.Equal("new", updated.Caption);
        Assert.Equal(media.Url, updated.Url);
        Assert.True(updated.Share);
        Assert.Equal(_owner.PublicId, updated.PlayerPublicId);
    }

    [Fact]
    public async Task Only_the_owner_changes_an_entry()
    {
        var media = await CreateAsync(share: true);

        await Assert.ThrowsAsync<ForbiddenException>(() => SendAsync<object>(_visitor, "Update", "{}", media.PublicId));
        await Assert.ThrowsAsync<ForbiddenException>(() => SendAsync<object>(_visitor, "Delete", null, media.PublicId));
        await Assert.ThrowsAsync<UnauthorizedException>(() => SendAsync<object>(null, "Delete", null, media.PublicId));

        await SendAsync<PlayerMediaDeleteResult>(_owner, "Delete", null, media.PublicId);
        Assert.Empty(_context.Pictures);
    }

    [Fact]
    public async Task A_player_cannot_store_more_than_200_entries()
    {
        _context.Pictures.AddRange(Enumerable.Range(0, 200).Select(_ => new GamerPicture { IdPlayer = _owner.Id }));
        await _context.SaveChangesAsync();

        var error = await Assert.ThrowsAsync<BadRequestException>(() => CreateAsync(share: true));

        Assert.Equal("TOO_MANY_ITEMS", error.Code);
    }

    private Task<PlayerMediaDto> CreateAsync(bool share) => SendAsync<PlayerMediaDto>(
        _owner,
        "Create",
        JsonSafe.Serialize(new PlayerMediaCreateRequest { Url = "https://example.test/a.png", Share = share }));

    private Task<List<PlayerMediaDto>> ListAsync(Gamer? caller) => SendAsync<List<PlayerMediaDto>>(
        caller,
        "List",
        JsonSafe.Serialize(new PlayerMediaListRequest { PlayerPublicId = _owner.PublicId }));

    private async Task<T> SendAsync<T>(Gamer? caller, string action, string? data, Guid? publicId = null) =>
        JsonSafe.Deserialize<T>(await new Service(_context).HandleAsync(GamerDbContext.From(caller, action, data, publicId)))!;

    private sealed class Service(GamerDbContext context)
        : PlayerMediaService<GamerDbContext, Gamer, GamerPicture>(context, "Pictures");
}
