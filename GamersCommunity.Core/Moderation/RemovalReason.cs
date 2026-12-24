using GamersCommunity.Core.Exceptions;

namespace GamersCommunity.Core.Moderation;

/// <summary>
/// Why a moderator takes a content down. Its author reads it.
/// </summary>
/// <param name="Rule">One of <see cref="ConductRules"/>.</param>
/// <param name="Explanation">Words of the moderator, about this content.</param>
public sealed record RemovalReason(string Rule, string Explanation)
{
    public const int MinExplanationLength = 3;
    public const int MaxExplanationLength = 500;

    /// <summary>
    /// Checks what a moderator typed.
    /// </summary>
    /// <exception cref="BadRequestException"><c>RULE_MANDATORY</c> or <c>REASON_MANDATORY</c>.</exception>
    public static RemovalReason Require(string? rule, string? explanation)
    {
        var code = rule?.Trim().ToLowerInvariant() ?? "";
        if (!ConductRules.All.Contains(code))
            throw new BadRequestException("RULE_MANDATORY", "The broken rule is mandatory");

        var text = explanation?.Trim() ?? "";
        if (text.Length is < MinExplanationLength or > MaxExplanationLength)
        {
            throw new BadRequestException(
                "REASON_MANDATORY",
                $"The explanation must have {MinExplanationLength} to {MaxExplanationLength} characters");
        }

        return new RemovalReason(code, text);
    }
}
