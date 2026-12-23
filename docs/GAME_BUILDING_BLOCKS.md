# Building blocks shared by the games

Look here before writing a helper in a game: a copy in each game ends up behaving differently.

| Need | Use |
|------|-----|
| Names and avatars of the users, without calling the Platform | `modelBuilder.AddPlatformUserSnapshots()` and a subclass of `PlatformUserSnapshotSubscriber<TContext>` |
| Which Platform account the caller is | `IPlatformIdentityClient` (never an id sent by the browser) |
| Mutes and bans, friends, managed Whispers channels | `IPlatformSanctionsClient`, `IPlatformFriendsClient`, `IPlatformConversationsClient` |
| Whether the caller moderates the game (site or game role) | `IPlatformModeratorsClient` |
| Store a widget layout | `WorkspaceLayout.Normalize` |
| Show a layout to a visitor | `PlayerPages.ForVisitorAsync` for a player; `WorkspaceLayout.Filter` with the ranks for a guild or team |
| Links on a page (address, label, icon) | `LinkFields` |
| Tell a field sent as null from one left out | `RequestPayload.SentFields` |
| Search `Name#1234` | `SearchHandle.Split` |
| Notifications, statistics, events | `GAME_NOTIFICATIONS.md`, `GAME_STATS.md`, `INTEGRATION_EVENTS.md` |

`AddPlatformRpcClients()` registers the Platform clients.
