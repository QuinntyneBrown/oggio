# Browse today's carousels

## Overview

Today presents one or two picks. The browse section sits under the picks and lists every other event that is on today and suits the household. Its heading reads "Everything else on today".

A carousel is a titled row of event cards that scrolls sideways. The Oggio team defines the carousels in Oggio Admin. The API decides which of them qualify for a household (L2-140). The section shows the qualifying carousels in the team's order.

The section loads after the picks. The picks stay usable while the carousels are pending, and a carousel failure never replaces the picks. The section is absent when no carousel qualifies, on a quiet day (L2-035) and beside a Development sample pick (L2-052).

## Description

`TodayCarousels` is a new component in `@oggio/today` with the selector `og-today-carousels`. `Today` renders it after the pick grid and Coming up, outside the two-column grid, so the section spans the page width. `Today` renders it only when the day resource holds a value with at least one pick and no pick is a Development sample.

`OutingsClient.carousels(ready)` returns an `httpResource<CarouselDay>` for `GET /api/today/carousels`. The request URL is `undefined` until `ready()` is true, so the browser requests the picks first (L2-151 criterion 2). The parser rejects a response without a numeric `total` and a `carousels` array.

`TodayCarousels` maps the resource to four states.

| State | Condition | Rendering |
|---|---|---|
| Pending | No value and no error | Heading and three placeholder carousels in a group labelled "Finding more for today" with `aria-busy="true"`, then "Finding more for today…" on screen only, as the group already says it |
| Failed | The resource reports an error | Heading, then an `og-empty-state` with the `alert` input: "We couldn’t load the rest of today.", "Your picks above are fine." and a Try again button that calls `resource.reload()` |
| Empty | `carousels` is empty | Nothing. The component renders no heading |
| Ready | One or more carousels | Heading, count line, one `EventCarousel` per entry, end line and the Ahead link |

The placeholder draws one wide and two standard carousels. Each blank card is an `og-skeleton` in a box of the card's own width and ratio, so a real card arrives where its blank was. The section follows the picks in document order, so its arrival does not move them (L2-139 criterion 4).

`browseSummary(total, limit, mode)` builds the count line: "64 more events within a 25-minute drive" or "1 more event within a 20-minute walk". The value of `total` comes from the API, which counts an event in two carousels once. `TodayCarousels` passes the same sentence to `Announcement` once per load.

`TodayReturn` is a root service that keeps the last `CarouselDay`, the window scroll offset and the slug of the opened carousel. `TodayCarousels` seeds its view from `TodayReturn` on a return from the See all page (L2-138 criterion 6) and still revalidates through the resource.

The source credit of L2-061 appears once under the end line. `TodayCarousels` reads the distinct `provider` values of the cards and renders one `ListingSource` line per licence.

The visual comparison fixture in `frontend/e2e/fixtures/visual.ts` currently removes the browse section from the Today mock. The implementation deletes that exclusion with the first carousel.

The `@oggio/components` library carries no unit tests. The catalog (`npm run test:catalog`) checks `EventCarousel` and `CarouselCard`. `TodayCarousels` belongs to `@oggio/today` and has a Vitest specification and a Playwright specification.

**Proposed design elements** — `TodayCarousels`, `OutingsClient.carousels`, `CarouselDay`, `browseSummary`, `TodayReturn`.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [carousels-error](../../../mocks/pages/today/carousels-error.html) · [carousels-loading](../../../mocks/pages/today/carousels-loading.html) · [edge](../../../mocks/pages/today/edge.html) · [empty](../../../mocks/pages/today/empty.html) · [error](../../../mocks/pages/today/error.html) · [loading](../../../mocks/pages/today/loading.html) · [one](../../../mocks/pages/today/one.html) · [picks-only](../../../mocks/pages/today/picks-only.html) · [rephrased](../../../mocks/pages/today/rephrased.html) · [rephrasing](../../../mocks/pages/today/rephrasing.html) · [sample](../../../mocks/pages/today/sample.html) |

**Implementation references** — [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts) · [today.html](../../../../frontend/projects/today/src/lib/today/today.html) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts) · [visual.ts](../../../../frontend/e2e/fixtures/visual.ts) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-135`](../../../specs/L2.md#l2-135-carousels-on-today) | `L1-027` | Today shall show the section "Everything else on today" under the picks with the real event count, the team's order and an end line, and shall omit it when no carousel qualifies. |
| [`L2-139`](../../../specs/L2.md#l2-139-carousel-loading-and-failure) | `L1-027` | The carousel section shall load after the picks without moving them, and shall fail on its own with a retry that requests only the carousels. |

<details>
<summary>L2-135: Carousels on Today · Gap in the spec baseline</summary>

1. Given at least one carousel qualifies for the household (L2-140), when Today renders with picks, then a section headed "Everything else on today" follows the picks strip (L2-236), across the full width of the page. The saved-event, sitter and weekend carousels (L2-244 to L2-246) sit among the others in the order the team set.
2. Given the section, when it renders, then the line under its heading states the real number of distinct events in it and the household's limit: "64 more events within a 25-minute drive", "1 more event within a 20-minute walk". An event in several carousels counts once. The weekend carousel (L2-246) holds events of other days, so its events are not counted in this line.
3. Given the carousels, when they render, then they appear in the order the Oggio team set (L2-146), each under its own heading, and the section ends with "That’s today." and a "See the week ahead" link to Ahead.
4. Given no carousel qualifies, when Today renders, then the section and its heading are absent and the picks look as they do in L2-236 and L2-237.
5. Given the nothing state (L2-035), when Today renders, then no carousel shows: every event that could fill one failed the same checks as the picks.
6. Given a Development sample pick (L2-052), when Today renders, then no carousel shows.

</details>

<details>
<summary>L2-139: Carousel loading and failure · Gap in the spec baseline</summary>

1. Given the picks have loaded, when the carousels are still being requested, then the picks are shown and usable, and the section shows its heading over three placeholder carousels labelled "Finding more for today", the first of them wide. Their cards have the size and spacing of the real ones, and "Finding more for today…" shows under them.
2. Given the carousel request fails, when Today renders, then the picks stay, and the section shows "We couldn’t load the rest of today." and "Your picks above are fine." with "Try again", which retries only the carousels.
3. Given Today itself is loading or failed (L2-037), when it renders, then no carousel section or second message shows.
4. Given the carousels arrive, when they replace the placeholders, then the picks above do not move, and the number of events is announced once (L2-088).
5. Given one carousel's image fails to load, when the card renders, then the brand illustration takes its place and the card stays usable.

</details>

## Diagrams

### System context

A household member browses the remaining events of the day. The Oggio team decides which carousels exist.

![System context — Browse today's carousels](diagrams/c4-context.png)

### Containers

The family web application requests the picks first and the carousels second. Both requests carry the household cookie.

![Containers — Browse today's carousels](diagrams/c4-container.png)

### Components

`Today` owns the picks. `TodayCarousels` owns the second request and its four states.

![Components — Browse today's carousels](diagrams/c4-component.png)

### Class structure

The section consumes one response type. The count line is a pure function of that response.

![Class structure — Browse today's carousels](diagrams/class-structure.png)

### Behaviour — Load the section

The carousels request starts only after the picks resolve. The count is announced once.

![Behaviour — Load the section — Browse today's carousels](diagrams/sequence-load-the-section.png)

### Behaviour — Retry the carousels

A failed carousels request leaves the picks in place. Try again repeats only that request.

![Behaviour — Retry the carousels — Browse today's carousels](diagrams/sequence-retry-the-carousels.png)
