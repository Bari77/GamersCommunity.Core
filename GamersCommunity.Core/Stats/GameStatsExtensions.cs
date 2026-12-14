using GamersCommunity.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GamersCommunity.Core.Stats;

/// <summary>
/// Registration of a game's figures for the administration dashboard.
/// </summary>
public static class GameStatsExtensions
{
    /// <summary>
    /// Answers the Platform's <see cref="GameStatsBus"/> requests with <typeparamref name="TProvider"/>.
    /// </summary>
    public static IServiceCollection AddGameStats<TProvider>(this IServiceCollection services)
        where TProvider : class, IGameStatsProvider
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IGameStatsProvider, TProvider>();
        services.AddScoped<IBusService, GameStatsService>();
        return services;
    }
}
