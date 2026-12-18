# Fill today's carousels

## Overview

The carousels API turns the team's carousel definitions into the carousels of one household for today. A definition names a kind and how the carousel is filled. One deployment setting controls visibility across all four sources, including published collections.

A carousel has exactly one kind. An editorial carousel, labelled "Hand-picked" in Oggio Admin, holds the events an admin chose. An automatic carousel applies one rule from a fixed list to the catalogue. A personal carousel applies one signal from a fixed list to the household's answers (L2-142).

With visibility rules on, an event qualifies when it passes the exclusion rules of L2-044 for the household and today, and is not one of today's picks. A carousel qualifies when it is live, inside its dates and holds at least 3 qualifying events.

The result is deterministic. The same household, catalogue, definitions and clock produce the same response. No random choice and no model call takes part.

## Description

### Visibility and links (L2-368)

`TodayCarouselsController` uses one read for the list and the slug route. Both require a completed household. Read `Carousels:ApplyVisibilityRules` once per request. Missing means false. With rules off, `AdminCarousels.Live` checks publication alone. Rank the published catalogue across dates without eligibility checks. Preserve each source predicate and its order, including collection combination without duplicates. Expand personal templates only from the requesting household. Without an applicable signal use an empty row and a generic title. No change to recommendation or storage.

The list returns ten cards per row with a full count and distinct total. The detail route returns the full ordered list. The unfiltered mode marker lets Today and the grid use neutral counts and calendar dates. Fetch rows even on a quiet day. Keep empty headings and omit their controls. For both modes `CollectionPages.Events` supplies the first published slug in selected order. A native heading link opens that public page. All still opens the grid. No slug means plain text. Never send private source IDs, draft slugs or household answers as metadata.

A published event without a feed listing can still appear in hand-picked and matching automatic rows. Return its published cost and a null travel time. Render a static card because it has no event page or route for travel estimates.

The admin preview uses the same setting, publication checks and source limits. With rules off it explains that all published matches show. Automatic distances and personal examples continue to use a fictional family. [Design](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=hBCdjW6DT6gjc4aJn23Vs3) · [Today](../../../mocks/pages/today/live.html) · [Grid](../../../mocks/pages/today-carousel/live.html) · [Admin](../../../mocks/pages/admin-carousel/live.html).

### Original filtered design

`OutingsController` gains two actions. `GET api/today/carousels` sends `GetTodayCarousels(Id)`. `GET api/today/carousels/{slug}` sends `GetCarousel(Id, Slug)` and returns 404 for `null`. Both actions resolve the household through `HttpContext.Require()`, so a missing cookie or an unfinished setup follows L2-011 and L2-068. Both set `Cache-Control: private, no-store`.

`GetTodayCarouselsHandler` reads the household, the listings and the live definitions. It calls `Schedule.Options(family, events, travel, now, 1, catalog, merged)`, which already yields the eligible outings of the day after the exclusion rules and the plan checks. It calls `Ranking.Recommend` on the same list to learn today's picks. It passes both to `CarouselLineup.Build`.

`CarouselLineup` is a static class in `Oggio.Application.Outings`. `Build` performs these steps in order.

1. Remove today's picks from the eligible outings, by `Verification.Key`.
2. Keep the definitions that are live and inside `ShowFrom` and `ShowUntil` for the household's local date, in the team's order.
3. Expand each personal definition into zero to three carousels through `PersonalCarousels.Expand` (L2-142). The saved-event and sitter signals are designed in [Fill the saved-event and sitter carousels](../fill-saved-and-sitter-carousels/README.md); the sitter carousel switches the children's age rules off (L2-044 criterion 7).
4. Fill each carousel: `EventIds` for an editorial carousel, `CarouselRules.Apply` for an automatic one.
5. Order ties by earlier start, then by lower listing ID.
6. Drop a carousel with fewer than 3 events. Keep the first 15 carousels.
7. Cut each carousel to 10 cards and keep the real number in `Count`.
8. Set `Total` to the number of distinct listing IDs of today across the kept carousels; the weekend carousel's events are not counted (L2-246 criterion 8).

`CarouselRules` holds the fixed list of L2-141. Each `CarouselRule` value maps to one predicate and one order.

