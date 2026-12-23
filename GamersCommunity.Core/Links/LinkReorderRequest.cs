namespace GamersCommunity.Core.Links;

public sealed class LinkReorderRequest
{
    public IReadOnlyList<Guid> PublicIds { get; init; } = [];
}
