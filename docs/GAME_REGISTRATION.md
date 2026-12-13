# Game registration

A game introduces itself to the platform. Nothing outside its repository names it.

1. The game's consumer ships a `game.json` and calls `services.AddGameRegistration(context.Configuration)`.
2. `GameAnnouncer` publishes it on the `game_announcements` exchange at startup, then every 10 seconds.
3. The Platform creates or updates the game in its database and publishes the list of enabled games on `game_catalog`.
4. The Gateway routes a game only when it knows its manifest **and** the Platform lists it as enabled.

`game.json` holds what never changes between environments (see `GameManifest`). The public URL of the front comes from
configuration:

```json
"GameRegistration": { "FrontUrl": "http://localhost:4202" }
```

`FrontUrl` is the root that holds the language folders of a production build (`fr-FR/`, `en-US/`): the shell reads
`remoteEntry.json` and the logo in the folder of the language it is showing, or at the root under `ng serve`.

Set `GameRegistration:Enabled` to `false` to keep a microservice out of the platform.

## Rules

- `slug` identifies the game. The microservice id is the slug without dashes, the queue is `{id}_queue`.
- Every action reachable through the Gateway is listed, under `public` or `private`. `Create`, `Update` and `Delete`
  can never be public.
- An invalid manifest stops the game at startup. The Platform and the Gateway check it again on reception.

## Silence is not removal

A game that stops announcing itself is only unavailable. Removing it is a decision taken in the Platform, by disabling it.
