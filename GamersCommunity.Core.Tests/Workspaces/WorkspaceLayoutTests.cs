using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Workspaces;

namespace GamersCommunity.Core.Tests.Workspaces;

public sealed class WorkspaceLayoutTests
{
    private const string Layout = """{"version":2,"pages":[{"id":"a"},{"id":"b","visibility":"friends"},{"id":"c","visibility":"private"}]}""";

    [Fact]
    public void Filter_drops_the_pages_the_visitor_may_not_open() =>
        Assert.Equal(
            """{"version":2,"pages":[{"id":"a"},{"id":"b","visibility":"friends"}]}""",
            WorkspaceLayout.Filter(Layout, visibility => visibility is null or "friends"));

    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    [InlineData("{not json")]
    [InlineData("""{"pages":"none"}""")]
    [InlineData(Layout)]
    public void Filter_leaves_the_rest_as_is(string? layout) =>
        Assert.Equal(layout, WorkspaceLayout.Filter(layout, _ => true));

    [Theory]
    [InlineData(Layout, "friends", true)]
    [InlineData(Layout, "officer", false)]
    [InlineData("[]", "friends", false)]
    [InlineData("{not json", "friends", false)]
    [InlineData(null, "friends", false)]
    public void Mentions_tells_whether_a_page_has_that_visibility(string? layout, string visibility, bool expected) =>
        Assert.Equal(expected, WorkspaceLayout.Mentions(layout, visibility));

    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    [InlineData("[]", "[]")]
    [InlineData(Layout, Layout)]
    public void Normalize_keeps_a_valid_layout(string? layout, string? expected) =>
        Assert.Equal(expected, WorkspaceLayout.Normalize(layout));

    [Theory]
    [InlineData("12")]
    [InlineData("{not json")]
    public void Normalize_refuses_what_is_not_a_layout(string layout) =>
        Assert.Equal("LAYOUT_INVALID", Assert.Throws<BadRequestException>(() => WorkspaceLayout.Normalize(layout)).Code);

    [Fact]
    public void Normalize_refuses_a_layout_that_is_too_long() =>
        Assert.Equal(
            "LAYOUT_TOO_LARGE",
            Assert.Throws<BadRequestException>(() => WorkspaceLayout.Normalize(new string(' ', WorkspaceLayout.MaxLength) + "[]")).Code);
}
