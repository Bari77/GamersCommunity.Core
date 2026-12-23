using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GamersCommunity.Core.Moderation;

public static class MessageRulesServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IMessageRules"/>. Links to the site itself always pass: its host comes from
    /// <c>GameRegistration:FrontUrl</c>.
    /// </summary>
    /// <param name="services">Services of the consumer.</param>
    /// <param name="configuration">Configuration holding the optional <c>MessageRules</c> section.</param>
    /// <param name="allowedLinkHosts">Sites the players of this game may link to; the settings add to them.</param>
    public static IServiceCollection AddMessageRules(
        this IServiceCollection services,
        IConfiguration configuration,
        params string[] allowedLinkHosts)
    {
        if (Uri.TryCreate(configuration["GameRegistration:FrontUrl"], UriKind.Absolute, out var front))
            allowedLinkHosts = [.. allowedLinkHosts, front.Host];

        services.AddOptions<MessageRulesOptions>()
            .Configure(options => options.AllowedLinkHosts.AddRange(allowedLinkHosts))
            .Bind(configuration.GetSection(MessageRulesOptions.SectionName))
            .Validate(options => options.RepeatWindowMinutes >= 0, "MessageRules:RepeatWindowMinutes cannot be negative")
            .ValidateOnStart();
        return services.AddSingleton<IMessageRules, MessageRules>();
    }
}
