using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Tests.Support;
using Microsoft.Extensions.Options;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Rabbit;

public sealed class GameDiscoveryTests
{
    [RabbitFact]
    public async Task A_subscriber_that_just_bound_its_queue_wakes_the_games()
    {
        var requests = new GameDiscoveryRequests();
        var broker = Options.Create(RabbitFactAttribute.Broker);
        using var game = new GameDiscoverySubscriber(broker, requests, $"coretests{Guid.NewGuid():N}", Logger.None);
        await using var publisher = new RabbitIntegrationEventPublisher(broker, Logger.None);
        using var gateway = new RequestingSubscriber(publisher);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        await game.StartAsync(default);
        try
        {
            // The game's queue must exist before the request is sent: wait for its binding.
            await Task.Delay(TimeSpan.FromSeconds(1), timeout.Token);
            await gateway.StartAsync(default);

            var woken = requests.WaitAsync(TimeSpan.FromHours(1), timeout.Token);
            await woken;

            Assert.True(woken.IsCompletedSuccessfully);
        }
        finally
        {
            await gateway.StopAsync(default);
            await game.StopAsync(default);
        }
    }

    private sealed class RequestingSubscriber(IIntegrationEventPublisher publisher)
        : IntegrationEventSubscriber(Options.Create(RabbitFactAttribute.Broker), Logger.None)
    {
        protected override string Exchange => IntegrationExchanges.GameAnnouncements;

        protected override string Queue => IntegrationQueues.ForMicroservice(IntegrationExchanges.GameAnnouncements, "coretests");

        protected override bool Transient => true;

        protected override Task HandleAsync(string type, string json, CancellationToken ct) => Task.CompletedTask;

        protected override Task OnSubscribedAsync(CancellationToken ct) => publisher.RequestGameDiscoveryAsync(ct);
    }
}
