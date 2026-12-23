using GamersCommunity.Core.Exceptions;

namespace GamersCommunity.Core.Links;

/// <summary>
/// Checks the fields of the links users publish on their pages.
/// </summary>
public static class LinkFields
{
    public const int MaxUrlLength = 500;

    public const int MaxLabelLength = 50;

    public const int MaxIconLength = 30;

    /// <summary>
    /// Trimmed address, refused unless it is an absolute http(s) one.
    /// </summary>
    public static string RequireUrl(string? url)
    {
        var value = url?.Trim() ?? string.Empty;

        if (value.Length == 0)
            throw new BadRequestException("URL_MANDATORY", "A URL is required");
        if (value.Length > MaxUrlLength)
            throw new BadRequestException("URL_TOO_LONG", $"URL cannot exceed {MaxUrlLength} characters");
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new BadRequestException("URL_INVALID", "URL must be an absolute http(s) address");
        }

        return value;
    }

    /// <summary>
    /// Trimmed label, refused when empty or too long.
    /// </summary>
    public static string RequireLabel(string? label)
    {
        var value = label?.Trim() ?? string.Empty;

        if (value.Length == 0)
            throw new BadRequestException("LABEL_MANDATORY", "A label is required");
        if (value.Length > MaxLabelLength)
            throw new BadRequestException("LABEL_TOO_LONG", $"Label cannot exceed {MaxLabelLength} characters");

        return value;
    }

    /// <summary>
    /// Lower-case icon key, or null when empty. The key is not checked against a list: the glyphs live in the front,
    /// which shows a generic icon for a key it does not know.
    /// </summary>
    public static string? NormalizeIcon(string? icon)
    {
        var value = icon?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(value))
            return null;
        if (value.Length > MaxIconLength)
            throw new BadRequestException("ICON_INVALID", $"Icon key cannot exceed {MaxIconLength} characters");

        return value;
    }
}
