using GamersCommunity.Core.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GamersCommunity.Core.Outbox;

/// <summary>
/// Registration of the outbox.
/// </summary>
public static class OutboxServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IOutbox"/> and its relay on <typeparamref name="TContext"/>, whose model must call
    /// <see cref="OutboxModelBuilderExtensions.AddOutbox"/>. Game notifications and managed Whispers channels then go
    /// through it.
    /// </summary>
    public static IServiceCollection AddOutbox<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        services.AddSingleton<OutboxSignal>();
        services.AddScoped<IOutbox, Outbox<TContext>>();
        services.AddHostedService<OutboxRelay<TContext>>();
        services.Replace(ServiceDescriptor.Scoped<IPlatformConversationsClient, OutboxConversationsClient>());
        return services;
    }
}
