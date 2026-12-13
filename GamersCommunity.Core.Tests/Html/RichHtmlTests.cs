using GamersCommunity.Core.Html;

namespace GamersCommunity.Core.Tests.Html;

/// <summary>
/// User-written HTML goes through HtmlSanitizer. An upgrade must neither open an XSS hole nor strip the editor markup.
/// </summary>
public class RichHtmlTests
{
    [Theory]
    [InlineData("""<p>Hi<script>alert(1)</script></p>""", "<p>Hi</p>")]
    [InlineData("""<p onclick="alert(1)">Hi</p>""", "<p>Hi</p>")]
    [InlineData("""<a href="javascript:alert(1)">Hi</a>""", "<a>Hi</a>")]
    [InlineData("""<a href="data:text/html,x">Hi</a>""", "<a>Hi</a>")]
    [InlineData("""<p>Hi<img src="x" onerror="alert(1)"></p>""", "<p>Hi</p>")]
    [InlineData("""<p>Hi<iframe src="https://evil.example"></iframe></p>""", "<p>Hi</p>")]
    [InlineData("""<p>Hi<svg onload="alert(1)"></svg></p>""", "<p>Hi</p>")]
    [InlineData("""<p style="background-image: url(https://evil.example)">Hi</p>""", "<p>Hi</p>")]
    [InlineData("""<p style="position: fixed">Hi</p>""", "<p>Hi</p>")]
    public void Removes_dangerous_markup(string html, string expected) =>
        Assert.Equal(expected, RichHtml.SanitizeRequired(html));

    [Theory]
    [InlineData("<h2>T</h2><h3>S</h3><p><strong>a</strong><b>b</b><em>c</em><i>d</i><u>e</u><s>f</s><br></p>")]
    [InlineData("<ul><li>a</li></ul><ol><li>b</li></ol>")]
    [InlineData("""<a href="https://example.com/a?b=1" target="_blank" rel="noopener" class="x">a</a>""")]
    [InlineData("""<p style="text-align: center"><span style="color: rgba(255, 0, 0, 1)">a</span></p>""")]
    public void Keeps_the_editor_markup(string html) => Assert.Equal(html, RichHtml.SanitizeRequired(html));

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("<p> </p>")]
    [InlineData("<script>alert(1)</script>")]
    public void Empty_content_becomes_null(string? html) => Assert.Null(RichHtml.SanitizeOptional(html));

    [Fact]
    public void Extracts_plain_text()
    {
        Assert.Equal("a b", RichHtml.ToPlainText("<p>a</p>\n<p>b</p>"));
        Assert.Equal("", RichHtml.ToPlainText(null));
        Assert.True(RichHtml.IsEffectivelyEmpty("<p><br></p>"));
        Assert.False(RichHtml.IsEffectivelyEmpty("<p>a</p>"));
    }
}
