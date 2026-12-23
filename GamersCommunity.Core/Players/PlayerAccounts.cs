using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Players;

/// <summary>
/// Opens the sheet of the caller and keeps it linked to the Platform account Platform vouches for.
/// </summary>
public static class PlayerAccounts
{
    /// <remarks>
    /// When Platform cannot vouch for the caller, the sheet is still served: an existing link is left as is and a
    /// new sheet stays unlinked until the next load.
    /// </remarks>
    public static async Task<TPlayer> GetOrCreateAsync<TPlayer>(
        DbContext context,
        IPlatformIdentityClient identities,
        BusMessage message,
        CancellationToken ct)
        where TPlayer : class, IGamePlayer, new()
    {
        Guid? idKeycloak = CallerAuth.RequireKeycloakId(message);
        var verified = await identities.FindUserPublicIdAsync(message, ct);
        var players = context.Set<TPlayer>();
        var player = await players.FirstOrDefaultAsync(p => p.IdKeycloak == idKeycloak, ct);

        if (player is not null && (verified is null || player.PlatformUserPublicId == verified))
            return player;

        var now = DateTime.UtcNow;

        // Sheets created before identities were verified may hold somebody else's account: it goes back to its owner.
        if (verified is not null)
        {
            var usurper = await players
                .FirstOrDefaultAsync(p => p.PlatformUserPublicId == verified && p.IdKeycloak != idKeycloak, ct);
            if (usurper is not null)
            {
                usurper.PlatformUserPublicId = null;
                usurper.ModificationDate = now;
            }
        }

        if (player is null)
        {
            player = new TPlayer { PublicId = Guid.NewGuid(), IdKeycloak = idKeycloak, CreationDate = now };
            players.Add(player);
        }

        player.PlatformUserPublicId = verified;
        player.ModificationDate = now;
        await context.SaveChangesAsync(ct);

        return player;
    }
}
