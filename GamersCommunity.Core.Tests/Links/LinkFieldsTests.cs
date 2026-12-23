using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Links;

namespace GamersCommunity.Core.Tests.Links;

public sealed class LinkFieldsTests
{
    [Fact]
    public void Valid_fields_are_trimmed()
    {
        Assert.Equal("https://example.test/a", LinkFields.RequireUrl(" https://example.test/a "));
        Assert.Equal("Site", LinkFields.RequireLabel(" Site "));
        Assert.Equal("twitch", LinkFields.NormalizeIcon(" Twitch "));
        Assert.Null(LinkFields.NormalizeIcon(" "));
    }

    [Theory]
    [InlineData(null, "URL_MANDATORY")]
    [InlineData("/relative", "URL_INVALID")]
    [InlineData("javascript:alert(1)", "URL_INVALID")]
    public void An_unusable_address_is_refused(string? url, string code) =>
        Assert.Equal(code, Assert.Throws<BadRequestException>(() => LinkFields.RequireUrl(url)).Code);

    [Fact]
    public void Limits_are_inclusive()
    {
        var url = "https://example.test/".PadRight(LinkFields.MaxUrlLength, 'a');
        Assert.Equal(url, LinkFields.RequireUrl(url));
        Assert.Equal("URL_TOO_LONG", Assert.Throws<BadRequestException>(() => LinkFields.RequireUrl(url + "a")).Code);

        var label = new string('a', LinkFields.MaxLabelLength);
        Assert.Equal(label, LinkFields.RequireLabel(label));
        Assert.Equal("LABEL_TOO_LONG", Assert.Throws<BadRequestException>(() => LinkFields.RequireLabel(label + "a")).Code);
        Assert.Equal("LABEL_MANDATORY", Assert.Throws<BadRequestException>(() => LinkFields.RequireLabel(" ")).Code);

        var icon = new string('a', LinkFields.MaxIconLength);
        Assert.Equal(icon, LinkFields.NormalizeIcon(icon));
        Assert.Equal("ICON_INVALID", Assert.Throws<BadRequestException>(() => LinkFields.NormalizeIcon(icon + "a")).Code);
    }
}
