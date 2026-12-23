using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using Microsoft.EntityFrameworkCore;

namespace GamersCommunity.Core.Players;

/// <summary>
/// Finds the player sheet of whoever sent the message.
/// </summary>
public static class CallerAuth
{
    public static async Task<TPlayer> RequirePlayerAsync<TPlayer>(DbContext context, BusMessage message, CancellationToken ct)
        where TPlayer : class, IGamePlayer
    {
        Guid? idKeycloak = RequireKeycloakId(message);
        return await context.Set<TPlayer>().FirstOrDefaultAsync(p => p.IdKeycloak == idKeycloak, ct)
            ?? throw new UnauthorizedException("UNAUTHORIZED", "Player sheet not initialized");
    }

    /// <summary>
    /// Player id of the caller when they have a sheet, null for anonymous visitors. Used by the
    /// public reads, which must not fail just because nobody is logged in.
    /// </summary>
    public static async Task<int?> FindPlayerIdAsync<TPlayer>(DbContext context, BusMessage message, CancellationToken ct)
        where TPlayer : class, IGamePlayer =>
        FindKeycloakId(message) is { } idKeycloak
            ? await context.Set<TPlayer>().AsNoTracking()
                .Where(p => p.IdKeycloak == idKeycloak)
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync(ct)
            : null;

    /// <summary>
    /// Platform identity of the caller when they have a sheet, null otherwise. Lets a public read
    /// compare a visitor with the owner of the sheet, or with their friends.
    /// </summary>
    public static async Task<Guid?> FindPlatformUserPublicIdAsync<TPlayer>(DbContext context, BusMessage message, CancellationToken ct)
        where TPlayer : class, IGamePlayer =>
        FindKeycloakId(message) is { } idKeycloak
            ? await context.Set<TPlayer>().AsNoTracking()
                .Where(p => p.IdKeycloak == idKeycloak)
                .Select(p => p.PlatformUserPublicId)
                .FirstOrDefaultAsync(ct)
            : null;

    public static Guid RequireKeycloakId(BusMessage message) =>
        FindKeycloakId(message) ?? throw new UnauthorizedException("UNAUTHORIZED", "Authenticated caller required");

    public static Guid? FindKeycloakId(BusMessage message) =>
        Guid.TryParse(message.Caller?.Subject, out var idKeycloak) ? idKeycloak : null;
}
