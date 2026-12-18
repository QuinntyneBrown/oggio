# Find events

## Overview

Anyone can open Explore, choose an area and press **Find events**. Every upcoming event that Oggio has stored for that area appears on the same page, ready to search. No household or account is needed, and the browser talks only to Oggio.

An **event** is one dated occurrence in the database. A **source** is where Oggio got it. An **area** is a named group of places, such as Greater Toronto. An **area file** is the compressed answer that holds every upcoming event in one area.

Like every other surface since L2-370, Explore keeps every event until it ends. It also says when each one was last checked.

## Description

**One read, two views.** `PublicEventIndex` already keeps the approved sources in memory and reads a source again only when its revision changes. It now loads every approved source, whatever its age, and builds two views from the same data. The strict view is the one Today and Ahead use, unchanged. The second, `Upcoming`, comes from `Verification.Upcoming`. It keeps every event that has not ended and whose registration is open. Copies of one event from several sources collapse on the existing title, start and venue key. The most recently checked copy wins and lends its check time. An imported event counts even when a pick would need more evidence from its page. The index asks the database for changed revisions every 30 seconds while in use.

**Areas.** [catalog.json](../../../../backend/src/Oggio.Infrastructure/catalog.json) lists each area's key, name, time zone and places. The places already have coordinates there. An event belongs to an area when `Place.KilometresTo` puts it within 25 km of any of the area's places. A venue between two areas belongs to both. The index works this out once for each distinct venue position.

**Area files.** `AreaEvents` builds a file the first time an area is asked for and keeps it in the replica's memory, already compressed. Every ten seconds one request asks the index whether anything changed. A change builds the file again, and so does the passing of five minutes, so that ended events leave and new scores arrive. While one request builds, the others use the previous file for up to 20 seconds and then wait. A database failure leaves the previous file in use.

Sessions of one activity share their title, venue, link, price, ages, category, interests, source credit and check time. Each session adds its start and end, a short ID, and its score when it has one. A full event ID is 32 random bytes and does not compress, so a session carries the first 16 characters. `GET /api/scores/{id}` and [Share](../../share/share-an-event/README.md) accept them.

**Times that may be wrong.** A pick leaves out a library session on a day when a holiday probably closes the branch, and says "Check start time" when two sources disagree. Explore shows both events, and `check` in the answer says what the visitor should confirm: `opening hours` or `start time`. The card puts those words after the time.

| Address | Answer |
|---|---|
| `GET /api/events/areas` | The areas that have upcoming events, each with its key, name and count |
| `GET /api/events?area={key}` | The area's name, time zone, time of reading, count and events. An unknown area returns 404. |

Both are public facts and need no cookie. They are the only `/api` answers that may be cached. `Cache-Control: public, max-age=60` and an ETag let a browser or shared cache reuse them for a minute. An import therefore shows within two minutes: at most 30 seconds for the index, 20 for a build in progress and 60 for the cache.

**The page.** `Explore` loads the areas when it opens. **Find events** asks `EventsClient` for the chosen area's file, which checks every field before use. The result goes to `EventSearch`, the same component that shows Find outings in Ahead. It holds the search box, filters, order, on-device AI and the virtually scrolled list. Explore passes no home, so "Closest" and "Within 15 min" are left out and each card shows "Last checked {date}".

**Any length of time.** Ahead searches 7 or 30 days. An area file can reach years ahead, so `EventSearch` takes the number of days from the last event. A date without a year means the next one to come. "Day" is a date field. "Next month" ends with that month. An event stays in the results until it ends, not until it starts, because the visitor has no travel time to plan around.

**Films.** A film in theatres has no venue or start time ([Recommend theatrical openings](../../discovery/recommend-theatrical-openings/README.md)). It stays on Today.

| Mock | States |
|---|---|
| Explore | [default](../../../mocks/pages/explore/default.html) · [opening](../../../mocks/pages/explore/opening.html) · [chosen](../../../mocks/pages/explore/chosen.html) · [loading](../../../mocks/pages/explore/loading.html) · [results](../../../mocks/pages/explore/results.html) · [filters](../../../mocks/pages/explore/filters.html) · [no-results](../../../mocks/pages/explore/no-results.html) · [error](../../../mocks/pages/explore/error.html) · [unavailable](../../../mocks/pages/explore/unavailable.html) · [empty](../../../mocks/pages/explore/empty.html) · [edge](../../../mocks/pages/explore/edge.html) |

