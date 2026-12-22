using System.Diagnostics;
using System.Text;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Telemetry;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Serilog;

namespace GamersCommunity.Core.Events;

/// <summary>
/// RabbitMQ implementation of <see cref="IIntegrationEventPublisher"/>.
/// </summary>
/// <remarks>
/// Register as a singleton: the connection and channel are reused across publications. A publication ends once the
/// broker confirmed it, and throws otherwise.
/// </remarks>
public sealed class RabbitIntegrationEventPublisher(IOptions<RabbitMQSettings> opts, ILogger logger)
    : IIntegrationEventPublisher, IAsyncDisposable
{
    private readonly ConnectionFactory _factory = new()
    {
        HostName = opts.Value.Hostname,
        UserName = opts.Value.Username,
        Password = opts.Value.Password,
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly HashSet<string> _declaredExchanges = [];
    private IConnection? _connection;
    private IChannel? _channel;

    public async Task PublishAsync(string exchange, IntegrationEvent integrationEvent, CancellationToken ct = default)
    {
        var channel = await EnsureChannelAsync(exchange, ct);
        var body = Encoding.UTF8.GetBytes(IntegrationEventSerializer.Serialize((object)integrationEvent));
        var headers = new Dictionary<string, object?>();

        using var operation = GamersTelemetry.StartEvent(integrationEvent.Type);
        using var activity = BusTelemetry.StartProducer($"publish {exchange}", exchange);
        BusTelemetry.Inject(headers);

        try
        {
            await channel.BasicPublishAsync(
                exchange: exchange,
                routingKey: string.Empty,
                mandatory: false,
                basicProperties: new BasicProperties
                {
                    ContentType = "application/json",
                    ContentEncoding = "utf-8",
                    DeliveryMode = DeliveryModes.Persistent,
                    MessageId = integrationEvent.EventId.ToString("N"),
                    Type = integrationEvent.Type,
                    Headers = headers,
                },
                body: body,
                cancellationToken: ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            operation.Fail();
            throw;
        }

        activity?.SetStatus(ActivityStatusCode.Ok);

        logger.Debug(
            "Published integration event '{Type}' on exchange '{Exchange}' (eventId={EventId}).",
            integrationEvent.Type,
            exchange,
            integrationEvent.EventId);
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
                _channel = null;
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    private async Task<IChannel> EnsureChannelAsync(string exchange, CancellationToken ct)
    {
        if (_channel is { IsOpen: true } && _declaredExchanges.Contains(exchange))
            return _channel;

        await _gate.WaitAsync(ct);
        try
        {
            if (_channel is not { IsOpen: true })
            {
                _declaredExchanges.Clear();

                if (_connection is null || !_connection.IsOpen)
                    _connection = await _factory.CreateConnectionAsync(ct);

                _channel = await _connection.CreateChannelAsync(
                    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
                    ct);
            }

            if (_declaredExchanges.Add(exchange))
            {
                await _channel.ExchangeDeclareAsync(
                    exchange: exchange,
                    type: ExchangeType.Fanout,
                    durable: true,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: ct);
            }

            return _channel;
        }
        finally
        {
            _gate.Release();
        }
    }
}
