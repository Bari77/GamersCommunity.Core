using System.Runtime.CompilerServices;
using OpenTelemetry;
using OpenTelemetry.Trace;

namespace GamersCommunity.Core.Tests.Support;

internal static class OpenTelemetrySetup
{
    /// <summary>
    /// The bus telemetry captures the default propagator once, on first use. The hosts build their
    /// OpenTelemetry provider (which installs the W3C propagators) before any message flows; do the same.
    /// </summary>
    [ModuleInitializer]
    internal static void Initialize() => Sdk.CreateTracerProviderBuilder().Build().Dispose();
}
