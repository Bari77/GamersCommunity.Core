using System.Text;
using System.Text.Json;
using GamersCommunity.Core.Exceptions;

namespace GamersCommunity.Core.Workspaces;

/// <summary>
/// Checks a workspace layout before it is stored, and trims a stored one down to the pages a visitor may open. The layout
/// reaches the browser whole, so a page kept out of reach has to be dropped here rather than hidden by the front end.
/// </summary>
public static class WorkspaceLayout
{
    /// <summary>
    /// Longest layout accepted, in characters.
    /// </summary>
    public const int MaxLength = 32000;

    private const string PagesProperty = "pages";
    private const string VisibilityProperty = "visibility";

    /// <summary>
    /// Checks a layout sent by a front: null when empty, refused when it is too long or not a JSON object or array. The
    /// widget catalog lives in the front, so the content is stored as is.
    /// </summary>
    public static string? Normalize(string? layoutJson)
    {
        if (string.IsNullOrWhiteSpace(layoutJson))
            return null;

        if (layoutJson.Length > MaxLength)
            throw new BadRequestException("LAYOUT_TOO_LARGE", "Layout payload is too large");

        try
        {
            using var document = JsonDocument.Parse(layoutJson);
            if (document.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                return layoutJson;
        }
        catch (JsonException)
        {
            // Refused below.
        }

        throw new BadRequestException("LAYOUT_INVALID", "Layout must be a JSON object or array");
    }

    /// <summary>
    /// Rewrites <paramref name="layoutJson"/> without the pages <paramref name="allows"/> rejects.
    /// A page without a visibility is open to everyone. Layouts that are not a paged workspace are
    /// returned untouched, as are malformed ones: the front end already falls back to its default.
    /// </summary>
    public static string? Filter(string? layoutJson, Func<string?, bool> allows)
    {
        if (string.IsNullOrWhiteSpace(layoutJson))
            return layoutJson;

        try
        {
            using var document = JsonDocument.Parse(layoutJson);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty(PagesProperty, out var pages)
                || pages.ValueKind != JsonValueKind.Array)
            {
                return layoutJson;
            }

            var kept = pages.EnumerateArray().Where(page => allows(VisibilityOf(page))).ToList();
            if (kept.Count == pages.GetArrayLength())
                return layoutJson;

            using var buffer = new MemoryStream();
            using (var writer = new Utf8JsonWriter(buffer))
            {
                writer.WriteStartObject();
                foreach (var property in root.EnumerateObject())
                {
                    if (property.NameEquals(PagesProperty))
                        continue;

                    property.WriteTo(writer);
                }

                writer.WriteStartArray(PagesProperty);
                foreach (var page in kept)
                    page.WriteTo(writer);
                writer.WriteEndArray();

                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
        }
        catch (JsonException)
        {
            return layoutJson;
        }
    }

    /// <summary>
    /// Whether any page is restricted to <paramref name="visibility"/>. Lets a caller skip the work
    /// of answering a question no page asks.
    /// </summary>
    public static bool Mentions(string? layoutJson, string visibility)
    {
        if (string.IsNullOrWhiteSpace(layoutJson))
            return false;

        try
        {
            using var document = JsonDocument.Parse(layoutJson);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty(PagesProperty, out var pages)
                || pages.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            return pages.EnumerateArray().Any(page => VisibilityOf(page) == visibility);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? VisibilityOf(JsonElement page)
    {
        return page.ValueKind == JsonValueKind.Object
               && page.TryGetProperty(VisibilityProperty, out var visibility)
               && visibility.ValueKind == JsonValueKind.String
            ? visibility.GetString()
            : null;
    }
}
