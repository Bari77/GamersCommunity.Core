using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Tests.Support;

namespace GamersCommunity.Core.Tests.Rabbit;

public class BusRouterTests
{
    private readonly BusRouter _router = new(
    [
        new StubBusService("Users", m => $"data:{m.Action}"),
        new StubBusService("Users", m => $"infra:{m.Action}", BusServiceTypeEnum.INFRA),
        new StubBusService("Broken", _ => throw new BadRequestException("BROKEN", "No.")),
    ]);

    [Theory]
    [InlineData(BusServiceTypeEnum.DATA, "users", "data:List")]
    [InlineData(BusServiceTypeEnum.INFRA, "USERS", "infra:List")]
    public async Task Routes_on_type_and_resource(BusServiceTypeEnum type, string resource, string expected) =>
        Assert.Equal(expected, await _router.RouteAsync(new BusMessage { Type = type, Resource = resource, Action = "List" }));

    [Fact]
    public async Task Unknown_resource_is_not_found()
    {
        var error = await Assert.ThrowsAsync<InternalServerErrorException>(() =>
            _router.RouteAsync(new BusMessage { Resource = "Nope", Action = "List" }));

        Assert.Equal("SERVICE_NOT_FOUND", error.Code);
    }

    [Fact]
    public async Task Service_errors_bubble_up() =>
        await Assert.ThrowsAsync<BadRequestException>(() =>
            _router.RouteAsync(new BusMessage { Resource = "Broken", Action = "List" }));
}
