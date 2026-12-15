# See all of a carousel

## Overview

A carousel on Today holds at most 10 cards. When more events qualify, the carousel offers "All {n}" beside its title and a last card that reads "See all {n}". Both open the See all page of that carousel.

The See all page lists every qualifying event of one carousel in a grid, in the carousel's order. Today stays the active tab. A back link returns to Today at the scroll position the household left, with focus on the "All {n}" link of the same carousel.

A slug is the stable, server-made name of a carousel in a URL, for example `free-today`. The slug of a personal carousel names the template and a filled value index, never a person (L2-142).

## Description

The route `today/carousels/:slug` loads `CarouselPage` from `@oggio/today`. The route uses the existing `resume` guard, so a browser without a completed household leaves for Welcome or setup before any request (L2-076). The route title is "Today · Oggio" until the carousel title is known.

`OutingsClient.carousel(slug)` returns an `httpResource<CarouselPage>` for `GET /api/today/carousels/{slug}`. The response holds the title, note, size, count and up to 200 events.

`CarouselPage` maps the resource to four states.

| State | Condition | Rendering |
|---|---|---|
| Pending | No value and no error | Back link and 10 placeholder cards in the grid, in a region labelled "Finding events" |
| Failed | An error other than 404 | "We couldn’t load these events." and Try again, which calls `resource.reload()` |
| Nothing left | 404 | "Nothing left here today." and a "Back to Today" link |
| Ready | A value | Back link, title as the `<h1>`, note, "{n} events today" and the grid |

The API answers 404 when the carousel is paused, deleted, outside its dates or left with fewer than 3 qualifying events (L2-140 criterion 10). The page treats each of those cases the same way and invents no events.

The grid uses the `.event-grid` class: 2 columns below SM, 3 from SM, 4 from LG and 5 from XL. Each cell is a `CarouselCard`.

`TodayReturn.leave(slug)` runs when "All {n}" or "See all {n}" is activated. It stores `window.scrollY`, the slug and the current `CarouselDay`. The application router uses `scrollPositionRestoration: 'top'`, so `Today` restores the position itself. On a return, `TodayCarousels` renders the stored response at once, `TodayReturn.restore()` scrolls to the stored offset after the first render and focuses the link with the id `all-{slug}`. The restore runs once and clears the stored slug. A return to a carousel that no longer qualifies moves focus to the section heading.

Bottom navigation and the top navigation mark Today as current for every URL under `/today`.

**Proposed design elements** — `CarouselPage`, `OutingsClient.carousel`, `TodayReturn`, route `today/carousels/:slug`.

| Mock | States |
|---|---|
| See all | [default](../../../mocks/pages/today-carousel/default.html) · [close](../../../mocks/pages/today-carousel/close.html) · [empty](../../../mocks/pages/today-carousel/empty.html) · [error](../../../mocks/pages/today-carousel/error.html) · [favourites](../../../mocks/pages/today-carousel/favourites.html) · [free](../../../mocks/pages/today-carousel/free.html) · [loading](../../../mocks/pages/today-carousel/loading.html) · [together](../../../mocks/pages/today-carousel/together.html) |
| Today | [default](../../../mocks/pages/today/default.html) · [carousels-error](../../../mocks/pages/today/carousels-error.html) · [carousels-loading](../../../mocks/pages/today/carousels-loading.html) · [edge](../../../mocks/pages/today/edge.html) · [empty](../../../mocks/pages/today/empty.html) · [error](../../../mocks/pages/today/error.html) · [loading](../../../mocks/pages/today/loading.html) · [one](../../../mocks/pages/today/one.html) · [picks-only](../../../mocks/pages/today/picks-only.html) · [rephrased](../../../mocks/pages/today/rephrased.html) · [rephrasing](../../../mocks/pages/today/rephrasing.html) · [sample](../../../mocks/pages/today/sample.html) |

**Implementation references** — [app.routes.ts](../../../../frontend/projects/oggio/src/app/app.routes.ts) · [app.config.ts](../../../../frontend/projects/oggio/src/app/app.config.ts) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts) · [navigation.ts](../../../../frontend/projects/components/src/lib/navigation.ts) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-138`](../../../specs/L2.md#l2-138-see-all-of-a-carousel) | `L1-027` | The system shall list every qualifying event of one carousel at `/today/carousels/{slug}` with pending, failed and nothing-left states, and shall return to the same place on Today. |

<details>
<summary>L2-138: See all of a carousel · Gap in the spec baseline</summary>

1. Given "All {n}" or "See all {n}", when activated, then `/today/carousels/{slug}` opens with Today still the active tab, a "Today" back link, the carousel's title as the page heading, its note, and "{n} events today" ("{n} events this weekend" for the weekend carousel, L2-246).
2. Given the page, when it renders, then every qualifying event of the carousel shows as a card (L2-137) in the carousel's order, in a grid of 2 columns below SM, 3 from SM, 4 from LG and 5 from XL.
3. Given the request is pending, when the page renders, then placeholder cards in the same grid show and the region is labelled "Finding events".
4. Given the request fails, when the page renders, then "We couldn’t load these events." and "Try again" show, and retrying does not reload the page.
5. Given the carousel no longer exists, is paused, or has fewer than 3 qualifying events left, when the page opens, then it shows "Nothing left here today." and a "Back to Today" link, with no invented events.
6. Given the back link or the browser's Back, when used, then Today returns to the scroll position it was left at and focus goes to the carousel's "All {n}" link.
7. Given a personal carousel, including the saved-event and sitter carousels, when its page is opened in a browser without the household's cookie, then the route guard applies (L2-076) and no events are returned (L2-142). Its heading is the filled title, so the page title and the browser history entry carry it too (L2-142 criterion 7).

</details>

## Diagrams

### System context

A household member opens the whole of one carousel and returns to Today.

![System context — See all of a carousel](diagrams/c4-context.png)

### Containers

The page makes one request for one slug. The household cookie scopes the answer.

![Containers — See all of a carousel](diagrams/c4-container.png)

### Components

The guard runs before the page. `TodayReturn` connects the page back to the section on Today.

![Components — See all of a carousel](diagrams/c4-component.png)

### Class structure

The page state derives from one resource. The return service holds three values.

![Class structure — See all of a carousel](diagrams/class-structure.png)

### Behaviour — Open a carousel and return

Today stores its position before leaving and restores position and focus on return.

![Behaviour — Open a carousel and return — See all of a carousel](diagrams/sequence-open-and-return.png)

### Behaviour — Open a carousel that is gone

A slug that no longer qualifies returns 404. The page explains and offers the way back.

![Behaviour — Open a carousel that is gone — See all of a carousel](diagrams/sequence-nothing-left.png)
