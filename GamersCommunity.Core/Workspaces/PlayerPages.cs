using GamersCommunity.Core.Platform;

namespace GamersCommunity.Core.Workspaces;

/// <summary>
/// Audience of the pages of a player's sheet. The codes are written in the layout by the fronts, whose
/// <c>PLAYER_PAGE_VISIBILITY_OPTIONS</c> must match.
/// </summary>
public static class PlayerPages
{
    public const string Public = "public";
    public const string Friends = "friends";
    public const string Private = "private";

    /// <summary>
    /// Layout without the pages closed to the visitor. The owner's own layout must not go through it: they see every page.
    /// </summary>
    /// <param name="layoutJson">Stored layout.</param>
    /// <param name="friendsClient">Asked only when a page is for friends.</param>
    /// <param name="visitor">Platform public id of the visitor, null when unknown.</param>
    /// <param name="owner">Platform public id of the sheet's owner.</param>
    /// <param name="ct">Cancellation token.</param>
    public static async Task<string?> ForVisitorAsync(
        string? layoutJson,
        IPlatformFriendsClient friendsClient,
        Guid? visitor,
        Guid owner,
        CancellationToken ct = default)
    {
        var friends = visitor is { } visitorId
            && WorkspaceLayout.Mentions(layoutJson, Friends)
            && await friendsClient.AreFriendsAsync(visitorId, owner, ct);

        return WorkspaceLayout.Filter(
            layoutJson,
            visibility => visibility switch
            {
                Friends => friends,
                Private => false,
                _ => true,
            });
    }
}