**Implementation references** — [AreaEvents.cs](../../../../backend/src/Oggio.Application/Areas/AreaEvents.cs) · [EventsController.cs](../../../../backend/src/Oggio.Api/Controllers/EventsController.cs) · [PublicEventIndex.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/PublicEventIndex.cs) · [Verification.cs](../../../../backend/src/Oggio.Domain/Verification.cs) · [Place.cs](../../../../backend/src/Oggio.Domain/Place.cs) · [events-client.ts](../../../../frontend/projects/api/src/lib/events-client.ts) · [events.ts](../../../../frontend/projects/api/src/lib/events.ts) · [explore.ts](../../../../frontend/projects/oggio/src/app/explore/explore.ts) · [event-search.ts](../../../../frontend/projects/forecast/src/lib/event-search/event-search.ts) · [event-index.ts](../../../../frontend/projects/forecast/src/lib/search/event-index.ts) · [search-results.ts](../../../../frontend/projects/forecast/src/lib/search-results/search-results.ts)

**Acceptance tests** — [AreaEventsTests.cs](../../../../backend/tests/Oggio.Tests/AreaEventsTests.cs) · [explore.spec.ts](../../../../frontend/e2e/specs/explore.spec.ts) · [explore-reflow.spec.ts](../../../../frontend/e2e/specs/explore-reflow.spec.ts) · [event-index.spec.ts](../../../../frontend/projects/forecast/src/lib/search/event-index.spec.ts) · [events.spec.ts](../../../../frontend/projects/api/src/lib/events.spec.ts)

### Alternatives considered

- **Search on the server.** Each keystroke would send the visitor's words to Oggio and wait for an answer. One download of at most 1 MB keeps the search private and instant.
- **Keep the 48-hour limit Today once had.** Imported events are checked once, so they would vanish after two days. Saying when an event was last checked is honest and keeps it findable. Today, Ahead and Oggio Admin dropped that limit too (L2-370).
- **Ask the visitor for a source.** Nobody looking for something to do knows or cares which publisher listed it.

### Delivery slices

1. The second view, the areas and the two addresses, with service tests ([#516](https://github.com/QuinntyneBrown/oggio/issues/516)).
2. `EventSearch` shared by Ahead and Explore, and the new page ([#519](https://github.com/QuinntyneBrown/oggio/issues/519)).
3. The outside connections and the code behind them go ([#520](https://github.com/QuinntyneBrown/oggio/issues/520)).
4. The release check and the load test use these addresses, and a time that may be wrong says so ([#521](https://github.com/QuinntyneBrown/oggio/issues/521)).

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-281`](../../../specs/L2.md#l2-281-choose-an-area-and-find-events) | `L1-032` | Explore shall offer one area list and a "Find events" button, and show all the area's events on the same page. |
| [`L2-282`](../../../specs/L2.md#l2-282-everything-in-the-database) | `L1-032` | The results shall hold every stored event in the area from an approved source until it ends, however far ahead it is and whenever it was last checked. |
| [`L2-283`](../../../specs/L2.md#l2-283-search-an-areas-events) | `L1-032` | Search, filters and order shall work on the device over every loaded event. Each card shall say when the event was last checked. |
| [`L2-284`](../../../specs/L2.md#l2-284-speed-and-caching-of-event-searches) | `L1-032` | An area with 25,000 events shall download in at most 1 MB compressed, and both addresses shall be public and cacheable for 60 seconds. |
| [`L2-062`](../../../specs/L2.md#l2-062-honest-times) | `L1-013` | A time that is missing, unlisted or possibly wrong shall say so. |
| [`L2-076`](../../../specs/L2.md#l2-076-route-guard) | `L1-017` | `/explore` shall work without a household. |

## Diagrams

### System context

The visitor needs only Oggio. Publishers are read by a scheduled job, never by the visitor's browser.

![System context — Find events](diagrams/c4-context.png)

### Containers

The browser downloads an area once. The search worker answers every search after that.

![Containers — Find events](diagrams/c4-container.png)

### Components

`AreaEvents` turns the shared index into one compressed file for each area.

![Components — Find events](diagrams/c4-component.png)

### Class structure

`KnownEvent` pairs an event with its most recent check. The strict view keeps plain listings.

![Class structure — Find events](diagrams/class-structure.png)

### Behaviour — Find events in an area

The second visitor in a minute gets the same file without any work on the server.

![Behaviour — Find events in an area — Find events](diagrams/sequence-find-events.png)

### Behaviour — Show an imported event

A changed revision rebuilds the files. Nobody has to restart or purge anything.

![Behaviour — Show an imported event — Find events](diagrams/sequence-show-an-import.png)