| Rule | Predicate | Order |
|---|---|---|
| `ThisMorning` | Local start before 12:00 | Start |
| `ThisAfternoon` | Local start 12:00 to 16:59 | Start |
| `ThisEvening` | Local start 17:00 or later | Start |
| `Free` | `Price` is 0 | Minutes, nearest first |
| `CloseToHome` | `Minutes` of 15 or less | Minutes, nearest first |
| `NewOnOggio` | First seen in the last 24 hours | First seen, newest first |
| `FamilyFavourites` | Oggio score of 85 or more | Score, highest first |
| `ThisWeekend` | Local start on the coming Saturday or Sunday, judged for that day (L2-246) | Ranking score, then start |

`ThisWeekend` is the one rule over other days; [Show the weekend carousel](../show-the-weekend-carousel/README.md) designs it.

A time-of-day rule returns nothing once the household's local time passes the end of its window. `Listing` carries no first-seen instant today; the discovery store shall add `FirstSeenAt` when a listing key first appears. The Oggio score reader comes from the score design (L2-124) and is `<TO SUPPLY>`; `CarouselLineup` receives scores as a dictionary keyed by listing ID and treats a missing score as no score.

`ICarousels` is a new port in `Oggio.Application` with one method, `Task<CarouselDefinition[]> Live(CancellationToken)`. `StoredCarousels` in `Oggio.Infrastructure` implements it. It reads the `AdminDocument` row with the ID `carousels` without tracking and returns the live definitions in order. The read happens on every request, so a publish, pause or edit reaches a household on its next request (L2-146 criterion 4).

The response records carry no kind, rule, signal, admin name or AI reason (L2-140 criterion 8). `EventCardDto` maps a `RankedOuting` to the listing ID, title, venue, start, minutes, mode, price, image path, URL and score.

`GetCarouselHandler` runs the same lineup for one slug without the 10-card cut and returns at most 200 events.

The rate limiter partitions both endpoints by household at 120 requests a minute (L2-150 criterion 8). The response-time test of L2-097 gains a carousels case: 50 feeds of 500 listings, 20 live carousels, 200 calls and a p95 of at most 400 ms. `CarouselLineup.Build` runs in memory over the one eligible list that `Schedule.Options` produces, so the endpoint adds one row read to the cost of `GET /api/today`.

`CarouselLineupTests` in `Oggio.Tests` covers each rule, each cap, the tie order and the two-call determinism check.

**Proposed design elements** — `GetTodayCarousels`, `GetCarousel`, `CarouselLineup`, `CarouselRules`, `CarouselDefinition`, `ICarousels`, `StoredCarousels`, `CarouselDayDto`.

