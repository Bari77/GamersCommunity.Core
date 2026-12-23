using Xunit;

namespace GamersCommunity.Core.Tests;

/// <summary>
/// The platform only knows what <c>game.json</c> says: it must match the code it describes.
/// </summary>
/// <param name="frontProject">Folder of the front, at the root of the repository.</param>
/// <param name="routes">File exposing the routes, from the root of the front.</param>
public abstract class GameManifestTests(string frontProject, string routes)
{
    /// <summary>Id the microservice gives itself.</summary>
    protected abstract string MicroserviceId { get; }

    /// <summary>Queue the microservice really listens on.</summary>
    protected abstract string Queue { get; }

    [Fact]
    public void Announces_the_identity_the_microservice_uses()
    {
        var game = GameManifestFile.Load();

        Assert.Equal(MicroserviceId, game.Id);
        Assert.Equal(Queue, game.Queue);
    }

    [Fact]
    public void Announces_what_the_front_really_exposes()
    {
        var front = GameManifestFile.Load().Front;
        var root = FrontDirectory();
        var federation = File.ReadAllText(Path.Combine(root, "federation.config.mjs"));

        Assert.Contains($"name: \"{front.Remote}\"", federation, StringComparison.Ordinal);
        Assert.Contains($"\"{front.Module}\": \"./{routes}\"", federation, StringComparison.Ordinal);
        Assert.Contains($"export const {front.Export}: Routes", File.ReadAllText(Path.Combine(root, routes)), StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(root, "public", front.Logo)), $"public/{front.Logo} is missing.");
    }

    protected string FrontDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, frontProject)))
            directory = directory.Parent;

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException(frontProject), frontProject);
    }
}
