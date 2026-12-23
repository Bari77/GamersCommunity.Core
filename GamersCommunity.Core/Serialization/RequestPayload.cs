using System.Text.Json;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Serialization;

/// <summary>
/// Helpers to read the payload of a request.
/// </summary>
public static class RequestPayload
{
    /// <summary>
    /// Payload of the message, refused when there is none.
    /// </summary>
    public static T Require<T>(BusMessage message) =>
        string.IsNullOrWhiteSpace(message.Data)
            ? throw new BadRequestException("DATA_MANDATORY", "Data mandatory")
            : ConsumerParamParser.ToObject<T>(message.Data);

    /// <summary>
    /// Property names the payload actually carries. A deserialized request cannot tell a
    /// field the caller left out from one sent as null, yet the two mean opposite things:
    /// keep the stored value, or clear the column.
    /// </summary>
    public static HashSet<string> SentFields(string data)
    {
        using var document = JsonDocument.Parse(data);
        if (document.RootElement.ValueKind is not JsonValueKind.Object)
            return [];

        return new HashSet<string>(
            document.RootElement.EnumerateObject().Select(property => property.Name),
            StringComparer.OrdinalIgnoreCase);
    }
}
