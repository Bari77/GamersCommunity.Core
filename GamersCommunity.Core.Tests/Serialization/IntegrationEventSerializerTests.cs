using System.Text.Json;
using GamersCommunity.Core.Events;

namespace GamersCommunity.Core.Tests.Serialization;

public class IntegrationEventSerializerTests
{
    [Fact]
    public void Round_trips_a_user_identity_event()
    {
        var sent = new UserIdentityChangedEvent
        {
            UserPublicId = Guid.NewGuid(),
            Nickname = "Éowyn",
            Discriminator = "0042",
            AvatarUrl = "https://cdn.example/a.png",
        };

        // The publisher serializes through (object): derived properties must still be written.
        var json = IntegrationEventSerializer.Serialize((object)sent);

        Assert.Equal(sent, IntegrationEventSerializer.Deserialize<UserIdentityChangedEvent>(json));
        Assert.Equal("user.identity.changed", IntegrationEventSerializer.ReadType(json));
        using var document = JsonDocument.Parse(json);
        Assert.Equal(
            ["avatarUrl", "discriminator", "eventId", "nickname", "occurredAt", "type", "userPublicId"],
            document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("""{"type":12}""")]
    public void Unreadable_type_is_null(string json) => Assert.Null(IntegrationEventSerializer.ReadType(json));

    [Fact]
    public void Queue_names_are_stable()
    {
        Assert.Equal("platform_events_wow", IntegrationQueues.ForMicroservice(IntegrationExchanges.PlatformEvents, "wow"));
        Assert.Equal("gateway_realtime_queue", Realtime.RealtimeQueues.Gateway);
        Assert.Equal("platform_queue", Core.Platform.PlatformQueues.Default);
    }
}
