using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;

namespace GamersCommunity.Core.Platform;

/// <summary>
/// Files the reports of the games in the queue Platform already has. A refusal of Platform (own message, unknown
/// account) reaches the player as is.
/// </summary>
public sealed class PlatformReportsClient(IRabbitRpcClient rpc) : IPlatformReportsClient
{
    // The Platform column holds 1000 characters.
    private const int MaxReasonLength = 1000;

    public async Task ReportMessageAsync(
        BusMessage message,
        Guid authorPlatformUserPublicId,
        string source,
        string body,
        string? linkUrl,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(message.Caller?.Subject))
            throw new UnauthorizedException("UNAUTHORIZED", "Authenticated caller required");

        var reason = $"[{source}] “{body}”";
        if (reason.Length > MaxReasonLength)
            reason = $"{reason[..(MaxReasonLength - 2)]}…”";

        await rpc.CallAsync(
            PlatformQueues.Default,
            JsonSafe.Serialize(new BusMessage
            {
                Type = BusServiceTypeEnum.DATA,
                Resource = "Reports",
                Action = "Create",
                Data = JsonSafe.Serialize(new CreateReportRequest
                {
                    TargetPublicId = authorPlatformUserPublicId,
                    Reason = reason,
                    LinkUrl = linkUrl,
                }),
                Caller = message.Caller,
            }),
            ct);
    }

    private sealed class CreateReportRequest
    {
        public Guid TargetPublicId { get; init; }

        public string Reason { get; init; } = "";

        public string? LinkUrl { get; init; }
    }
}
