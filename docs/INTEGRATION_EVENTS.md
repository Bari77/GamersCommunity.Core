# Integration events and outbox

## Receiving (`IntegrationEventSubscriber`)

Each subscribing service has its own durable queue on the exchange. An event is acknowledged once `HandleAsync` ends.

- **Failure**: the event is tried again after 10 s, 1 min, 10 min then 1 h (`RetryDelays`), while the next ones go on.
  It waits in `{Queue}.retry.{milliseconds}ms`.
- **Last failure**: the event stays in `{Queue}.failed`, with an error in the logs. Once the cause is fixed, move it back
  to `{Queue}` from the RabbitMQ management page (Move messages, or Get then Publish): it gets all its attempts again.
- **Transient subscribers** (`Transient`) drop a failed event: their publisher repeats it.

An event can therefore arrive twice, or after a more recent one. `HandleAsync` must ignore an `EventId` it already
handled, or an event whose `OccurredAt` is older than what it holds. It throws only when trying again can help.

## Sending from a service with a database (`IOutbox`)

An event published straight to RabbitMQ is lost when the broker is down. The outbox saves it in the service's database;
a background relay sends it, in order, and deletes it once RabbitMQ confirmed it. It retries every 5 s until then.

1. In `OnModelCreating`: `modelBuilder.AddOutbox();`, then generate the migration.
2. In the services: `services.AddOutbox<MyDbContext>();`.
3. Add the event before the `SaveChangesAsync` of the change it describes, so both are saved or neither is:

   ```csharp
   outbox.Add(IntegrationExchanges.MyExchange, new SomethingChangedEvent { ... });
   await context.SaveChangesAsync(ct);
   ```

`AddOutbox` also sends the following through the outbox. Both save on their own when called after the change: only a crash
between the two saves can lose one.

- `IGameNotifier` notifications.
- `IPlatformConversationsClient` requests (managed Whispers channels). They no longer wait for the Platform's answer, so
  a refusal shows in the Platform's logs only, and is not tried again: a late retry could undo a more recent request.

Delivery is at least once: a crash between the confirmation and the deletion sends the message again, with the same
`EventId`. Realtime messages to browsers do not go through the outbox: late, they are useless.
