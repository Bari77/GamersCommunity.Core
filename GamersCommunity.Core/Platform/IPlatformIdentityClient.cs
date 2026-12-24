using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Platform;

public interface IPlatformIdentityClient
{
    /// <summary>
    /// Platform public id of the authenticated caller, or null when Platform has no such account or does not answer.
    /// </summary>
    Task<Guid?> FindUserPublicIdAsync(BusMessage message, CancellationToken ct = default);

    /// <summary>
    /// Refuses this account from now on. Its last access token outlives it by a few minutes, during which an open
    /// tab could otherwise create a new player sheet.
    /// </summary>
    void Forget(Guid accountId)
    {
    }
}
