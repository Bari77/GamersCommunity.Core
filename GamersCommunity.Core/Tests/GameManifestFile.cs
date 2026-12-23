using GamersCommunity.Core.Games;

namespace GamersCommunity.Core.Tests;

/// <summary>
/// <c>game.json</c>: what the game announces to the platform, hence what the Gateway and the fronts may call.
/// </summary>
public static class GameManifestFile
{
    public static GameManifest Load() =>
        GameRegistrationExtensions.LoadManifest(Path.Combine(AppContext.BaseDirectory, "game.json"), "http://localhost");
}
