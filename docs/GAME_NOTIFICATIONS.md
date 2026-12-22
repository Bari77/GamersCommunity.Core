# Game notifications

Games send their notifications (guild applications, team invitations, ...) through the **Platform notification
center**: the shell's bell lists them with the Platform's own, pushes them in real time, and lets each user turn them
off by game and by kind. The Platform never names a game: each game declares its kinds in its manifest.

1. The game declares each kind in the `notifications` of its `game.json`:

   ```json
   "notifications": [
     {
       "key": "guild_application",
       "label": { "en": "Applications to my guilds", "fr": "Candidatures à mes guildes" },
       "description": { "en": "When someone applies to a guild you officer.", "fr": "Quand quelqu'un postule..." },
       "enabledByDefault": true
     }
   ]
   ```

   A key is lowercase words separated by underscores, unique in the game, and never changes once released: the users'
   preferences are stored against it. `label` needs `en`; `description` is optional.

2. `AddGameRegistration` registers `IGameNotifier`. After the change is saved, the game calls it:

   ```csharp
   await notifier.NotifyAsync(new GameNotification
   {
       Kind = "guild_application",
       Recipients = officerPlatformUserPublicIds,
       Title = new Dictionary<string, string> { ["en"] = "New application", ["fr"] = "Nouvelle candidature" },
       Body = new Dictionary<string, string> { ["en"] = $"{pseudo} wants to join {guild}." },
       Path = $"/guilds/{guildPublicId}",
   }, ct);
   ```

3. The notifier publishes `game.notification.requested` on the `game_notifications` exchange. The Platform reads it
   through a durable queue (`game_notifications_platform`), checks the kind against the game's stored manifest, skips
   the users who turned the kind or the game off, stores one notification per remaining user and pushes it to the shell.

## Rules

- `NotifyAsync` never throws: a notification that breaks a rule (undeclared kind, no `en` title, path outside the
  game, more than 500 recipients, texts too long) is logged and dropped. Check the logs while developing.
- With an outbox (`INTEGRATION_EVENTS.md`), a notification waits for a bus that is down; without one it is dropped.
- `Recipients` are Platform user public ids (`Player.PlatformUserPublicId`). Leave out the user who caused the event.
- `Path` is a path inside the game (`/guilds/42`); the Platform prefixes it with the game's root. Never an absolute URL.
- Texts are plain text, written by the game in every language it supports; the shell shows the reader's language, or
  `en`. Put no secret in them: they are stored as written.
- A game that is withdrawn (disabled by an administrator) or unknown to the Platform sends nothing.
- When registration is disabled (`GameRegistration:Enabled` false, e.g. in tests), `IGameNotifier` drops everything.
