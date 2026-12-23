namespace GamersCommunity.Core.Links;

/// <summary>
/// Fields of a link being created or updated; an update only changes what it was sent.
/// </summary>
public sealed class LinkRequest
{
    public string? Url { get; init; }
    public string? Label { get; init; }
    public string? Icon { get; init; }
}
