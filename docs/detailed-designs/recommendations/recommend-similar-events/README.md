# Recommend similar events

**Status:** Implemented ([#544](https://github.com/QuinntyneBrown/oggio/issues/544)).

## Overview

An event page ends with "You may also like": up to fifteen upcoming events like the one being read, best match first. The page asks the server for them by the event's ID. A recommendation engine chooses, and the page shows what comes back in the order given.

**seed** — the event on the page
**candidate** — another event that could be recommended
**signal** — one fact the two events share, such as the same venue
**reason** — the few words on a card that say why it is there
**place** — the nearest town or district of the event's area, such as Mississauga in Greater Toronto

This feature covers the endpoint, the engine, the reasons, the row and its caching. [Open an event page](../../events/open-an-event-page/README.md) covers the rest of the page. [Personalise suggestions](../personalise-suggestions/README.md) covers the household's choices and the Not interested sheet.

## Description

### Endpoint

`GET /api/events/{id}/recommendations` takes the 16-character ID in the event's address. `EventRecommendationsController` sends it to `SimilarEvents`, which finds the seed through `EventPages`, the same index the event page reads. A finished event that still has its page has recommendations too. Anything the public event endpoint answers with 404 gets a 404 here.

| Field | Meaning |
|---|---|
| `eventId` | The ID that was asked for |
| `model` | The engine and its version, `similar-events-v1` |
| `requestId` | The first 16 characters of a hash of the items. The same items give the same ID |
| `items[].event` | `id`, `slug`, `title`, `start`, `venue`, `place`, `price`, `ages`, `photo`. What Oggio does not hold is left out |
| `items[].score`, `reason`, `signals` | What the engine decided. The page shows only the reason |

### Engine

`IRecommendationEngine` has one method: a seed, its candidates and a limit in, an ordered list out. `SimilarEventsEngine` is the first implementation. It is a pure function in the domain, with no clock, store or household, so every rule is tested without a server. A later engine, learned or rented, replaces it behind the same interface and changes `model`.

It adds up the points in [L2-318](../../../specs/L2.md#l2-318-similar-events-engine), keeps the best session of each event, orders by score, then takes from the top: at most four from a venue, up to the limit.

**Nothing known, nothing scored.** Library feeds give no price and recreation feeds give no interest. Such an event loses no points for it. It just wins fewer.

**Activity.** [Personalisation](../personalise-suggestions/README.md) already maps interests to eleven activities, and the engine uses that map. About half of the stored events match no interest, so the listing's own category stands in.

**Place.** An area such as Greater Toronto holds fourteen places. Comparing areas would call everything nearby, so the engine compares the nearest place.

### Choosing candidates

`SimilarEvents` gives the engine only events it may recommend: not started, within 25 km, with a certain start, and not another session of the seed. It prepares each stored event once, when the index changes: its ID, activity, place and local day. A request then compares prepared values.

It also leaves out events that staff marked cancelled or sold out, those with closed registration, and those with an Oggio score under 60. Details come from `EventDetailsCache`. Scores are read with the prepared events, and again every five minutes, as on Explore. If they cannot be read, the last ones stay in use.

### A visitor and a household

The address is the same and the answer differs.

| | Visitor | Household that finished setup |
|---|---|---|
| Candidates | Every event above | Those that pass `Ranking.ForCarousel`, the one filter behind Today's rows |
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

**Mocks** — [Visitor](../../../mocks/pages/event/default.html) · [Member](../../../mocks/pages/event/member.html) · [Short row](../../../mocks/pages/event/also-like-few.html) · [Long text](../../../mocks/pages/event/also-like-long.html) · [Loading](../../../mocks/pages/event/also-like-loading.html) · [Couldn’t load](../../../mocks/pages/event/also-like-error.html) · [Left out](../../../mocks/pages/event/also-like-none.html) · [Phone](../../../mocks/pages/event/phone.html)

**Design system** — [Similar events](../../../design-system/components/similar-events.html) · [Similar event card](../../../design-system/components/similar-card.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-344`](../../../specs/L2.md#l2-344-recommendations-endpoint) | `L1-036` | Anyone shall read up to fifteen recommendations for an event by its ID. |
| [`L2-318`](../../../specs/L2.md#l2-318-similar-events-engine) | `L1-036` | The engine shall score nearby upcoming events by fixed rules and keep variety. |
| [`L2-319`](../../../specs/L2.md#l2-319-reasons-for-a-similar-event) | `L1-036` | Each recommendation shall carry one short reason that says nothing about a household. |
| [`L2-320`](../../../specs/L2.md#l2-320-you-may-also-like) | `L1-036` | The event page shall show the recommendations as a carousel, in the server’s order. |
| [`L2-321`](../../../specs/L2.md#l2-321-loading-failure-and-nothing-to-show) | `L1-036` | The row shall load, fail and disappear without changing the rest of the page. |
| [`L2-322`](../../../specs/L2.md#l2-322-suggestions-for-a-visitor-and-for-a-household) | `L1-036` | A visitor’s row shall depend on the event alone, and a household’s shall have its personalisation applied first. |
| [`L2-323`](../../../specs/L2.md#l2-323-similar-events-privacy-speed-and-caching) | `L1-036` | The visitor’s answer shall be public, cached and fast. A household’s shall never be kept. |
| [`L2-324`](../../../specs/L2.md#l2-324-similar-events-layout-and-accessibility) | `L1-036` | The row shall work from 320 px to XL, by keyboard and screen reader, in both themes. |

## Diagrams

### System context

Anyone on an event page gets suggestions. A household gets its own.

![System context](diagrams/c4-context.png)

### Containers

The API answers from events it already holds in memory. Only a household's answer reads its record.

![Containers](diagrams/c4-container.png)

### Components

The engine sees events and nothing else. The household's rules are applied before it.

![Components](diagrams/c4-component.png)

### Class structure

One interface separates choosing events from serving them.

![Class structure](diagrams/class-structure.png)

### Behaviour — Suggest events to a visitor

The second visitor within a minute gets the same answer from memory.

![Behaviour — Suggest events to a visitor](diagrams/sequence-suggest-to-a-visitor.png)

### Behaviour — Hide a suggestion

The card leaves at once. The server then sends a row without it.

![Behaviour — Hide a suggestion](diagrams/sequence-hide-a-suggestion.png)
