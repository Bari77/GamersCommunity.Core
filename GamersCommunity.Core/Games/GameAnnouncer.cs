using GamersCommunity.Core.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;

namespace GamersCommunity.Core.Games;

/// <summary>
/// Announces the game at startup, whenever a Gateway or Platform asks for it, and at a slow regular interval as a
/// safety net.
/// </summary>
public sealed class GameAnnouncer(
    GameManifest manifest,
    IIntegrationEventPublisher publisher,
    GameDiscoveryRequests requests,
    IOptions<GameRegistrationSettings> settings,
    ILogger logger) : BackgroundService
{
    // Retry pace while the broker is unreachable, so that the first announcement is not delayed by a whole interval.
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var failing = false;
        try
        {
            while (!stoppingToken.IsCancellationRequested)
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
                    // Logged once per outage: the next attempt comes soon anyway.
                    if (!failing)
                        logger.Warning(ex, "Could not announce game '{Game}'; retrying.", manifest.Slug);
                    failing = true;
                }

                var interval = settings.Value.Interval;
                await requests.WaitAsync(failing && RetryDelay < interval ? RetryDelay : interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is stopping.
        }
    }
}
