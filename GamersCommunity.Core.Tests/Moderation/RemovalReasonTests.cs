using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Moderation;

namespace GamersCommunity.Core.Tests.Moderation;

public class RemovalReasonTests
{
    [Fact]
    public void A_removal_names_a_known_rule_and_explains_itself()
    {
        Assert.Equal(new RemovalReason("spam", "Same ad ten times."), RemovalReason.Require(" Spam ", " Same ad ten times. "));

        Assert.Equal("RULE_MANDATORY", CodeOf(null, "Same ad ten times."));
        Assert.Equal("RULE_MANDATORY", CodeOf("rude", "Same ad ten times."));
        Assert.Equal("REASON_MANDATORY", CodeOf("spam", " "));
        Assert.Equal("REASON_MANDATORY", CodeOf("spam", new string('a', RemovalReason.MaxExplanationLength + 1)));
    }

    [Fact]
    public void An_excerpt_is_plain_text_and_short()
    {
        Assert.Equal("Join us & <play>", GameContentRemovedEvent.ExcerptOf("<p>Join us &amp;</p>\n<b>&lt;play&gt;</b>", isHtml: true));
        Assert.Equal("a <b> c", GameContentRemovedEvent.ExcerptOf("a <b> c"));

        var cut = GameContentRemovedEvent.ExcerptOf(new string('a', 900));
        Assert.Equal(GameContentRemovedEvent.MaxExcerptLength, cut.Length);
        Assert.EndsWith("…", cut, StringComparison.Ordinal);
    }

    private static string CodeOf(string? rule, string explanation) =>
        Assert.Throws<BadRequestException>(() => RemovalReason.Require(rule, explanation)).Code;
}
