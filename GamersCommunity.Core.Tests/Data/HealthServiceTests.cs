using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;

namespace GamersCommunity.Core.Tests.Data;

public class HealthServiceTests
{
    [Fact]
    public async Task Reports_the_status_codes_the_gateway_reads()
    {
        await using var context = new GadgetDataset().CreateFakeContext();

        // 2 is HealthStatus.Healthy on the wire.
        Assert.Equal("""{"status":2,"db":2}""", await new HealthService<GadgetDbContext>(context).HandleAsync(new BusMessage { Action = "Check" }));
    }

    [Fact]
    public async Task Reports_an_unusable_database_as_unhealthy()
    {
        var context = new GadgetDataset().CreateFakeContext();
        await context.DisposeAsync();

        Assert.Equal("""{"status":0,"db":0}""", await new HealthService<GadgetDbContext>(context).HandleAsync(new BusMessage { Action = "Check" }));
    }

    [Fact]
    public async Task Refuses_other_actions()
    {
        await using var context = new GadgetDataset().CreateFakeContext();

        await Assert.ThrowsAsync<InternalServerErrorException>(() =>
            new HealthService<GadgetDbContext>(context).HandleAsync(new BusMessage { Action = "List" }));
    }
}
