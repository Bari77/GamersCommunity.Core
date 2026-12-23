using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Serilog;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// Asks Platform whether the caller moderates a game, before a staff action on someone else's content.
/// </summary>
/// <remarks>
/// Roles belong to Platform and must never be replicated into game databases. Nothing is cached, so a role
/// that was just withdrawn stops working at once.
/// Fails closed: an unreachable Platform blocks the action.
/// </remarks>
public sealed class PlatformModeratorsClient(IRabbitRpcClient rpc, ILogger logger) : IPlatformModeratorsClient
{
    public async Task EnsureGameModeratorAsync(BusMessage message, string gameId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(message.Caller?.Subject))
            throw new UnauthorizedException("UNAUTHORIZED", "Authenticated caller required");

        if (!await IsGameModeratorAsync(message.Caller, gameId, ct))
            throw new ForbiddenException("FORBIDDEN", "Moderator role required");
    }

    private async Task<bool> IsGameModeratorAsync(CallerIdentity caller, string gameId, CancellationToken ct)
    {
        var payload = JsonSafe.Serialize(new BusMessage
        {
            Type = BusServiceTypeEnum.DATA,
            Resource = "Users",
            Action = "IsGameModerator",
            Data = JsonSafe.Serialize(new GameModeratorRequest { GameId = gameId }),
            Caller = caller,
        });

        string response;
        try
        {
            response = await rpc.CallAsync(PlatformQueues.Default, payload, ct);
        }
        catch (RpcException ex) when (ex.Code == "UNAUTHORIZED")
        {
            // No Platform account behind this Keycloak subject: no role either.
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Error(ex, "Could not read the Platform roles; refusing the staff action.");
            throw new InternalServerErrorException(
                "ROLES_UNAVAILABLE",
                "Moderator roles are temporarily unavailable, please retry");
        }

        return JsonSafe.Deserialize<GameModeratorResult>(response)?.IsModerator ?? false;
    }

    private sealed class GameModeratorRequest
    {
        public string GameId { get; init; } = "";
    }

    private sealed class GameModeratorResult
    {
        public bool IsModerator { get; init; }
    }
}
