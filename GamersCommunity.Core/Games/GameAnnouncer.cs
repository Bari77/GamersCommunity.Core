using GamersCommunity.Core.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;

namespace GamersCommunity.Core.Games;

/// <summary>
/// Announces the game at startup, then at a regular interval so that a restarted Gateway or Platform finds
/// it again without any stored configuration.
/// </summary>
public sealed class GameAnnouncer(
    GameManifest manifest,
    IIntegrationEventPublisher publisher,
    IOptions<GameRegistrationSettings> settings,
    ILogger logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var failing = false;
        using var timer = new PeriodicTimer(settings.Value.Interval);
        try
        {
            do
            {
                try
                {
                    await publisher.PublishAsync(
                        IntegrationExchanges.GameAnnouncements,
                        new GameAnnouncedEvent { Game = manifest },
                        stoppingToken);
                    failing = false;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Logged once per outage: the next tick retries anyway.
                    if (!failing)
                        logger.Warning(ex, "Could not announce game '{Game}'; retrying.", manifest.Slug);
                    failing = true;
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is stopping.
        }
    }
}
