using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Hosting;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;
using GamersCommunity.Core.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog;

namespace GamersCommunity.Core.Tests.Hosting;

public class ConsumerHostTests
{
    private static readonly BusMessage Message = new()
    {
        Type = BusServiceTypeEnum.DATA,
        Resource = "Contexts",
        Action = "Get",
    };

    [Fact]
    public async Task Each_message_gets_its_own_db_context()
    {
        var seen = new List<GadgetDbContext>();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Database"] = "Server=unused" })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton(seen);
        services.AddGamersCommunityConsumerCore<GadgetDbContext, NoConsumer>(configuration);
        services.AddScoped<IBusService, ContextRecorder>();
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        // The worker resolves its consumer, hence the router, in one scope for the life of the process.
        await using var workerScope = provider.CreateAsyncScope();
        var router = workerScope.ServiceProvider.GetRequiredService<BusRouter>();

        await router.RouteAsync(Message);
        await router.RouteAsync(Message);

        Assert.Equal(2, seen.Distinct().Count());
        Assert.All(seen, context => Assert.Throws<ObjectDisposedException>(() => context.ChangeTracker));
    }

    private sealed class ContextRecorder(GadgetDbContext context, List<GadgetDbContext> seen) : IBusService
    {
        public BusServiceTypeEnum Type => BusServiceTypeEnum.DATA;

        public string Resource => "Contexts";

        public Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
        {
            Assert.Equal(EntityState.Detached, context.Entry(new Gadget()).State);
            seen.Add(context);
            return Task.FromResult("null");
        }
    }

    private sealed class NoConsumer(IOptions<RabbitMQSettings> options, BusRouter router, ILogger logger)
        : BasicServiceConsumer(options, router, logger);
}
