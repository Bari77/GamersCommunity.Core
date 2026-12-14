using GamersCommunity.Core.Hosting;

namespace GamersCommunity.Core.Tests.Hosting;

public class ServiceVersionTests
{
    [Fact]
    public void Takes_the_version_the_image_was_built_with() =>
        Assert.Equal("0.1.3", ServiceVersion.Resolve(" 0.1.3 ", typeof(ServiceVersionTests).Assembly));

    [Fact]
    public void Falls_back_on_the_assembly_version_without_its_revision()
    {
        var version = ServiceVersion.Resolve(null, typeof(ServiceVersion).Assembly);

        Assert.False(string.IsNullOrWhiteSpace(version));
        Assert.DoesNotContain("+", version, StringComparison.Ordinal);
    }

    [Fact]
    public void Is_unknown_without_any_source() =>
        Assert.Null(ServiceVersion.Resolve("", null));
}
