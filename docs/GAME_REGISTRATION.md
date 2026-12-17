# Game registration

A game introduces itself to the platform. Nothing outside its repository names it.

1. The game's consumer ships a `game.json` and calls `services.AddGameRegistration(context.Configuration)`.
2. `GameAnnouncer` publishes it on the `game_announcements` exchange at startup, whenever a discovery request arrives,
   and every 5 minutes as a safety net (`GameRegistration:Interval`).
3. The Platform creates or updates the game in its database and publishes the list of enabled games on `game_catalog`
   (at startup, on each change, on each discovery request, and every 5 minutes).
4. The Gateway routes a game only when it knows its manifest **and** the Platform lists it as enabled.

Kinds of notification the game sends are declared in the same file (`notifications`): see
[GAME_NOTIFICATIONS.md](GAME_NOTIFICATIONS.md).

## Discovery on demand

The Gateway keeps routes in memory only. Instead of every game repeating itself every few seconds, a service that just
bound its transient queues publishes a `game.discovery.requested` event on the `game_discovery` exchange
(`IIntegrationEventPublisher.RequestGameDiscoveryAsync`, usually from `IntegrationEventSubscriber.OnSubscribedAsync`, which
also runs after a reconnection). Every game answers with its announcement and the Platform with its catalog, within a
second. `AddGameRegistration` wires the game side; another service answers with `AddGameDiscoveryResponder(id)` and
waits on `GameDiscoveryRequests` in its periodic loop.

`game.json` holds what never changes between environments (see `GameManifest`). The public URL of the front comes from
configuration:

```json
"GameRegistration": { "FrontUrl": "http://localhost:4202" }
```

`FrontUrl` is the root that holds the language folders of a production build (`fr-FR/`, `en-US/`): the shell reads
`remoteEntry.json` and the logo in the folder of the language it is showing, or at the root under `ng serve`.

The announcement also carries `version`, the version of the running microservice (`ServiceVersion.Current`: the
`APP_VERSION` variable that the images set from their `staging/x.y.z` or `release/x.y.z` tag). It is never written in
`game.json`; the administration dashboard shows it.

Set `GameRegistration:Enabled` to `false` to keep a microservice out of the platform.

## Rules

- `slug` identifies the game. The microservice id is the slug without dashes, the queue is `{id}_queue`.
- Every action reachable through the Gateway is listed, under `public` or `private`. `Create`, `Update` and `Delete`
  can never be public.
- An invalid manifest stops the game at startup. The Platform and the Gateway check it again on reception.

## Silence is not removal

A game that stops announcing itself is only unavailable. Removing it is a decision taken in the Platform, by disabling it.
