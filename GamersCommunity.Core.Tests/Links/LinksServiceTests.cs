using System.Linq.Expressions;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Links;
using GamersCommunity.Core.Players;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Tests.Data;

namespace GamersCommunity.Core.Tests.Links;

public sealed class LinksServiceTests
{
    private readonly GamerDbContext _context = GamerDbContext.CreateEmpty();
    private readonly Gamer _owner;

    public LinksServiceTests() => _owner = _context.AddGamer();

    [Fact]
    public async Task New_links_are_added_at_the_end()
    {
        await CreateAsync("a");
        await CreateAsync("b");

        var links = await SendAsync<List<Dto>>(null, "List");

        Assert.Equal([("a", 0), ("b", 1)], links.Select(link => (link.Label, link.Position)));
        Assert.All(links, link => Assert.Equal(_owner.PublicId, link.OwnerPublicId));
    }

    [Fact]
    public async Task The_icon_is_only_cleared_when_sent_as_null()
    {
        var link = await CreateAsync("a");

        var renamed = await SendAsync<Dto>(_owner, "Update", """{"label":"b"}""", link.PublicId);
        Assert.Equal(("b", "discord", link.Url), (renamed.Label, renamed.Icon, renamed.Url));

        Assert.Null((await SendAsync<Dto>(_owner, "Update", """{"icon":null}""", link.PublicId)).Icon);
    }

    [Fact]
    public async Task Links_left_out_of_a_reorder_come_after_the_others()
    {
        var a = await CreateAsync("a");
        await CreateAsync("b");
        var c = await CreateAsync("c");

        // The same id sent twice must not break the reorder.
        var order = JsonSafe.Serialize(new LinkReorderRequest { PublicIds = [c.PublicId, a.PublicId, c.PublicId] });
        var links = await SendAsync<List<Dto>>(_owner, "Reorder", order);

        Assert.Equal([("c", 0), ("a", 1), ("b", 2)], links.Select(link => (link.Label, link.Position)));
    }

    [Fact]
    public async Task Nothing_changes_without_the_right_to_edit()
    {
        var link = await CreateAsync("a");
        var visitor = _context.AddGamer();

        await Assert.ThrowsAsync<ForbiddenException>(() => SendAsync<object>(visitor, "Update", """{"label":"b"}""", link.PublicId));
        await Assert.ThrowsAsync<ForbiddenException>(() => SendAsync<object>(visitor, "Delete", null, link.PublicId));
        await Assert.ThrowsAsync<UnauthorizedException>(() => SendAsync<object>(null, "Create", "{}"));
        Assert.Equal("a", Assert.Single(_context.Links).Label);

        await SendAsync<LinkDeleteResult>(_owner, "Delete", null, link.PublicId);
        Assert.Empty(_context.Links);
    }

    [Fact]
    public async Task A_page_cannot_hold_more_than_50_links()
    {
        _context.Links.AddRange(Enumerable.Range(0, 50).Select(_ => new GamerLink { IdPlayer = _owner.Id }));
        await _context.SaveChangesAsync();

        Assert.Equal("TOO_MANY_ITEMS", (await Assert.ThrowsAsync<BadRequestException>(() => CreateAsync("a"))).Code);
    }

    [Fact]
    public async Task Requests_without_data_or_target_are_refused()
    {
        Assert.Equal("DATA_MANDATORY", (await Assert.ThrowsAsync<BadRequestException>(() => SendAsync<object>(_owner, "Create"))).Code);
        Assert.Equal("ID_MANDATORY", (await Assert.ThrowsAsync<BadRequestException>(() => SendAsync<object>(_owner, "Delete"))).Code);
        await Assert.ThrowsAsync<NotFoundException>(() => SendAsync<object>(_owner, "Delete", null, Guid.NewGuid()));
    }

    private Task<Dto> CreateAsync(string label) =>
        SendAsync<Dto>(_owner, "Create", $$"""{"url":"https://example.test/{{label}}","label":"{{label}}","icon":"discord"}""");

    private async Task<T> SendAsync<T>(Gamer? caller, string action, string? data = null, Guid? publicId = null) =>
        JsonSafe.Deserialize<T>(await new Service(_context, _owner).HandleAsync(GamerDbContext.From(caller, action, data, publicId)))!;

    private sealed class Dto : LinkDto
    {
        public Guid OwnerPublicId { get; set; }
    }

    private sealed class Service(GamerDbContext context, Gamer owner) : LinksService<GamerDbContext, GamerLink, Dto>(context, "Links")
    {
        protected override Task<LinkOwner> FindOwnerAsync(BusMessage message, CancellationToken ct) =>
            Task.FromResult(new LinkOwner(owner.Id, owner.PublicId));

        protected override async Task<LinkOwner> RequireEditableOwnerAsync(BusMessage message, GamerLink? link, CancellationToken ct)
        {
            var caller = await CallerAuth.RequirePlayerAsync<Gamer>(Context, message, ct);
            return link is null || link.IdPlayer == caller.Id
                ? new LinkOwner(caller.Id, caller.PublicId)
                : throw new ForbiddenException("FORBIDDEN", "Not yours");
        }

        protected override Expression<Func<GamerLink, bool>> OwnedBy(int ownerId) => link => link.IdPlayer == ownerId;

        protected override GamerLink NewLink(int ownerId) => new() { IdPlayer = ownerId };

        protected override Dto NewDto(Guid ownerPublicId) => new() { OwnerPublicId = ownerPublicId };
    }
}
