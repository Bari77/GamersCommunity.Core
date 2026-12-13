using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;

namespace GamersCommunity.Core.Tests.Data;

/// <summary>
/// Runs the shared suite shipped to the consumers, plus the behaviours it does not check.
/// </summary>
public class GadgetsServiceTests : GenericDataServiceTests<GadgetDbContext, GenericDataService<GadgetDbContext, Gadget>, Gadget>
{
    private readonly GadgetDbContext _context = new GadgetDataset().CreateFakeContext();

    [Fact]
    public async Task Get_by_public_id_returns_the_entity()
    {
        var gadget = await SendAsync<Gadget>(new BusMessage { Action = "Get", PublicId = GadgetDataset.FirstPublicId });

        Assert.Equal("first", gadget?.Name);
    }

    [Fact]
    public async Task Update_by_public_id_replaces_the_entity_and_keeps_its_id()
    {
        Assert.True(await SendAsync<bool>(new BusMessage
        {
            Action = "Update",
            PublicId = GadgetDataset.FirstPublicId,
            Data = JsonSafe.Serialize(new Gadget { Id = 99, PublicId = GadgetDataset.FirstPublicId, Name = "renamed" }),
        }));

        _context.ChangeTracker.Clear();
        Assert.Equal("renamed", (await _context.Gadgets.FindAsync(1))?.Name);
        Assert.Equal(2, _context.Gadgets.Count());
    }

    [Fact]
    public async Task Delete_removes_only_the_target()
    {
        Assert.True(await SendAsync<bool>(new BusMessage { Action = "DELETE", Id = 1 }));

        Assert.Equal("second", Assert.Single(_context.Gadgets).Name);
    }

    [Theory]
    [InlineData("Get")]
    [InlineData("Delete")]
    public async Task Missing_entities_are_not_found(string action)
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().HandleAsync(new BusMessage { Action = action, Id = 42 }));
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().HandleAsync(new BusMessage { Action = action, PublicId = Guid.NewGuid() }));
    }

    protected override Gadget GetNewEntity() => new() { Name = "new", PublicId = Guid.NewGuid() };

    protected override List<Gadget> GetFakeData() => [];

    protected override GenericDataService<GadgetDbContext, Gadget> CreateService() => new(_context, "Gadgets");

    private async Task<T?> SendAsync<T>(BusMessage message) =>
        JsonSafe.Deserialize<T>(await CreateService().HandleAsync(message));
}
