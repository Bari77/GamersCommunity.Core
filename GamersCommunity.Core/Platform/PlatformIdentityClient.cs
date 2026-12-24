using System.Collections.Concurrent;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Serilog;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// Asks Platform which account is behind the caller's token, so the browser never gets to say who it is.
/// </summary>
/// <remarks>
/// Uses the <c>Users/Sanctions</c> action, which resolves the caller from the token subject. The link between
/// a subject and its account never changes, so an answer is kept for the life of the process.
/// </remarks>
public sealed class PlatformIdentityClient(IRabbitRpcClient rpc, ILogger logger) : IPlatformIdentityClient
{
    private readonly ConcurrentDictionary<string, Guid> _known = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Kept in memory only: a deleted account's last token expires within minutes.</summary>
    private readonly ConcurrentDictionary<string, bool> _deleted = new(StringComparer.OrdinalIgnoreCase);

    public void Forget(Guid accountId)
    {
        _deleted[accountId.ToString()] = true;
        _known.TryRemove(accountId.ToString(), out _);
    }

    public async Task<Guid?> FindUserPublicIdAsync(BusMessage message, CancellationToken ct = default)
    {
        if (message.Caller?.Subject is not { } subject || string.IsNullOrWhiteSpace(subject))
            throw new UnauthorizedException("UNAUTHORIZED", "Authenticated caller required");

        if (_deleted.ContainsKey(subject))
            throw new UnauthorizedException("UNAUTHORIZED", "This account was deleted");

        if (_known.TryGetValue(subject, out var known))
            return known;

        try
        {
            // Without Platform (isolated game stack), do not hold the queue until the RPC times out.
            if (!await rpc.HasActiveConsumerAsync(PlatformQueues.Default, ct))
            {
                logger.Warning("Platform is not listening; the caller's identity could not be verified.");
                return null;
            }

            var response = await rpc.CallAsync(
                PlatformQueues.Default,
                JsonSafe.Serialize(new BusMessage
                {
                    Type = BusServiceTypeEnum.DATA,
                    Resource = "Users",
                    Action = "Sanctions",
                    Caller = message.Caller,
                }),
                ct);

            var id = JsonSafe.Deserialize<CallerAccount>(response)?.UserPublicId ?? Guid.Empty;
            if (id == Guid.Empty)
                return null;

            _known[subject] = id;
            return id;
        }
        catch (RpcException ex) when (ex.Code == "UNAUTHORIZED")
        {
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Error(ex, "Could not verify the caller's identity with Platform.");
            return null;
        }
    }

    private sealed class CallerAccount
    {
        public Guid UserPublicId { get; init; }
    }
}
