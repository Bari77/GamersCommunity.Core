using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace GamersCommunity.Core.Stats;

/// <summary>
/// One figure a game reports for the administration dashboard. The Platform shows it as it is, without knowing
/// what it measures, so that a new game brings its own figures without any change outside its repository.
/// </summary>
public sealed record GameStat
{
    /// <summary>
    /// Stable identifier inside the game, e.g. <c>guilds.active</c>.
    /// </summary>
    public string Key { get; init; } = string.Empty;

    /// <summary>
    /// Text by language code. <c>en</c> is required and used when the reader's language is missing.
    /// </summary>
    public IReadOnlyDictionary<string, string> Label { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// The figure: a count, or a percentage between 0 and 100 when <see cref="Unit"/> says so.
    /// </summary>
    public double Value { get; init; }

    [JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy))]
    public GameStatUnit Unit { get; init; } = GameStatUnit.Count;

    /// <summary>
    /// How many of <see cref="Value"/> were created over the last 30 days, or null when that means nothing.
    /// </summary>
    public double? Last30Days { get; init; }
}

/// <summary>
/// How the Platform prints a <see cref="GameStat"/>.
/// </summary>
public enum GameStatUnit
{
    Count,
    Percent,
}
