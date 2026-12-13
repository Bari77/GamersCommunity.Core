using System.Text.Json;
using GamersCommunity.Core.Serialization;

namespace GamersCommunity.Core.Tests.Serialization;

public class UtcDateTimeJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new UtcDateTimeJsonConverter() } };
    private static readonly DateTime Expected = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    [Theory]
    [InlineData("\"2026-01-02T03:04:05Z\"")]
    [InlineData("\"2026-01-02T03:04:05\"")]
    [InlineData("\"2026-01-02T05:04:05+02:00\"")]
    [InlineData("\"2026-01-02 03:04:05\"")]
    public void Reads_every_supported_format_as_utc(string json)
    {
        var value = JsonSerializer.Deserialize<DateTime>(json, Options);

        Assert.Equal(Expected, value);
        Assert.Equal(DateTimeKind.Utc, value.Kind);
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\" \"")]
    public void Reads_blank_as_default(string json) =>
        Assert.Equal(default, JsonSerializer.Deserialize<DateTime>(json, Options));

    [Fact]
    public void Always_writes_utc_round_trip_dates()
    {
        const string expected = "\"2026-01-02T03:04:05.0000000Z\"";

        Assert.Equal(expected, JsonSerializer.Serialize(Expected, Options));
        Assert.Equal(expected, JsonSerializer.Serialize(DateTime.SpecifyKind(Expected, DateTimeKind.Unspecified), Options));
        Assert.Equal(expected, JsonSerializer.Serialize(Expected.ToLocalTime(), Options));
    }
}
