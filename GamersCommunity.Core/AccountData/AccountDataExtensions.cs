using GamersCommunity.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GamersCommunity.Core.AccountData;

/// <summary>
/// Registration of what a game does with the data of its players.
/// </summary>
public static class AccountDataExtensions
{
    /// <summary>
    /// Answers the Platform's <see cref="AccountDataBus"/> requests with <typeparamref name="TProvider"/>, and lets
    /// the game's <c>PlatformUserSnapshotSubscriber</c> erase the players who deleted their account.
    /// </summary>
    public static IServiceCollection AddAccountData<TProvider>(this IServiceCollection services)
        where TProvider : class, IAccountDataProvider
    {
        services.AddScoped<IAccountDataProvider, TProvider>();
        services.AddScoped<IBusService, AccountDataService>();
        return services;
    }
}
