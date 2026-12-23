using GamersCommunity.Core.Serialization;

namespace GamersCommunity.Core.Tests.Serialization;

public sealed class RequestPayloadTests
{
    [Fact]
    public void Sent_fields_include_the_ones_sent_as_null()
    {
        var sent = RequestPayload.SentFields("""{"label":null,"url":"x"}""");

        Assert.Contains("Label", sent);
        Assert.Contains("Url", sent);
        Assert.DoesNotContain("Icon", sent);
        Assert.Empty(RequestPayload.SentFields("[]"));
    }
}
