using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using GamersCommunity.Core.Exceptions;
using Microsoft.Extensions.Options;

namespace GamersCommunity.Core.Moderation;

/// <summary>
/// Sorts out the obvious cases without any call outside the service. What gets through is left to the reports
/// and to the moderators.
/// </summary>
public sealed partial class MessageRules : IMessageRules
{
    private readonly string[] _blockedWords;
    private readonly string[] _allowedLinkHosts;

    public MessageRules(IOptions<MessageRulesOptions> options)
    {
        var settings = options.Value;
        var allowed = settings.AllowedWords.Select(ToWords).ToHashSet();
        _blockedWords = [.. BlockedWords.Default
            .Concat(settings.BlockedWords)
            .Select(ToWords)
            .Where(word => word.Length > 0 && !allowed.Contains(word))
            .Distinct()];
        _allowedLinkHosts = [.. settings.AllowedLinkHosts
            .Select(host => host.Trim().Trim('.').ToLowerInvariant())
            .Where(host => host.Length > 0)];
        RepeatWindow = TimeSpan.FromMinutes(settings.RepeatWindowMinutes);
    }

    public TimeSpan RepeatWindow { get; }

    public void EnsureAllowed(string body, IEnumerable<string> recentBodies)
    {
        if (Link().Matches(body).Any(link => !IsAllowedLink(link.Value)))
            throw new BadRequestException("MESSAGE_LINK", "Links to this site are not allowed in the chat");

        var words = ToWords(body);
        if (HoldsBlockedWord(words))
            throw new BadRequestException("MESSAGE_BLOCKED_WORD", "This message contains a word that is not allowed");

        if (recentBodies.Any(recent => IsSameMessage(body, words, recent)))
            throw new BadRequestException("MESSAGE_REPEATED", "This message was already posted recently");
    }

    private bool HoldsBlockedWord(string words)
    {
        // "saloooope" is read both as "saloope" and as "salope". Doubled letters are left alone, so that Niger
        // is never taken for something else.
        string[] readings = [words, Stretched().Replace(words, "$1$1"), Stretched().Replace(words, "$1")];
        return readings.Distinct().Any(reading =>
        {
            var padded = $" {reading} ";
            return _blockedWords.Any(word =>
                padded.Contains($" {word} ", StringComparison.Ordinal)
                || padded.Contains($" {word}s ", StringComparison.Ordinal));
        });
    }

    private bool IsAllowedLink(string link)
    {
        var url = link.Contains("://", StringComparison.Ordinal) ? link : $"https://{link}";
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && _allowedLinkHosts.Any(host =>
                uri.Host.Equals(host, StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith($".{host}", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsSameMessage(string body, string words, string recent) =>
        // A message of symbols only has no words to compare.
        words.Length > 0
            ? words == ToWords(recent)
            : string.Equals(body.Trim(), recent.Trim(), StringComparison.Ordinal);

    /// <summary>
    /// Lower case words without accents, one space apart; look-alike digits become letters and spaced letters
    /// (<c>f.d.p</c>) are put back together.
    /// </summary>
    private static string ToWords(string text)
    {
        var letters = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormKD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.Format)
                continue;

            letters.Append(char.IsLetterOrDigit(c) || c is '@' or '$' ? char.ToLowerInvariant(c) : ' ');
        }

        var words = new List<string>();
        var spelled = new StringBuilder();
        foreach (var token in letters.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var word = token.Any(char.IsLetter) ? Unmask(token) : token;
            if (word.Length == 1 && char.IsLetter(word[0]))
            {
                spelled.Append(word);
                continue;
            }

            Flush();
            words.Add(word);
        }

        Flush();
        return string.Join(' ', words);

        void Flush()
        {
            if (spelled.Length == 0)
                return;

            words.Add(spelled.ToString());
            spelled.Clear();
        }
    }

    private static string Unmask(string token) => string.Concat(token.Select(c => c switch
    {
        '0' => 'o',
        '1' => 'i',
        '3' => 'e',
        '4' or '@' => 'a',
        '5' or '$' => 's',
        '7' => 't',
        _ => c,
    }));

    [GeneratedRegex(@"(\p{L})\1{2,}")]
    private static partial Regex Stretched();

    /// <summary>
    /// A web address, or a bare domain. Endings that are also words (<c>top.me</c>) only count with a path, since
    /// players often forget the space after a full stop.
    /// </summary>
    [GeneratedRegex(
        @"https?://\S+|\bwww\.\S+|(?<![\w.-])(?:[a-z0-9-]+\.)+(?:(?:com|net|org|fr|gg|io|tv|ly|eu|de|uk|ru|cn|xyz|info|biz|shop|online|site|dev|app|cc|gl)(?![\w-])(?:[/:?#]\S*)?|[a-z]{2,10}/\S+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Link();
}
