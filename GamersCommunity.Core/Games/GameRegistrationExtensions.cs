using System.Text.Json;
using System.Text.Json.Serialization;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Hosting;
using GamersCommunity.Core.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GamersCommunity.Core.Games;

/// <summary>
/// Registration of a game microservice on the platform.
/// </summary>
public static class GameRegistrationExtensions
{
    private static readonly JsonSerializerOptions ManifestOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// Announces the game described by <c>game.json</c> to the Platform and the Gateway, and registers
    /// <see cref="IGameNotifier"/> for the notification kinds it declares.
    /// </summary>
    /// <param name="services">Service collection of the game's consumer.</param>
    /// <param name="configuration">Configuration holding the <c>GameRegistration</c> section.</param>
    /// <param name="manifestPath">Manifest file; <c>game.json</c> next to the executable by default.</param>
    /// <exception cref="InvalidOperationException">The manifest is missing or breaks a rule.</exception>
    public static IServiceCollection AddGameRegistration(
        this IServiceCollection services,
        IConfiguration configuration,
        string? manifestPath = null)
    {
        var section = configuration.GetSection(GameRegistrationSettings.SectionName);
        var settings = section.Get<GameRegistrationSettings>() ?? new GameRegistrationSettings();
        if (!settings.Enabled)
        {
            services.TryAddSingleton<IGameNotifier, NullGameNotifier>();
            return services;
        }

        var path = manifestPath ?? Path.Combine(AppContext.BaseDirectory, "game.json");
        var manifest = LoadManifest(path, settings.FrontUrl) with { Version = ServiceVersion.Current };
        services.AddOptions<GameRegistrationSettings>().Bind(section);
        services.TryAddSingleton<IIntegrationEventPublisher, RabbitIntegrationEventPublisher>();
        services.AddSingleton(manifest);
        // Scoped: with an outbox, it writes in the DbContext of the message being handled.
        services.TryAddScoped<IGameNotifier, GameNotifier>();
        services.AddGameDiscoveryResponder(manifest.Id);
        services.AddHostedService<GameAnnouncer>();
        return services;
    }

    /// <summary>
    /// Reads and checks a manifest file. Public so that each game can test its own.
    /// </summary>
    public static GameManifest LoadManifest(string path, string frontUrl)
    {
        if (!File.Exists(path))
            throw new InvalidOperationException($"Game manifest '{path}' is missing.");

        GameManifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<GameManifest>(File.ReadAllText(path), ManifestOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Game manifest '{path}' is not readable: {ex.Message}", ex);
        }

        manifest = (manifest ?? new GameManifest()) with
        {
            Front = (manifest?.Front ?? new GameFrontManifest()) with { Url = frontUrl.TrimEnd('/') },
        };

        var errors = GameManifestValidator.Validate(manifest);
        return errors.Count == 0
            ? manifest
            : throw new InvalidOperationException($"Invalid game manifest '{path}': {string.Join(" ", errors)}");
    }
}
