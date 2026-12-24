# Giving players their data, and erasing it

A player can download everything the site holds about them, and delete their account. The Platform handles its own data
and asks each game for its part. It never touches a game's database and never names a game.

The game implements `IAccountDataProvider` on its own database and calls `services.AddAccountData<TProvider>()`.

## Export

1. The Platform sends `AccountDataBus.CreateExportRequest(caller)` (`INFRA` / `AccountData` / `Export`) to the queue of
   each registered game.
2. The game answers with the player's data as JSON, or `null` when the player never used the game.

`AccountData` is never listed in `game.json`: the Gateway does not expose it, only another microservice can ask for it.

## Deletion

Before the player confirms, the Platform asks each game which guilds or teams they lead and who comes next
(`ListLeaderships`, same rules as `Export`).

1. The Platform erases the account and saves `UserDeletedEvent` in its outbox, in the same transaction.
2. The game's `PlatformUserSnapshotSubscriber` receives it and calls `EraseAsync`. A game that is down does it when it
   comes back; a failure is tried again (`INTEGRATION_EVENTS.md`).
3. The copy of the player's name is emptied, and their last access token, valid a few more minutes, can no longer open
   a player sheet.

`EraseAsync` can run twice for the same player: the second time, it finds nothing and does nothing.

## Rules

- Export everything the player wrote or that describes them: sheet, characters, posts, ads, applications, media, links.
- Export nothing about other people: no name of the moderator who refused a post, no message written by someone else.
- Write names, not internal identifiers: "Hyjal", not `idServer: 12`.
- Erase everything the export gives. What belongs to others and only names the player (a reviewed application, a
  moderated post) stays, without the name.
- A guild or team the player leads goes to the member with the highest rank, the oldest one first. Without any other
  member, it is disbanded.
- When you add a table that holds personal data, add it to both methods.
