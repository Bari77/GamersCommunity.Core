using System.Diagnostics;
using System.Text;
using GamersCommunity.Core.Logging;
using GamersCommunity.Core.Telemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Serilog;

namespace GamersCommunity.Core.Tests.Telemetry;

public sealed class TelemetryTests : IDisposable
{
    private readonly ActivityListener _listener = new()
    {
        ShouldListenTo = source => source.Name is BusTelemetry.SourceName or GamersTelemetry.SourceName,
        Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
    };

    public TelemetryTests()
    {
        ActivitySource.AddActivityListener(_listener);

        // The SDK installs the W3C propagators; creating a provider is what the hosts do at startup.
        Sdk.CreateTracerProviderBuilder().Build().Dispose();
    }

    public void Dispose() => _listener.Dispose();

    [Fact]
    public void Trace_context_crosses_the_broker_headers()
    {
        var headers = new Dictionary<string, object?>();
        using var client = BusTelemetry.StartClient("RPC q", "q");
        Assert.NotNull(client);
        BusTelemetry.Inject(headers);
        Assert.Contains("traceparent", headers.Keys);

        // RabbitMQ hands strings back as byte arrays.
        var received = headers.ToDictionary(h => h.Key, object? (h) => Encoding.UTF8.GetBytes((string)h.Value!));
        Activity.Current = null;
        using var consumer = BusTelemetry.StartConsumer("consume", received, "q");

        Assert.Equal(client.TraceId, consumer.Activity?.TraceId);
        Assert.Equal(client.SpanId, consumer.Activity?.ParentSpanId);
        Assert.Equal("q", consumer.Activity?.GetTagItem("messaging.destination.name"));
        Assert.Equal("rabbitmq", consumer.Activity?.GetTagItem("messaging.system"));
    }

    [Fact]
    public void Consumer_starts_a_new_trace_without_headers()
    {
        using var consumer = BusTelemetry.StartConsumer("consume", null, "q");

        Assert.Equal(default, consumer.Activity!.ParentSpanId);
    }

    [Theory]
    [InlineData("Users", "LIST", "Users.List")]
    [InlineData("Conversations", "ENSURE_GUILD", "Conversations.EnsureGuild")]
    [InlineData("Guilds", "UpdateMember", "Guilds.UpdateMember")]
    [InlineData("Guilds", null, "Guilds")]
    [InlineData("a b", "List", "unknown")]
    [InlineData(null, "List", "unknown")]
    public void Operation_names_are_bounded(string? resource, string? action, string expected) =>
        Assert.Equal(expected, GamersTelemetry.OperationName(resource, action));

    [Theory]
    [InlineData("User.Identity.Changed", "user.identity.changed")]
    [InlineData("nodot", "unknown")]
    [InlineData("a/b.c", "unknown")]
    public void Event_names_are_bounded(string type, string expected) => Assert.Equal(expected, GamersTelemetry.EventName(type));

    [Fact]
    public void Exporters_are_registered_only_with_an_endpoint()
    {
        using var enabled = Build("Production", "http://127.0.0.1:4317");
        using var disabled = Build("Production", endpoint: null);

        Assert.NotNull(enabled.GetService<TracerProvider>());
        Assert.NotNull(enabled.GetService<MeterProvider>());
        Assert.Null(disabled.GetService<TracerProvider>());
    }

    [Fact]
    public void Endpoint_defaults_to_the_local_dashboard_in_development()
    {
        Assert.Equal("http://127.0.0.1:4317", TelemetryExport.ResolveOtlpEndpoint(new HostEnvironment("Development"), null));
        Assert.Null(TelemetryExport.ResolveOtlpEndpoint(new HostEnvironment("Docker"), Configuration(" ")));
        Assert.Equal("http://x", TelemetryExport.ResolveOtlpEndpoint(new HostEnvironment("Docker"), Configuration(" http://x ")));
    }

    [Fact]
    public void Logger_writes_to_the_configured_file()
    {
        var directory = Directory.CreateTempSubdirectory("gc-core-tests");
        try
        {
            Logger.Initialize(
                new LoggerSettings { FilePath = Path.Combine(directory.FullName, "log-.txt") },
                "Core tests",
                new HostEnvironment("Docker"),
                Configuration(null));
            Log.Information("Hello {Name}", "Éowyn");
            Log.CloseAndFlush();

            var log = File.ReadAllText(Assert.Single(directory.GetFiles()).FullName);
            Assert.Contains("[Env:Docker] [App:Core tests] - Hello Éowyn", log);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static ServiceProvider Build(string environment, string? endpoint)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddGamersCommunityTelemetry(Configuration(endpoint), new HostEnvironment(environment));
        return services.BuildServiceProvider();
    }

    private static IConfiguration Configuration(string? endpoint) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Telemetry:OtlpEndpoint"] = endpoint }).Build();

    private sealed class HostEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "tests";

        public string ContentRootPath { get; set; } = "";

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
