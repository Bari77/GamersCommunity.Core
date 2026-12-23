using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Services;
using GamersCommunity.Core.Telemetry;
using Microsoft.Extensions.DependencyInjection;

namespace GamersCommunity.Core.Rabbit;

/// <summary>
/// Central router that dispatches incoming <see cref="BusMessage"/> instances
/// to the appropriate <see cref="IBusService"/> implementation.
/// </summary>
public sealed class BusRouter
{
    private readonly IEnumerable<IBusService>? _services;
    private readonly IServiceScopeFactory? _scopeFactory;

    /// <summary>
    /// Routes every message to the given instances.
    /// </summary>
    public BusRouter(IEnumerable<IBusService> services) => _services = services;

    /// <summary>
    /// Resolves the services in a new scope for each message. A consumer lives as long as the process:
    /// sharing one <c>DbContext</c> would retry a rejected row with every later write.
    /// </summary>
    public BusRouter(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    /// <summary>
    /// Routes a message to the matching service based on <see cref="BusMessage.Type"/> and <see cref="BusMessage.Resource"/>.
    /// </summary>
    /// <exception cref="InternalServerErrorException">Thrown when no suitable service is registered.</exception>
    public async Task<string> RouteAsync(BusMessage message, CancellationToken ct = default)
    {
        if (_scopeFactory is null)
            return await RouteAsync(_services!, message, ct);

        await using var messageScope = _scopeFactory.CreateAsyncScope();
        return await RouteAsync(messageScope.ServiceProvider.GetServices<IBusService>(), message, ct);
    }

    private static async Task<string> RouteAsync(IEnumerable<IBusService> services, BusMessage message, CancellationToken ct)
    {
        var service = services.FirstOrDefault(s =>
            s.Type == message.Type &&
            s.Resource.Equals(message.Resource, StringComparison.OrdinalIgnoreCase));

        var operation = service is null
            ? "unknown"
            : GamersTelemetry.OperationName(service.Resource, message.Action);
        using var scope = GamersTelemetry.StartOperation(operation);
        try
        {
            if (service is null)
                throw new InternalServerErrorException("SERVICE_NOT_FOUND", $"No service found for {message.Type}/{message.Resource}");

            return await service.HandleAsync(message, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not AppException { IsRefusal: true })
        {
            scope.Fail();
            throw;
        }
    }
}
