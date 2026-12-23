namespace GamersCommunity.Core.Links;

/// <summary>
/// A pinned link as the fronts read it. Each page adds the public id of its owner.
/// </summary>
public abstract class LinkDto
{
    public Guid PublicId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int Position { get; set; }
}
