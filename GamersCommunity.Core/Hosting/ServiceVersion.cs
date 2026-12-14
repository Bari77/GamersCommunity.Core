using System.Reflection;

namespace GamersCommunity.Core.Hosting;

/// <summary>
/// Version of the running microservice, shown on the administration dashboard.
/// </summary>
/// <remarks>
/// The images set <c>APP_VERSION</c> from the <c>staging/x.y.z</c> or <c>release/x.y.z</c> tag they were built from
/// (DevKit <c>docker-release.yml</c>). Outside an image, the entry assembly's informational version is used, without
/// its source revision.
/// </remarks>
public static class ServiceVersion
{
    public const string EnvironmentVariable = "APP_VERSION";

    private static readonly Lazy<string?> Cached = new(() => Resolve(
        Environment.GetEnvironmentVariable(EnvironmentVariable),
        Assembly.GetEntryAssembly()));

    /// <summary>
    /// The version, or null when nothing tells it.
    /// </summary>
    public static string? Current => Cached.Value;

    /// <summary>
    /// Picks the version from an <c>APP_VERSION</c> value and an assembly. Public so that it can be tested.
    /// </summary>
    public static string? Resolve(string? environmentValue, Assembly? entryAssembly)
    {
        if (!string.IsNullOrWhiteSpace(environmentValue))
            return environmentValue.Trim();

        var informational = entryAssembly?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;
        if (string.IsNullOrWhiteSpace(informational))
            return null;

        var plus = informational.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? informational : informational[..plus];
    }
}
