namespace GamersCommunity.Core.Moderation;

/// <summary>
/// Rules of conduct of the site (article 3 of its terms). A report, a removal and a sanction each name one of them. The
/// shell holds the wording, so a code never changes once released.
/// </summary>
public static class ConductRules
{
    public const string Harassment = "harassment";
    public const string Hate = "hate";
    public const string Sexual = "sexual";
    public const string Privacy = "privacy";
    public const string Spam = "spam";
    public const string Cheating = "cheating";
    public const string Rights = "rights";
    public const string Illegal = "illegal";

    /// <summary>Every rule, in the order of the terms.</summary>
    public static readonly IReadOnlyList<string> All = [Harassment, Hate, Sexual, Privacy, Spam, Cheating, Rights, Illegal];
}
