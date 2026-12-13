using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;

namespace GamersCommunity.Core.Tests.Serialization;

/// <summary>
/// Pins the exact JSON exchanged between microservices. A serializer upgrade that changes one character fails here.
/// </summary>
public class JsonSafeTests
{
    private static readonly Guid PublicId = Guid.Parse("7d1f1b1e-6c0f-4c55-9d11-0a6f0f1f2a3b");

    [Fact]
    public void Writes_camel_case_utc_dates_and_skips_nulls()
    {
        var json = JsonSafe.Serialize(new
        {
            FirstName = "Éowyn",
            URLValue = "x",
            Missing = (string?)null,
            CreationDate = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            Unspecified = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified),
            PublicId,
            Kind = BusServiceTypeEnum.INFRA,
            Rate = 1.5m,
        });

        Assert.Equal(
            """{"firstName":"Éowyn","urlValue":"x","creationDate":"2026-01-02T03:04:05Z","unspecified":"2026-01-02T03:04:05Z","publicId":"7d1f1b1e-6c0f-4c55-9d11-0a6f0f1f2a3b","kind":"""
                + (int)BusServiceTypeEnum.INFRA + ""","rate":1.5}""",
            json);
    }

    [Fact]
    public void Ignores_reference_loops()
    {
        var parent = new Node { Name = "parent" };
        parent.Child = new Node { Name = "child", Child = parent };

        Assert.Equal("""{"name":"parent","child":{"name":"child"}}""", JsonSafe.Serialize(parent));
    }

    [Fact]
    public void Round_trips_a_bus_message()
    {
        var message = JsonSafe.Deserialize<BusMessage>(JsonSafe.Serialize(new BusMessage
        {
            Type = BusServiceTypeEnum.INFRA,
            Resource = "Users",
            Action = "Update",
            Data = """{"a":"é"}""",
            Id = 3,
            PublicId = PublicId,
            Caller = new CallerIdentity { Subject = "s", Email = "e", Username = "u", Roles = ["a", "b"] },
        }));

        Assert.NotNull(message);
        Assert.Equal(BusServiceTypeEnum.INFRA, message.Type);
        Assert.Equal("Users", message.Resource);
        Assert.Equal("Update", message.Action);
        Assert.Equal("""{"a":"é"}""", message.Data);
        Assert.Equal(3, message.Id);
        Assert.Equal(PublicId, message.PublicId);
        Assert.Equal("s", message.Caller?.Subject);
        Assert.Equal("e", message.Caller?.Email);
        Assert.Equal("u", message.Caller?.Username);
        Assert.Equal(["a", "b"], message.Caller!.Roles);
    }

    [Fact]
    public void Reads_the_bus_message_the_gateway_writes_with_system_text_json()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(
            new BusMessage { Type = BusServiceTypeEnum.INFRA, Resource = "Health", Action = "Check", PublicId = PublicId },
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));

        var message = Newtonsoft.Json.JsonConvert.DeserializeObject<BusMessage>(json);

        Assert.Equal(BusServiceTypeEnum.INFRA, message?.Type);
        Assert.Equal("Health", message?.Resource);
        Assert.Equal(PublicId, message?.PublicId);
        Assert.Null(message?.Caller);
    }

    [Fact]
    public void Rpc_envelopes_keep_their_shape()
    {
        Assert.Equal("""{"ok":true,"data":"[1]"}""", JsonSafe.Serialize(new RpcEnvelope<string?>(true, "[1]", null)));
        Assert.Equal(
            """{"ok":false,"error":{"code":"C","message":"M"}}""",
            JsonSafe.Serialize(new RpcEnvelope<object>(false, null, new RpcError("C", "M"))));

        var failure = Newtonsoft.Json.JsonConvert.DeserializeObject<RpcEnvelope<string?>>(
            """{"ok":false,"error":{"code":"C","message":"M","details":"D"}}""");
        Assert.Equal(new RpcEnvelope<string?>(false, null, new RpcError("C", "M", "D")), failure);
    }

    private sealed class Node
    {
        public string Name { get; set; } = "";

        public Node? Child { get; set; }
    }
}
