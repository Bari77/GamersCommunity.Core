using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GamersCommunity.Core.Moderation;

public static class MessageRulesServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IMessageRules"/>.
    /// </summary>
    /// <param name="services">Services of the consumer.</param>
    /// <param name="configuration">Configuration holding the optional <c>MessageRules</c> section.</param>
    /// <param name="allowedLinkHosts">Sites the players of this game may link to; the settings add to them.</param>
    public static IServiceCollection AddMessageRules(
        this IServiceCollection services,
        IConfiguration configuration,
        params string[] allowedLinkHosts)
    {
        services.AddOptions<MessageRulesOptions>()
            .Configure(options => options.AllowedLinkHosts.AddRange(allowedLinkHosts))
            .Bind(configuration.GetSection(MessageRulesOptions.SectionName))
            .Validate(options => options.RepeatWindowMinutes >= 0, "MessageRules:RepeatWindowMinutes cannot be negative")
            .ValidateOnStart();
        return services.AddSingleton<IMessageRules, MessageRules>();
    }
}
