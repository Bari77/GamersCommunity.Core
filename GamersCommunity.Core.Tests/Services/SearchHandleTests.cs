using GamersCommunity.Core.Services;

namespace GamersCommunity.Core.Tests.Services;

public sealed class SearchHandleTests
{
    [Theory]
    [InlineData(" Frodo ", "Frodo", null)]
    [InlineData("Frodo#1234", "Frodo", "1234")]
    [InlineData("a#b#12", "a#b", "12")]
    [InlineData("Frodo#", "Frodo#", null)]
    [InlineData("#1234", "#1234", null)]
    public void Split_reads_a_name_and_its_discriminator(string query, string name, string? discriminator) =>
        Assert.Equal((name, discriminator), SearchHandle.Split(query));
}
