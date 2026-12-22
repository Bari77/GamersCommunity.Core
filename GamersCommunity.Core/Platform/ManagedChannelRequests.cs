using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// Messages that keep a managed Whispers channel in sync, whichever way they are sent.
/// </summary>
internal static class ManagedChannelRequests
{
    public static BusMessage Ensure(string managedKey, string title, string? pictureUrl, Guid ownerUserPublicId) =>
        Create("ENSURE_GUILD", new
        {
            ManagedKey = managedKey,
            Title = title,
            PictureUrl = pictureUrl,
            OwnerUserPublicId = ownerUserPublicId,
        });

    public static BusMessage AddMember(string managedKey, Guid userPublicId) =>
        Create("ADD_GUILD_MEMBER", new { ManagedKey = managedKey, UserPublicId = userPublicId });

    public static BusMessage RemoveMember(string managedKey, Guid userPublicId) =>
        Create("REMOVE_GUILD_MEMBER", new { ManagedKey = managedKey, UserPublicId = userPublicId });

    public static BusMessage Delete(string managedKey) => Create("DELETE_GUILD", new { ManagedKey = managedKey });

    private static BusMessage Create(string action, object data) => new()
    {
        Type = BusServiceTypeEnum.DATA,
        Resource = "Conversations",
        Action = action,
        Data = JsonSafe.Serialize(data),
    };
}
