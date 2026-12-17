using System.Text.RegularExpressions;

namespace GamersCommunity.Core.Games;

/// <summary>
/// Rules a manifest must respect. Checked by the game before it announces itself, and again by whoever
/// receives the announcement.
/// </summary>
public static partial class GameManifestValidator
{
    private static readonly HashSet<string> ReservedIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "platform", "gateway", "auth", "home", "events", "social", "users", "moderation", "offline",
    };

    private static readonly HashSet<string> NeverPublicActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "Create", "Update", "Delete",
    };

    /// <summary>
    /// Returns every broken rule, or an empty list when the manifest is valid.
    /// </summary>
    public static IReadOnlyList<string> Validate(GameManifest manifest)
    {
        var errors = new List<string>();

        if (!SlugFormat().IsMatch(manifest.Slug))
            errors.Add($"Slug '{manifest.Slug}' must be lowercase words separated by single dashes.");
        if (ReservedIds.Contains(manifest.Id))
            errors.Add($"Slug '{manifest.Slug}' is reserved by the platform.");
        if (string.IsNullOrWhiteSpace(manifest.Title))
            errors.Add("Title is required.");
        if (string.IsNullOrWhiteSpace(manifest.Genre))
            errors.Add("Genre is required.");

        ValidateFront(manifest.Front, errors);

        foreach (var link in manifest.Navigation)
            ValidateLink(link, errors);
        if (manifest.Search is not null)
            ValidateLink(manifest.Search, errors);

        ValidateResources(manifest.Resources, errors);
        ValidateNotifications(manifest.Notifications, errors);
        return errors;
    }

    private static void ValidateFront(GameFrontManifest front, List<string> errors)
    {
        if (!Uri.TryCreate(front.Url, UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
        {
            errors.Add($"Front URL '{front.Url}' must be an absolute http(s) URL.");
        }

        if (string.IsNullOrWhiteSpace(front.Remote))
            errors.Add("Front remote is required.");
        if (string.IsNullOrWhiteSpace(front.Module))
            errors.Add("Front module is required.");
        if (string.IsNullOrWhiteSpace(front.Export))
            errors.Add("Front export is required.");
        if (string.IsNullOrWhiteSpace(front.Logo))
            errors.Add("Front logo is required.");
    }

    private static void ValidateLink(GameLinkManifest link, List<string> errors)
    {
        if (!IsInnerPath(link.Path))
            errors.Add($"Link path '{link.Path}' must start with a single '/'.");
        if (link.ActivePrefix is not null && !IsInnerPath(link.ActivePrefix))
            errors.Add($"Link active prefix '{link.ActivePrefix}' must start with a single '/'.");
        if (!link.Label.TryGetValue("en", out var label) || string.IsNullOrWhiteSpace(label))
            errors.Add($"Link '{link.Path}' needs an 'en' label.");
    }

    private static void ValidateResources(IReadOnlyList<GameResourceManifest> resources, List<string> errors)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var resource in resources)
        {
            if (string.IsNullOrWhiteSpace(resource.Name))
                errors.Add("A resource has no name.");
            else if (!names.Add(resource.Name))
                errors.Add($"Resource '{resource.Name}' is declared twice.");

            var actions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var action in resource.Public.Concat(resource.Private))
            {
                if (string.IsNullOrWhiteSpace(action))
                    errors.Add($"Resource '{resource.Name}' has an unnamed action.");
                else if (!actions.Add(action))
                    errors.Add($"Action '{action}' of resource '{resource.Name}' is declared twice.");
            }

            if (actions.Count == 0)
                errors.Add($"Resource '{resource.Name}' declares no action.");
            foreach (var action in resource.Public.Where(NeverPublicActions.Contains))
                errors.Add($"Action '{action}' of resource '{resource.Name}' cannot be public.");
        }
    }

    private static void ValidateNotifications(IReadOnlyList<GameNotificationTypeManifest> notifications, List<string> errors)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var notification in notifications)
        {
            if (!NotificationKeyFormat().IsMatch(notification.Key))
                errors.Add($"Notification key '{notification.Key}' must be lowercase words separated by single underscores.");
            else if (!keys.Add(notification.Key))
                errors.Add($"Notification '{notification.Key}' is declared twice.");

            if (!notification.Label.TryGetValue("en", out var label) || string.IsNullOrWhiteSpace(label))
                errors.Add($"Notification '{notification.Key}' needs an 'en' label.");
        }
    }

    /// <summary>
    /// Path inside a game, as used by links and notifications.
    /// </summary>
    internal static bool IsInnerPath(string path)
        => path.StartsWith('/') && !path.StartsWith("//", StringComparison.Ordinal);

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugFormat();

    [GeneratedRegex("^[a-z0-9]+(_[a-z0-9]+)*$")]
    private static partial Regex NotificationKeyFormat();
}
