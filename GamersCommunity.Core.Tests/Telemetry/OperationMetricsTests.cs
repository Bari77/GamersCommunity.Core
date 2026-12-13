using System.Diagnostics.Metrics;
using GamersCommunity.Core.Telemetry;

namespace GamersCommunity.Core.Tests.Telemetry;

public class OperationMetricsTests
{
    [Theory]
    [InlineData(false, "ok", 0)]
    [InlineData(true, "error", 1)]
    public void Disposing_records_the_duration_once_and_counts_failures(bool fail, string result, long errors)
    {
        // Unique per case: the meter is static and other tests record on it in parallel.
        var operation = $"Metrics.Case{result}";
        var durations = new List<string?>();
        var failures = 0L;
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, l) =>
        {
            if (instrument.Meter.Name == GamersTelemetry.MeterName)
                l.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((instrument, _, tags, _) =>
        {
            if (instrument.Name == GamersTelemetry.DurationName && Tag(tags, "operation") == operation)
                durations.Add(Tag(tags, "result"));
        });
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
        {
            if (instrument.Name == "gc.operation.errors" && Tag(tags, "operation") == operation)
                failures += value;
        });
        listener.Start();

        var scope = GamersTelemetry.StartOperation(operation);
        if (fail)
            scope.Fail();
        scope.Dispose();
        scope.Dispose();

        Assert.Equal(result, Assert.Single(durations));
        Assert.Equal(errors, failures);
    }

    private static string? Tag(ReadOnlySpan<KeyValuePair<string, object?>> tags, string key)
    {
        foreach (var tag in tags)
        {
            if (tag.Key == key)
                return tag.Value as string;
        }

        return null;
    }
}
