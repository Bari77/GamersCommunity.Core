# Game figures for the administration dashboard

The Platform's administration dashboard (`/moderation/stats`) shows, next to its own figures, the figures of every
enabled game. The Platform never reads a game's database and never names a game: it asks each game for its figures.

1. The game implements `IGameStatsProvider` on its own database and calls `services.AddGameStats<TProvider>()`.
2. The Platform sends `GameStatsBus.CreateRequest()` (`INFRA` / `Stats` / `Collect`) to the queue of each enabled game.
3. The game answers with a list of `GameStat`: a key, a label by language (`en` required), a value, a unit
   (`count` or `percent`) and, when it means something, how many were created over the last 30 days.

The Platform prints the figures as they come, in the order the game gives them. A game that does not answer is shown
as unavailable; the rest of the dashboard still loads.

`Stats` is never listed in `game.json`: the Gateway does not expose it, only another microservice can ask for it.

## Rules

- A figure counts things, never people by name: no user id, nickname or free text in a key or a label.
- Keep the list short (about ten figures) and cheap to compute: the dashboard asks every time it is opened.
- Keep a key stable once released: it is what tells two releases' figures apart.
