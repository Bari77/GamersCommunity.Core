using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Platform;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using Serilog.Core;

namespace GamersCommunity.Core.Tests.Platform;

public class PlatformClientsTests
{
    private static readonly Guid A = Guid.Parse("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid B = Guid.Parse("00000000-0000-0000-0000-00000000000b");
    private static readonly BusMessage Publish = new() { Caller = new CallerIdentity { Subject = "subject" } };

    [Fact]
    public async Task Friendship_is_asked_once_for_both_directions()
    {
        var rpc = new StubRpcClient(_ => """{"areFriends":true}""");
        var friends = new PlatformFriendsClient(rpc, Logger.None);

        Assert.True(await friends.AreFriendsAsync(B, A));
        Assert.True(await friends.AreFriendsAsync(A, B));

        var (queue, message) = Assert.Single(rpc.Calls);
        Assert.Equal("platform_queue", queue);
        Assert.Equal("Friends", message.Resource);
        Assert.Equal("ARE_FRIENDS", message.Action);
        Assert.Equal($$"""{"firstUserPublicId":"{{A}}","secondUserPublicId":"{{B}}"}""", message.Data);
    }

    [Fact]
    public async Task Friendship_defaults_to_strangers()
    {
        var rpc = new StubRpcClient(_ => throw new RpcException());
        var friends = new PlatformFriendsClient(rpc, Logger.None);

        Assert.False(await friends.AreFriendsAsync(A, B));
        Assert.False(await friends.AreFriendsAsync(A, A));
        Assert.False(await friends.AreFriendsAsync(Guid.Empty, B));
        Assert.False(await friends.AreFriendsAsync(A, Guid.Empty));
        Assert.Single(rpc.Calls);
    }

    [Fact]
    public async Task A_caller_without_sanction_can_publish_and_is_cached()
    {
        var rpc = new StubRpcClient(_ => """{"banned":false}""");
        var sanctions = new PlatformSanctionsClient(rpc, Logger.None);

        await sanctions.EnsureCanPublishAsync(Publish);
        await sanctions.EnsureCanPublishAsync(Publish);

        var (_, message) = Assert.Single(rpc.Calls);
        Assert.Equal("Sanctions", message.Action);
        Assert.Equal("subject", message.Caller?.Subject);
    }

    [Fact]
    public async Task Banned_and_muted_callers_are_refused()
    {
        var banned = new PlatformSanctionsClient(new StubRpcClient(_ => """{"banned":true}"""), Logger.None);
        var muted = new PlatformSanctionsClient(
            new StubRpcClient(_ => """{"banned":false,"activeMute":{"reason":"spam","endDate":"2026-01-02T03:04:05Z"}}"""), Logger.None);

        Assert.Equal("BANNED", (await Assert.ThrowsAsync<ForbiddenException>(() => banned.EnsureCanPublishAsync(Publish))).Code);
        var mute = await Assert.ThrowsAsync<ForbiddenException>(() => muted.EnsureCanPublishAsync(Publish));
        Assert.Equal("MUTED", mute.Code);
        Assert.Equal("You are muted until 2026-01-02 03:04:05Z: spam", mute.Message);
    }

    [Fact]
    public async Task Moderation_fails_closed_except_for_unknown_accounts()
    {
        var unknown = new PlatformSanctionsClient(new StubRpcClient(_ => throw new RpcException("UNAUTHORIZED")), Logger.None);
        var down = new PlatformSanctionsClient(new StubRpcClient(_ => throw new RpcException("TIMEOUT")), Logger.None);

        await unknown.EnsureCanPublishAsync(Publish);
        Assert.Equal(
            "SANCTIONS_UNAVAILABLE",
            (await Assert.ThrowsAsync<InternalServerErrorException>(() => down.EnsureCanPublishAsync(Publish))).Code);
        await Assert.ThrowsAsync<UnauthorizedException>(() => down.EnsureCanPublishAsync(new BusMessage()));
    }

    [Fact]
    public async Task Only_a_moderator_of_the_game_passes_and_the_role_is_read_every_time()
    {
        var isModerator = true;
        var rpc = new StubRpcClient(_ => isModerator ? """{"isModerator":true}""" : """{"isModerator":false}""");
        var moderators = new PlatformModeratorsClient(rpc, Logger.None);

        await moderators.EnsureGameModeratorAsync(Publish, "chessarena");
        isModerator = false;
        var refusal = await Assert.ThrowsAsync<ForbiddenException>(() => moderators.EnsureGameModeratorAsync(Publish, "chessarena"));

        Assert.Equal("FORBIDDEN", refusal.Code);
        Assert.Equal(2, rpc.Calls.Count);
        var (queue, message) = rpc.Calls[0];
        Assert.Equal("platform_queue", queue);
        Assert.Equal(("Users", "IsGameModerator", "subject"), (message.Resource, message.Action, message.Caller?.Subject));
        Assert.Equal("""{"gameId":"chessarena"}""", message.Data);
    }

    [Fact]
    public async Task Moderator_check_fails_closed()
    {
        var unknown = new PlatformModeratorsClient(new StubRpcClient(_ => throw new RpcException("UNAUTHORIZED")), Logger.None);
        var down = new PlatformModeratorsClient(new StubRpcClient(_ => throw new RpcException("TIMEOUT")), Logger.None);

        await Assert.ThrowsAsync<ForbiddenException>(() => unknown.EnsureGameModeratorAsync(Publish, "chessarena"));
        Assert.Equal(
            "ROLES_UNAVAILABLE",
            (await Assert.ThrowsAsync<InternalServerErrorException>(() => down.EnsureGameModeratorAsync(Publish, "chessarena"))).Code);
        await Assert.ThrowsAsync<UnauthorizedException>(() => down.EnsureGameModeratorAsync(new BusMessage(), "chessarena"));
    }

    [Fact]
    public async Task A_report_quotes_the_message_for_the_caller_and_fits_the_column()
    {
        var rpc = new StubRpcClient(_ => "{}");
        var reports = new PlatformReportsClient(rpc);

        await reports.ReportMessageAsync(Publish, A, "Chess Arena chat", "rude", "/chess-arena");
        await reports.ReportMessageAsync(Publish, A, "Chess Arena chat", new string('x', 2000), null);

        var (queue, message) = rpc.Calls[0];
        Assert.Equal("platform_queue", queue);
        Assert.Equal(("Reports", "Create", "subject"), (message.Resource, message.Action, message.Caller?.Subject));
        var data = JObject.Parse(message.Data!);
        Assert.Equal(A.ToString(), (string?)data["targetPublicId"]);
        Assert.Equal("[Chess Arena chat] “rude”", (string?)data["reason"]);
        Assert.Equal("/chess-arena", (string?)data["linkUrl"]);
        var cut = (string?)JObject.Parse(rpc.Calls[1].Message.Data!)["reason"];
        Assert.Equal(1000, cut!.Length);
        Assert.EndsWith("x…”", cut);
        await Assert.ThrowsAsync<UnauthorizedException>(() => reports.ReportMessageAsync(new BusMessage(), A, "", "", null));
    }

    [Fact]
    public async Task A_report_carries_the_rule_and_the_words_of_the_reporter()
    {
        var rpc = new StubRpcClient(_ => "{}");
        IPlatformReportsClient reports = new PlatformReportsClient(rpc);

        await reports.ReportContentAsync(Publish, new ReportedContent
        {
            AuthorPlatformUserPublicId = A,
            Source = "Chess Arena chat",
            Body = "rude",
            Rule = "harassment",
            Details = "Third time today",
        });

        var data = JObject.Parse(Assert.Single(rpc.Calls).Message.Data!);
        Assert.Equal(("[Chess Arena chat] “rude”", "harassment", "Third time today"), ((string?)data["reason"], (string?)data["rule"], (string?)data["details"]));
    }

    [Fact]
    public async Task Managed_channels_use_the_platform_contract()
    {
        var rpc = new StubRpcClient(_ => "null");
        IPlatformConversationsClient conversations = new PlatformConversationsClient(rpc, Logger.None);

        await conversations.EnsureGuildChannelAsync("key", "Title", null, A);
        await conversations.AddGuildMemberAsync("key", B);
        await conversations.RemoveGuildMemberAsync("key", B);
        await conversations.DeleteGuildChannelAsync("key");

        Assert.Equal(["ENSURE_GUILD", "ADD_GUILD_MEMBER", "REMOVE_GUILD_MEMBER", "DELETE_GUILD"], rpc.Calls.Select(c => c.Message.Action));
        Assert.All(rpc.Calls, c =>
        {
            Assert.Equal("Conversations", c.Message.Resource);
            Assert.Equal("key", (string?)JObject.Parse(c.Message.Data!)["managedKey"]);
        });
        Assert.Equal($$"""{"managedKey":"key","title":"Title","ownerUserPublicId":"{{A}}"}""", rpc.Calls[0].Message.Data);
        Assert.Equal($$"""{"managedKey":"key","userPublicId":"{{B}}"}""", rpc.Calls[1].Message.Data);
    }
}
