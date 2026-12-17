# Recommend similar events

**Status:** Implemented ([#544](https://github.com/QuinntyneBrown/oggio/issues/544), [#584](https://github.com/QuinntyneBrown/oggio/issues/584)).

## Overview

An event page ends with "You may also like": up to fifteen upcoming events like the one being read, best match first. The page asks the server for them by the event's ID. A recommendation engine chooses, and the page shows what comes back in the order given.

**seed** — the event on the page
**candidate** — another event that could be recommended
**signal** — one fact the two events share, such as the same venue
**reason** — the few words on a card that say why it is there
**embedding** — a vector of 1,536 numbers that stands for an event's text, made by Azure OpenAI `text-embedding-3-small`
**similarity** — the cosine similarity of two embeddings, from −1 to 1. Alike events are near 1
**place** — the nearest town or district of the event's area, such as Mississauga in Greater Toronto

This feature covers the endpoint, the engine, the reasons, the row and its caching. [Open an event page](../../events/open-an-event-page/README.md) covers the rest of the page. [Personalise suggestions](../personalise-suggestions/README.md) covers the household's choices and the Not interested sheet.

## Description

### Endpoint

`GET /api/events/{id}/recommendations` takes the 16-character ID in the event's address. `EventRecommendationsController` sends it to `SimilarEvents`, which finds the seed through `EventPages`, the same index the event page reads. A finished event that still has its page has recommendations too. Anything the public event endpoint answers with 404 gets a 404 here.

| Field | Meaning |
|---|---|
| `eventId` | The ID that was asked for |
| `model` | The engine and its version: `vector-events-v2`, or `similar-events-v1` offline |
| `requestId` | The first 16 characters of a hash of the items. The same items give the same ID |
| `items[].event` | `id`, `slug`, `title`, `start`, `venue`, `place`, `price`, `ages`, `photo`. What Oggio does not hold is left out |
| `items[].score`, `reason`, `signals` | What the engine decided. The page shows only the reason |

### Engine

`IRecommendationEngine` takes an event's ID, a `RecommendationFilter` and a limit, and returns `Recommendation[]`, best first. The engine finds the seed and its candidates itself. A caller never builds a list of candidates.

```csharp
Task<Recommendation[]> Recommend(string eventId, RecommendationFilter filter, int limit, CancellationToken token);
```

| Engine | Model | Registered |
|---|---|---|
| `VectorRecommendationEngine` | `vector-events-v2` | Always in production. Locally when `Embeddings__Endpoint` is set or `Recommendations__Engine` is `vector` |
| `OfflineRecommendationEngine` | `similar-events-v1` | Locally, with no endpoint or with `Recommendations__Engine` set to `points` |

`RecommendationSettings.Choose` makes that decision once, at start-up, and `DataServices` registers the one engine it names. Production is any host with an Azure SQL connection string.

### Choosing candidates

`RecommendationCandidates` is shared by both engines, so they see the same events. It finds the seed through `EventPages`, the same index the event page reads, and prepares every stored event once through `RecommendationPool`: its ID, activities, place, local day and Oggio score. Scores are read again every five minutes. If they cannot be read, the last ones stay in use.

`Eligible(seed, filter)` keeps events that have not started, are within 25 km, have a certain start and open registration, are not another session of the seed, and that staff have not marked cancelled or sold out. `filter.ScoreFloor` is 60 for a visitor and absent for a household. `filter.Fits` is the household's own rules, `Ranking.ForCarousel`, which keeps a low-scoring event that shares a household's interest (L2-127).

### Vector engine

1. Read the seed's vector from `IEventVectors`. An event with none, such as one starting in more than 30 days, is embedded on demand and kept, when the API has an `IEmbeddings`. Otherwise the answer is empty.
2. Ask `IEventVectors.Nearest` for the 100 nearest events that have not started and lie in the box around the seed's 25 km.
3. Keep those that are eligible and at least 0.35 similar. Apply `filter.Fits` to them.
4. `VectorRanking.Rank` orders by similarity, then the sooner start, the higher Oggio score and the event ID. It keeps one session of an event and four events from a venue, up to the limit.
5. With fewer than 10, and a full first page, search once more for 300.

If the vectors cannot be read, the answer is empty and EF Core logs why. A release adds their table before its grants are applied. Until then event pages and Today leave the row out, and nothing else on them fails.

The item's score is its similarity as a whole percentage. Its reason is the first true of "Also at {venue}", "Same weekend" and "Nearby in {place}", or else "Similar to {title}".

| Store | Vectors | Nearest |
|---|---|---|
| Azure SQL | `EventEmbeddings.Vector` is `VECTOR(1536)`, mapped to `SqlVector<float>` by EF Core 10 | `VECTOR_DISTANCE('cosine', …)` through `EF.Functions.VectorDistance`, ordered in SQL |
| SQLite | The same column as a blob of 1,536 floats | `EventVectorCache` holds every upcoming vector in memory, and reloads only when the table's count or latest change differs |

### Embedding events

`EventEmbedder.Run` runs after each discovery run, at 10, 12, 16 and 21 UTC, and once from `setup.ps1` with `--embed-events` to fill the table.

1. Read the stored events: upcoming, and finished in the last 30 days.
2. For each that has not ended and starts within 30 days, build its text with `EventText.Of`: title, the staff's description cut to 2,000 characters, venue and category, activities, ages and place. Hash it with SHA-256.
3. Skip an event whose stored hash and model match. Copy the vector of another event with the same text, such as another session. Send the rest to `IEmbeddings` in batches of 100.
4. Save each batch as it returns. A failed batch is counted and left for the next run, and its events have no vector until then.
5. Delete the vectors of events that are neither upcoming nor recently finished.

A failure never fails discovery. The job logs the counts and nothing about any event's text.

`AzureOpenAiEmbeddings` posts to `{endpoint}/openai/deployments/{deployment}/embeddings` with a token from `DefaultAzureCredential`: the managed identity in Azure, and `az login` locally. There are no keys. Only public event text leaves Oggio (L2-323).

### Offline engine

`OfflineRecommendationEngine` adds up the points in [L2-318](../../../specs/L2.md#l2-318-similar-events-engine), keeps the best session of each event, orders by score, then takes from the top: at most four from a venue, up to the limit. `OfflineRecommendationEngine.Rank` is a pure function, tested without a server.

**Nothing known, nothing scored.** Library feeds give no price and recreation feeds give no interest. Such an event loses no points for it. It just wins fewer.

**Activity.** [Personalisation](../personalise-suggestions/README.md) already maps interests to eleven activities, and the engine uses that map. About half of the stored events match no interest, so the listing's own category stands in.

**Place.** An area such as Greater Toronto holds fourteen places. Comparing areas would call everything nearby, so the engine compares the nearest place.

### Today's saved-event row

`TodayCarouselsController` asks the same engine for each of the household's five newest saves. Its filter allows only today's qualifying events, so the row keeps L2-244's rules and order, and a save with at least three similar events fills it.

### Azure resources

`infra/platform.bicep` adds an Azure OpenAI account with a Standard deployment of `text-embedding-3-small` in the app's region. The API and the discovery job are given "Cognitive Services OpenAI User" on it, and `Embeddings__Endpoint` and `Embeddings__Deployment` are set on the API and both jobs.

### A visitor and a household

The address is the same and the answer differs.

| | Visitor | Household that finished setup |
|---|---|---|
| Candidates | Every eligible event with a score of 60 or more | Eligible events that pass `Ranking.ForCarousel`, the one filter behind Today's rows |
| Depends on | The event | The event, and the household's ages, plans, limits, activities, hidden events and muted organisers |
| Cache | `public, max-age=60`, ETag, kept in memory for 60 seconds | `private, no-store`, never kept |
| Not interested | No | On each card |

Both carry `Vary: Cookie`, so no cache gives one the other's answer. Any request with a household cookie gets `no-store`, even before setup is finished. The page sends no cookie for a visitor.

### The row

`SimilarEventsRow` in `@oggio/components` draws the heading, count, scroll buttons and cards. `SimilarCard` draws one card. Neither knows about HTTP. The event page owns the request, and passes `loading`, `failed` or the items.

The request starts when the event has loaded. A new event clears the old row first. When a household hides an event, the page removes that card at once and asks again quietly, so a new card can fill the end of the row and no placeholder shows. If that request fails, the other cards stay. Focus moves to the row's heading, because the card's button has gone.

| Outcome | What shows |
|---|---|
| Waiting | The heading and five placeholders, `aria-busy` |
| Three or more | The row |
| Fewer than three | Nothing, not even the heading |
| Any failure | "We couldn’t load suggestions just now." and Try again |

### Order of work

The endpoint and engine come first, then the household's answer, caching and the measured response time. The row follows in place of "More like this nearby", with its loading, failed and empty states and Not interested. `EventPages` and the personal companion to an event no longer choose related events. The server goes first so that a household never loses its own suggestions.

The vector engine follows in thin slices: the interface by event ID with the offline engine behind it, then the text and vectors, the embedder and its discovery step, the vector engine and its choice at start-up, Today's saved-event row, and last the Azure resources and the backfill. Each slice starts from a failing backend acceptance test. The response shape never changes, so the page needs no change.

**Mocks** — [Visitor](../../../mocks/pages/event/default.html) · [Member](../../../mocks/pages/event/member.html) · [Short row](../../../mocks/pages/event/also-like-few.html) · [Long text](../../../mocks/pages/event/also-like-long.html) · [Loading](../../../mocks/pages/event/also-like-loading.html) · [Couldn’t load](../../../mocks/pages/event/also-like-error.html) · [Left out](../../../mocks/pages/event/also-like-none.html) · [Phone](../../../mocks/pages/event/phone.html)

**Design system** — [Similar events](../../../design-system/components/similar-events.html) · [Similar event card](../../../design-system/components/similar-card.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-344`](../../../specs/L2.md#l2-344-recommendations-endpoint) | `L1-036` | Anyone shall read up to fifteen recommendations for an event by its ID. |
| [`L2-318`](../../../specs/L2.md#l2-318-similar-events-engine) | `L1-036` | The engine shall return an event's nearest upcoming neighbours by vector similarity, and keep variety. |
| [`L2-319`](../../../specs/L2.md#l2-319-reasons-for-a-similar-event) | `L1-036` | Each recommendation shall carry one short reason that says nothing about a household. |
| [`L2-320`](../../../specs/L2.md#l2-320-you-may-also-like) | `L1-036` | The event page shall show the recommendations as a carousel, in the server’s order. |
| [`L2-321`](../../../specs/L2.md#l2-321-loading-failure-and-nothing-to-show) | `L1-036` | The row shall load, fail and disappear without changing the rest of the page. |
| [`L2-322`](../../../specs/L2.md#l2-322-suggestions-for-a-visitor-and-for-a-household) | `L1-036` | A visitor’s row shall depend on the event alone, and a household’s shall have its personalisation applied first. |
| [`L2-323`](../../../specs/L2.md#l2-323-similar-events-privacy-speed-and-caching) | `L1-036` | The visitor’s answer shall be public, cached and fast. A household’s shall never be kept. |
| [`L2-244`](../../../specs/L2.md#l2-244-saved-event-carousel) | `L1-027` | Today's saved-event row shall be filled by the same engine. |
| [`L2-324`](../../../specs/L2.md#l2-324-similar-events-layout-and-accessibility) | `L1-036` | The row shall work from 320 px to XL, by keyboard and screen reader, in both themes. |

## Diagrams

### System context

Anyone on an event page gets suggestions. A household gets its own.

![System context](diagrams/c4-context.png)

### Containers

The API reads the nearest vectors from the database. Discovery keeps them current with Azure OpenAI.

![Containers](diagrams/c4-container.png)

### Components

Both engines share the candidates. The household's rules run on the nearest events only.

![Components](diagrams/c4-component.png)

### Class structure

An engine takes an event's ID. Where vectors are kept is hidden behind `IEventVectors`.

![Class structure](diagrams/class-structure.png)

### Behaviour — Suggest events to a visitor

The second visitor within a minute gets the same answer from memory.

![Behaviour — Suggest events to a visitor](diagrams/sequence-suggest-to-a-visitor.png)

### Behaviour — Embed events after discovery

Only changed text is sent, in batches of 100. A failed batch waits for the next run.

![Behaviour — Embed events after discovery](diagrams/sequence-embed-events.png)

### Behaviour — Hide a suggestion

The card leaves at once. The server then sends a row without it.

![Behaviour — Hide a suggestion](diagrams/sequence-hide-a-suggestion.png)
