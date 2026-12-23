using System.Linq.Expressions;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Links;

/// <summary>
/// The links pinned on a page: a label, an address and the social network whose icon fronts the card.
/// Anyone may read them; the game says whose they are and who may change them.
/// </summary>
/// <typeparam name="TContext">Database of the game.</typeparam>
/// <typeparam name="TLink">Table of the links.</typeparam>
/// <typeparam name="TDto">Link as the front reads it.</typeparam>
/// <param name="context">Database context.</param>
/// <param name="table">Resource name on the bus.</param>
public abstract class LinksService<TContext, TLink, TDto>(TContext context, string table)
    : GenericDataService<TContext, TLink>(context, table)
    where TContext : DbContext
    where TLink : class, ILink, new()
    where TDto : LinkDto
{
    private const int MaxLinksPerOwner = 50;

    public override async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        switch (message.Action?.ToUpperInvariant())
        {
            case "LIST":
                return JsonSafe.Serialize(await ListAsync(message, ct));

            case "CREATE":
                return JsonSafe.Serialize(await CreateAsync(message, ct));

            case "UPDATE":
                return JsonSafe.Serialize(await UpdateAsync(message, ct));

            case "REORDER":
                return JsonSafe.Serialize(await ReorderAsync(message, ct));

            case "DELETE":
                return JsonSafe.Serialize(await DeleteAsync(message, ct));
        }

        return await base.HandleAsync(message, ct);
    }

    /// <summary>
    /// Owner whose links the message asks to read.
    /// </summary>
    protected abstract Task<LinkOwner> FindOwnerAsync(BusMessage message, CancellationToken ct);

    /// <summary>
    /// Owner whose links the message changes, once the caller is known to have the right to: the owner of
    /// <paramref name="link"/>, or the one the message is about when it is null. Throws otherwise.
    /// </summary>
    protected abstract Task<LinkOwner> RequireEditableOwnerAsync(BusMessage message, TLink? link, CancellationToken ct);

    protected abstract Expression<Func<TLink, bool>> OwnedBy(int ownerId);

    /// <summary>
    /// A new link holding nothing but its owner.
    /// </summary>
    protected abstract TLink NewLink(int ownerId);

    /// <summary>
    /// An answer holding nothing but the owner.
    /// </summary>
    protected abstract TDto NewDto(Guid ownerPublicId);

    private async Task<List<TDto>> ListAsync(BusMessage message, CancellationToken ct)
    {
        var owner = await FindOwnerAsync(message, ct);
        var links = await Context.Set<TLink>().AsNoTracking().Where(OwnedBy(owner.Id)).ToListAsync(ct);
        return Sorted(links, owner);
    }

    private async Task<TDto> CreateAsync(BusMessage message, CancellationToken ct)
    {
        var request = RequestPayload.Require<LinkRequest>(message);
        var owner = await RequireEditableOwnerAsync(message, null, ct);

        var positions = await Context.Set<TLink>().Where(OwnedBy(owner.Id)).Select(link => link.Position).ToListAsync(ct);
        if (positions.Count >= MaxLinksPerOwner)
            throw new BadRequestException("TOO_MANY_ITEMS", "The maximum number of links is reached");

        var link = NewLink(owner.Id);
        link.PublicId = Guid.NewGuid();
        link.Url = LinkFields.RequireUrl(request.Url);
        link.Label = LinkFields.RequireLabel(request.Label);
        link.Icon = LinkFields.NormalizeIcon(request.Icon);
        link.Position = positions.Count == 0 ? 0 : positions.Max() + 1;
        link.CreationDate = DateTime.UtcNow;
        link.ModificationDate = link.CreationDate;

        Context.Add(link);
        await Context.SaveChangesAsync(ct);

        return ToDto(link, owner);
    }

    private async Task<TDto> UpdateAsync(BusMessage message, CancellationToken ct)
    {
        var request = RequestPayload.Require<LinkRequest>(message);
        var (link, owner) = await RequireEditableAsync(message, ct);

        if (request.Url is not null)
            link.Url = LinkFields.RequireUrl(request.Url);
        if (request.Label is not null)
            link.Label = LinkFields.RequireLabel(request.Label);
        // Sending the icon as null is how the owner falls back to the generic glyph.
        if (RequestPayload.SentFields(message.Data!).Contains(nameof(LinkRequest.Icon)))
            link.Icon = LinkFields.NormalizeIcon(request.Icon);

        link.ModificationDate = DateTime.UtcNow;
        await Context.SaveChangesAsync(ct);

        return ToDto(link, owner);
    }

    /// <summary>
    /// Renumbers the links from the order sent. Links left out come after the listed ones, so a stale
    /// client cannot silently shuffle what it did not know about.
    /// </summary>
    private async Task<List<TDto>> ReorderAsync(BusMessage message, CancellationToken ct)
    {
        var order = RequestPayload.Require<LinkReorderRequest>(message).PublicIds.Distinct().ToList();
        var owner = await RequireEditableOwnerAsync(message, null, ct);

        var links = await Context.Set<TLink>().Where(OwnedBy(owner.Id)).ToListAsync(ct);
        foreach (var link in links)
        {
            var rank = order.IndexOf(link.PublicId);
            link.Position = rank >= 0 ? rank : order.Count;
            link.ModificationDate = DateTime.UtcNow;
        }

        await Context.SaveChangesAsync(ct);

        return Sorted(links, owner);
    }

    private async Task<LinkDeleteResult> DeleteAsync(BusMessage message, CancellationToken ct)
    {
        var (link, _) = await RequireEditableAsync(message, ct);

        Context.Remove(link);
        await Context.SaveChangesAsync(ct);

        return new LinkDeleteResult { PublicId = link.PublicId };
    }

    private async Task<(TLink Link, LinkOwner Owner)> RequireEditableAsync(BusMessage message, CancellationToken ct)
    {
        if (message.PublicId is not Guid publicId)
            throw new BadRequestException("ID_MANDATORY", "Id mandatory");

        var link = await Context.Set<TLink>().FirstOrDefaultAsync(l => l.PublicId == publicId, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Link not found");

        return (link, await RequireEditableOwnerAsync(message, link, ct));
    }

    private List<TDto> Sorted(List<TLink> links, LinkOwner owner) =>
        [.. links.OrderBy(link => link.Position).ThenBy(link => link.CreationDate).Select(link => ToDto(link, owner))];

    private TDto ToDto(TLink link, LinkOwner owner)
    {
        var dto = NewDto(owner.PublicId);
        dto.PublicId = link.PublicId;
        dto.Url = link.Url;
        dto.Label = link.Label;
        dto.Icon = link.Icon;
        dto.Position = link.Position;
        return dto;
    }
}
