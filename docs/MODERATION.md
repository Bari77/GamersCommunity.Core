# Moderation

The site tells players why it acts on what they write (European regulation 2022/2065, articles 16 and 17). A game keeps
its own delete and report actions, and hands two things to the Platform. The Platform never names a game.

`ConductRules` lists the rules of the terms by code. A report, a removal and a sanction name one of them; the shell
holds the wording.

## Taking a content down

When someone else than the author deletes a content, the request carries `rule` and `explanation`:

```csharp
var reason = RemovalReason.Require(request.Rule, request.Explanation); // RULE_MANDATORY, REASON_MANDATORY

outbox.Add(IntegrationExchanges.GameNotifications, new GameContentRemovedEvent
{
    Game = "my-game",
    AuthorPlatformUserPublicId = author,
    Excerpt = GameContentRemovedEvent.ExcerptOf(post.Body, isHtml: true),
    Rule = reason.Rule,
    Explanation = reason.Explanation,
});
context.Remove(post);
await context.SaveChangesAsync(ct);
```

Add the event **before** saving: with the outbox, the content is gone and its author told, or neither. The Platform then
stores a notification the author cannot turn off, with the excerpt, the rule, the explanation and how to contest.
It is not a kind to declare in `game.json`, and it reaches the author even if the game was withdrawn meanwhile.

An author who deletes their own content gives no reason and gets no notification.

## Reporting a content

`IPlatformReportsClient.ReportContentAsync` files the report with the rule and the words the reporter chose. The
Platform acknowledges it and tells the reporter what was decided. `ReportMessageAsync` still works, without them.
