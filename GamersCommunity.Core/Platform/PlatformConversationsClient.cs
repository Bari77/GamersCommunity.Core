using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Serilog;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// Asks Platform to keep a managed Whispers channel in sync with a game roster.
/// </summary>
public sealed class PlatformConversationsClient(IRabbitRpcClient rpc, ILogger logger)
    : IPlatformConversationsClient
{
    public Task EnsureManagedChannelAsync(
        string managedKey,
        string title,
        string? pictureUrl,
        Guid ownerUserPublicId,
        CancellationToken ct = default) =>
        CallVoidAsync(ManagedChannelRequests.Ensure(managedKey, title, pictureUrl, ownerUserPublicId), ct);

    public Task AddManagedChannelMemberAsync(string managedKey, Guid userPublicId, CancellationToken ct = default) =>
        CallVoidAsync(ManagedChannelRequests.AddMember(managedKey, userPublicId), ct);

    public Task RemoveManagedChannelMemberAsync(string managedKey, Guid userPublicId, CancellationToken ct = default) =>
        CallVoidAsync(ManagedChannelRequests.RemoveMember(managedKey, userPublicId), ct);

    public Task DeleteManagedChannelAsync(string managedKey, CancellationToken ct = default) =>
        CallVoidAsync(ManagedChannelRequests.Delete(managedKey), ct);

    private async Task CallVoidAsync(BusMessage request, CancellationToken ct)
    {
        try
        {
            await rpc.CallAsync(PlatformQueues.Default, JsonSafe.Serialize(request), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Error(ex, "Platform did not apply managed Whispers action {Action}.", request.Action);
            throw;
        }
    }
}