**Implementation references** — [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs) · [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [GetTodayHandler.cs](../../../../backend/src/Oggio.Application/Outings/GetToday/GetTodayHandler.cs) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [RankedOuting.cs](../../../../backend/src/Oggio.Domain/RankedOuting.cs) · [Verification.cs](../../../../backend/src/Oggio.Domain/Verification.cs) · [AdminDocument.cs](../../../../backend/src/Oggio.Infrastructure/AdminDocument.cs) · [IListings.cs](../../../../backend/src/Oggio.Application/IListings.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-368`](../../../specs/L2.md#l2-368-visibility-and-collection-links-on-today) | `L1-027` | Show live sources by default and link collection headings in either mode. |
| [`L2-140`](../../../specs/L2.md#l2-140-carousel-eligibility-and-the-carousels-api) | `L1-027` | The carousels API shall return only events that pass every exclusion rule, shall leave out today's picks, shall cap cards and carousels and shall give identical answers for identical inputs. |
| [`L2-141`](../../../specs/L2.md#l2-141-how-each-kind-of-carousel-is-filled) | `L1-027` | Each carousel shall have one kind and shall be filled from the admin's list, one fixed rule or one fixed signal, in the order that kind defines. |
| [`L2-151`](../../../specs/L2.md#l2-151-carousel-performance) | `L1-027` | The carousels endpoints and pages shall meet the stated response-time, paint, layout-shift and bundle budgets. |

<details>
<summary>L2-140: Carousel eligibility and the carousels API · Gap in the spec baseline</summary>

1. Given `GET /api/today/carousels` with a completed household's cookie, when it returns, then every event in it passes every exclusion rule of L2-044 for that household and today, and neither of today's picks (L2-047) is in it. The weekend carousel is the one exception: its events are judged for their own day (L2-246 criterion 3). The sitter carousel is the other: the children are not going, so the rules about a child's age do not apply to it (L2-245 criterion 4).
2. Given a live carousel with fewer than 3 qualifying events for the household, when the response is built, then the carousel is left out.
3. Given a carousel with more than 10 qualifying events, when returned, then it holds the first 10 in its order (L2-141) and `count` gives the real total.
4. Given more than 15 carousels qualify, when returned, then the first 15 in the team's order are returned.
5. Given the same household, catalogue, carousel definitions and clock, when the endpoint is called twice, then both responses are identical. No random or model-made choice takes part.
6. Given an event that fits several carousels, when returned, then it may appear in each of them, and `total` counts it once.
7. Given `GET /api/today/carousels/{slug}`, when it returns, then it holds every qualifying event of that carousel in order, at most 200, under the same rules.
8. Given each carousel in a response, when inspected, then it carries a slug, title, note, size, count and its cards, and each card carries the listing ID, title, venue, start, travel minutes and mode, price, image path, listing URL and score. It carries no kind, rule, admin name, AI reason or editorial metadata.
9. Given a household that has not finished setup, or no cookie, when either endpoint is called, then the response follows L2-011 and L2-068 and holds no events.
10. Given a paused, draft or deleted carousel, or one outside its dates (L2-144), when either endpoint is called, then it is absent, and its slug returns 404.

</details>

<details>
<summary>L2-141: How each kind of carousel is filled · Gap in the spec baseline</summary>

1. Given an automatic carousel, when it is filled, then its rule is one of: "This morning" (starts before 12:00), "This afternoon" (12:00 to 16:59), "This evening" (17:00 or later), "Free" (price is free, nearest first), "Close to home" (travel of 15 minutes or less, nearest first), "New on Oggio" (first seen in the last 24 hours, newest first) and "Family favourites" (Oggio score of 85 or more, highest first) and "This weekend" (starts on the coming Saturday or Sunday, L2-246, highest ranking score first). Time rules order by start time.
2. Given a time-of-day rule, when the household's local time is past the end of its window, then the carousel is left out. The same holds for "This weekend" on a Sunday (L2-246 criterion 2).
3. Given an editorial carousel, when it is filled, then only the chosen events that are on today and qualify for the household appear, in the admin's order. Events for other days stay in the carousel and appear on their day.
4. Given two events tie in an order, when returned, then the earlier start comes first, then the lower listing ID.
5. Given a personal carousel, when it is filled, then every event in it matches the signal (L2-142) and the order is the household's ranking score.
6. Given a new rule or signal is needed, when the team asks for it, then it is added to the fixed list in code with its own tests. Admins choose from the list and cannot write a rule here. A collection can have a written one (L2-328), and a carousel can take its events from that collection (L2-331).

</details>

<details>
<summary>L2-151: Carousel performance · Gap in the spec baseline</summary>

1. Given 50 feeds with 500 listings each, 20 live carousels and a warm database, when `GET /api/today/carousels` is called 200 times, then the server-side p95 is at most 400 ms, and `GET /api/today` keeps its budget (L2-097).
2. Given Today, when it loads, then the picks are requested and painted first and the carousels are requested without blocking them. The Largest Contentful Paint budget of L2-099 holds with 15 carousels.
3. Given carousel images, when Today renders, then only the images of carousels in or near the viewport are requested, each has a fixed aspect ratio so nothing shifts, and the layout-shift budget of L2-099 holds.
4. Given the family bundle, when carousels are added, then the budgets of L2-098 still hold.
5. Given `/carousels` with 30 carousels, when it is requested, then the server-side p95 is at most 300 ms.
6. Given the nightly suggestion step, when it runs, then it finishes inside the discovery window (L2-100), and a failure in it does not fail discovery or scoring.

</details>

## Diagrams

### System context

The API serves the household. The definitions come from the Oggio team.

![System context — Fill today's carousels](diagrams/c4-context.png)

### Containers

One API serves both hosts. The public host reads definitions and never writes them.

![Containers — Fill today's carousels](diagrams/c4-container.png)

### Components

The handler gathers four inputs. `CarouselLineup` is pure and holds every rule of L2-140 and L2-141.

![Components — Fill today's carousels](diagrams/c4-component.png)

### Class structure

A definition is what the team saved. A day is what one household receives.

![Class structure — Fill today's carousels](diagrams/class-structure.png)

### Behaviour — Build the carousels of a household

The handler reuses the eligible list of Today. The lineup removes the picks, fills, caps and counts.

![Behaviour — Build the carousels of a household — Fill today's carousels](diagrams/sequence-build-the-carousels.png)
