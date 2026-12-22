using GamersCommunity.Core.Outbox;
using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// Same requests as <see cref="PlatformConversationsClient"/>, sent through the outbox: they wait for a Platform that is
/// down instead of being lost, and the caller does not wait for the answer.
/// </summary>
/// <remarks>Each call saves the <c>DbContext</c> of the scope.</remarks>
public sealed class OutboxConversationsClient(IOutbox outbox) : IPlatformConversationsClient
{
    public Task EnsureManagedChannelAsync(
        string managedKey,
        string title,
        string? pictureUrl,
        Guid ownerUserPublicId,
        CancellationToken ct = default) =>
        SendAsync(ManagedChannelRequests.Ensure(managedKey, title, pictureUrl, ownerUserPublicId), ct);

    public Task AddManagedChannelMemberAsync(string managedKey, Guid userPublicId, CancellationToken ct = default) =>
        SendAsync(ManagedChannelRequests.AddMember(managedKey, userPublicId), ct);

    public Task RemoveManagedChannelMemberAsync(string managedKey, Guid userPublicId, CancellationToken ct = default) =>
        SendAsync(ManagedChannelRequests.RemoveMember(managedKey, userPublicId), ct);

    public Task DeleteManagedChannelAsync(string managedKey, CancellationToken ct = default) =>
        SendAsync(ManagedChannelRequests.Delete(managedKey), ct);

    private Task SendAsync(BusMessage request, CancellationToken ct)
    {
        outbox.Add(PlatformQueues.Default, request);
        return outbox.SaveAsync(ct);
    }
}
