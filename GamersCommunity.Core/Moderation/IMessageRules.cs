namespace GamersCommunity.Core.Moderation;

/// <summary>
/// Automatic checks a public chat message passes before it is stored.
/// </summary>
public interface IMessageRules
{
    /// <summary>
    /// How long the same author may not send the same message again.
    /// </summary>
    TimeSpan RepeatWindow { get; }

    /// <summary>
    /// Refuses a message holding a blocked word or a link to an unknown site, or repeating a recent one.
    /// </summary>
    /// <param name="body">Message about to be published.</param>
    /// <param name="recentBodies">What the same author sent within <see cref="RepeatWindow"/>.</param>
    /// <exception cref="Exceptions.BadRequestException">
    /// <c>MESSAGE_BLOCKED_WORD</c>, <c>MESSAGE_LINK</c> or <c>MESSAGE_REPEATED</c>.
    /// </exception>
    void EnsureAllowed(string body, IEnumerable<string> recentBodies);
}
