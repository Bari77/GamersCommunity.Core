using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.DependencyInjection;

namespace GamersCommunity.Core.Tests.AccountData;

public class AccountDataServiceTests
{
    private static readonly Guid Known = Guid.Parse("6f2c1e0a-6c0b-4a53-9a0e-1d1f0a7c2b11");

    [Fact]
    public async Task Gives_the_caller_their_own_data()
    {
        var json = await new AccountDataService(new OnePlayer()).HandleAsync(RequestOf(Known.ToString()));

        Assert.Equal("""{"characters":[{"name":"Thrall"}]}""", json);
    }

    [Fact]
    public async Task Answers_null_to_a_player_who_never_used_the_game()
    {
        var json = await new AccountDataService(new OnePlayer()).HandleAsync(RequestOf(Guid.NewGuid().ToString()));

        Assert.Equal("null", json);
    }

    [Fact]
    public async Task Names_the_next_leader_of_the_groups_of_the_caller()
    {
        var json = await new AccountDataService(new OnePlayer()).HandleAsync(
            AccountDataBus.CreateLeadershipsRequest(new CallerIdentity { Subject = Known.ToString() }));

        Assert.Equal("""[{"group":"Horde","successor":"Vol'jin"}]""", json);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-account")]
    public async Task Refuses_a_message_without_a_valid_caller(string? subject)
    {
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            new AccountDataService(new OnePlayer()).HandleAsync(RequestOf(subject)));
    }

    [Fact]
    public async Task Refuses_other_actions()
    {
        var message = new BusMessage
        {
            Type = BusServiceTypeEnum.INFRA,
            Resource = AccountDataBus.Resource,
            Action = "Delete",
            Caller = new CallerIdentity { Subject = Known.ToString() },
        };

        await Assert.ThrowsAsync<InternalServerErrorException>(() => new AccountDataService(new OnePlayer()).HandleAsync(message));
    }

    [Fact]
    public async Task Is_routed_once_registered()
    {
        var services = new ServiceCollection();
        services.AddAccountData<OnePlayer>();
        await using var provider = services.BuildServiceProvider();
        var router = new BusRouter(provider.GetRequiredService<IServiceScopeFactory>());

        Assert.Contains("Thrall", await router.RouteAsync(RequestOf(Known.ToString())), StringComparison.Ordinal);
    }

    private static BusMessage RequestOf(string? subject) =>
        AccountDataBus.CreateExportRequest(new CallerIdentity { Subject = subject });

    private sealed class OnePlayer : IAccountDataProvider
    {
        public Task<object?> ExportAsync(Guid accountId, CancellationToken ct = default) =>
            Task.FromResult<object?>(accountId == Known ? new { Characters = new[] { new { Name = "Thrall" } } } : null);

        public Task<IReadOnlyList<AccountLeadership>> ListLeadershipsAsync(Guid accountId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<AccountLeadership>>(
                accountId == Known ? [new AccountLeadership { Group = "Horde", Successor = "Vol'jin" }] : []);

        public Task EraseAsync(Guid accountId, Guid userPublicId, CancellationToken ct = default) => Task.CompletedTask;
    }
}
