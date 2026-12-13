using GamersCommunity.Core.Enums;

namespace GamersCommunity.Core.Games;

/// <summary>
/// Resource of a game reachable through the Gateway.
/// </summary>
public sealed record GameResourceManifest
{
    public string Name { get; init; } = string.Empty;

    public BusServiceTypeEnum Type { get; init; } = BusServiceTypeEnum.DATA;

    /// <summary>
    /// Actions open to anonymous visitors.
    /// </summary>
    public IReadOnlyList<string> Public { get; init; } = [];

    /// <summary>
    /// Actions that require a signed-in user.
    /// </summary>
    public IReadOnlyList<string> Private { get; init; } = [];
}
