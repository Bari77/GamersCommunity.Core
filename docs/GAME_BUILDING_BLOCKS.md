# Building blocks shared by the games

Look here before writing a helper in a game: a copy in each game ends up behaving differently.

| Need | Use |
|------|-----|
| Names and avatars of the users, without calling the Platform | `modelBuilder.AddPlatformUserSnapshots()` and a subclass of `PlatformUserSnapshotSubscriber<TContext>` |
| Which Platform account the caller is | `IPlatformIdentityClient` (never an id sent by the browser) |
| Open the caller's player sheet, linked to that account | `PlayerAccounts.GetOrCreateAsync<Player>` (the player implements `IGamePlayer`) |
| Whose player sheet the caller has | `CallerAuth` |
| Mutes and bans, friends, managed Whispers channels | `IPlatformSanctionsClient`, `IPlatformFriendsClient`, `IPlatformConversationsClient` |
| Whether the caller moderates the game (site or game role) | `IPlatformModeratorsClient` |
| Refuse blocked words, unknown links and repeated messages in a public chat | `AddMessageRules(configuration, allowed sites)`, then `IMessageRules.EnsureAllowed`; the `MessageRules` settings add words and sites (`MessageRules__BlockedWords__0`) |
| Let players report a message | `IPlatformReportsClient` |
| Store a widget layout | `WorkspaceLayout.Normalize` |
| Show a layout to a visitor | `PlayerPages.ForVisitorAsync` for a player; `WorkspaceLayout.Filter` with the ranks for a guild or team |
| Pictures, videos, streams of a player | subclass of `PlayerMediaService<TContext, TPlayer, TEntity>` (the entity implements `IPlayerMedia`) |
| Links pinned on a page | subclass of `LinksService<TContext, TLink, TDto>` saying who owns and who edits them; `LinkFields` to check one field |
| Read the payload of a request | `RequestPayload.Require`; `SentFields` tells a field sent as null from one left out |
| Search `Name#1234` | `SearchHandle.Split` |
| Notifications, statistics, events | `GAME_NOTIFICATIONS.md`, `GAME_STATS.md`, `INTEGRATION_EVENTS.md` |
| Give a player the data the game holds about them, and erase it with their account | `IAccountDataProvider` and `AddAccountData` (`ACCOUNT_DATA.md`) |

`AddPlatformRpcClients()` registers the Platform clients.

## Tests

`GamersCommunity.Core.Tests` runs the real consumer of a game against RabbitMQ and SQL Server. In the test project:

- `ConsumerFixture : ConsumerFixture<TContext>(Consumer.Program.Main)`, and a `ConsumerCollection` holding it (xUnit only finds collections in the test project).
- `ConsumerTests`, `ConsumerCompositionTests` and `GameManifestTests` inherit the checks every game must pass: startup, announced actions, seeds, migrations, manifest.
- `[IntegrationFact]` for the game's own scenarios; `PlatformStub.UserOf(caller)` is the account the stand-in Platform answers for a caller. `PlatformStub.Moderator` is a caller who moderates the game.

`Games.Template` shows the minimum.
