using GamersCommunity.Core.Games;

namespace GamersCommunity.Core.Notifications;

/// <summary>
/// Rules a <see cref="GameNotification"/> must respect. Checked by the game before it sends one, and again by the Platform.
/// </summary>
public static class GameNotificationValidator
{
    public const int MaxRecipients = 500;
    public const int MaxTitleLength = 200;
    public const int MaxBodyLength = 1000;
    public const int MaxPathLength = 400;

    /// <summary>
    /// Returns every broken rule, or an empty list when the notification is valid for <paramref name="manifest"/>.
    /// </summary>
    public static IReadOnlyList<string> Validate(GameNotification notification, GameManifest manifest)
    {
        var errors = new List<string>();

        if (!manifest.Notifications.Any(n => n.Key == notification.Kind))
            errors.Add($"Notification kind '{notification.Kind}' is not declared by game '{manifest.Slug}'.");
        if (notification.Recipients.Count > MaxRecipients)
            errors.Add($"A notification cannot target more than {MaxRecipients} users.");

        ValidateText("Title", notification.Title, MaxTitleLength, errors);
        if (notification.Body is not null)
            ValidateText("Body", notification.Body, MaxBodyLength, errors);

        if (notification.Path is { } path
            && (!GameManifestValidator.IsInnerPath(path) || path.Length > MaxPathLength))
        {
            errors.Add($"Notification path '{path}' must start with a single '/' and stay under {MaxPathLength} characters.");
        }

        return errors;
    }

    private static void ValidateText(string name, IReadOnlyDictionary<string, string> text, int maxLength, List<string> errors)
    {
        if (!text.TryGetValue("en", out var english) || string.IsNullOrWhiteSpace(english))
            errors.Add($"{name} needs an 'en' text.");
        foreach (var (language, value) in text)
        {
            if ((value?.Length ?? 0) > maxLength)
                errors.Add($"{name} '{language}' cannot exceed {maxLength} characters.");
        }
    }
}
