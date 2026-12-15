# Scroll through outing results

## Overview

Find outings lists every outing that fits the household in the next 7 or 30 days. Until now the list showed 8 cards and a "Show more ({n} left)" button that added 8 more each time. A 30-day period in a large city holds hundreds of matches, so reaching the end took dozens of presses.

This feature replaces the button with one continuous list that is **virtually scrolled**. Every match is part of the list and the page's scrollbar covers all of them. Only the rows near the screen hold cards. Empty spacers reserve the height of the other rows.

A **row** is one line of the results grid: as many cards as there are columns. The **window** is the run of rows from one screen height above the visible part of the list to one screen height below it. A **spacer** is a full-width, hidden list item that stands in for a run of rows outside the window.

The list scrolls with the page, as before. There is no inner scroll box, so the sidebar, header, filters and the page's own scrolling behave as they did with the button.

## Description

`SearchResults` (`search-results.ts`) keeps its inputs: the loaded `events`, the ordered `ids` from the search worker, the `search` state and the `travel` mode. `Discover` is unchanged.

**Columns.** The old grid used `repeat(auto-fit, minmax(min(100%, 21rem), 1fr))`. The browser chose the column count, so the component could not tell which cards share a row. The component now computes the same count itself, `max(1, floor((width + gap) / (21 rem + gap)))`, from the list's width, its row gap and the root font size. It writes the count to the `--columns` custom property, and the grid uses `repeat(var(--columns), minmax(0, 1fr))`. A `ResizeObserver` on the list and the window `resize` event trigger a new measurement.

**Row heights.** Cards vary in height with title and venue length. `heights` holds the measured height of each row, indexed by row. It is a `linkedSignal` of the search, the ids and the column count, so a new search or a new column count starts again from no measurements. A row that has not been measured uses the average of the measured rows, or 330 px before any row has been measured. `offsets[i]` is the top of row `i` within the list, and each row adds its height plus the row gap.

**Window.** `viewport` holds the list's top relative to the screen and the screen height. The window starts at the first row whose bottom is below `-top - height` and ends at the first row whose top is below `-top + 2 × height`. It never holds more than 17 rows, so a very tall screen cannot render the whole list. With up to 3 pinned rows at 3 columns, that caps the page at 60 cards. A window always holds at least one row.

**Focus.** `focused` holds the id of the outing whose card contains keyboard focus. `focusin` on the list sets it and `focusout` to a target outside the list clears it. The focused card's row and its neighbours are always rendered, wherever the window is. The card therefore keeps focus when the page scrolls it away or when results update around it, and Tab or Shift+Tab reaches the next card in order. The browser scrolls that card into view, and the window follows.

**Rendering.** `rendered` is the sorted set of rows in the window plus the pinned rows. `visible` walks the rows in order. It emits a card entry for each id in a rendered row, and one spacer for each run of rows in between. A spacer's height is `offsets[to] - offsets[from] - gap`, because the grid adds the gap after the spacer itself. Spacers are `li` elements with `aria-hidden="true"` and `grid-column: 1 / -1`, so assistive technology never reads them. Each card's list item carries `aria-posinset` (its position among all matches) and `aria-setsize` (the number of matches), so a screen reader announces "3 of 196".

**Measurement.** An `afterRenderEffect` read phase runs after every change of `visible`. It reads the column count first and returns early when it changed, because rows regroup on the next render. Otherwise it reads the height of the first card of each rendered row, stores changed heights, and reads the list's top and the screen height. Its writes are guarded by tolerance checks and done in `untracked`, so measurement settles in one or two frames rather than looping.

**Scrolling.** `document:scroll` and `window:resize` host listeners call `schedule`. It coalesces work into one `requestAnimationFrame` and calls `measure`. A scroll changes `viewport` only, so it costs one layout read and a render of the rows that enter or leave the window. Scrolling makes no network request and sends nothing off the device.

| Situation | Rendered cards |
|---|---|
| 10 matches, any width | All of them, no spacers |
| 2,000 matches, 390 × 844, 1 column | About 8 rows: up to 8 cards |
| 2,000 matches, 1440 × 900, 3 columns | About 9 rows: up to 27 cards |
| Card focused at row 0, scrolled to row 600 | The window, plus rows 0 and 1 |

**Implementation references** — [search-results.ts](../../../../frontend/projects/forecast/src/lib/search-results/search-results.ts) · [search-results.html](../../../../frontend/projects/forecast/src/lib/search-results/search-results.html) · [search-results.scss](../../../../frontend/projects/forecast/src/lib/search-results/search-results.scss) · [search-results.spec.ts](../../../../frontend/projects/forecast/src/lib/search-results/search-results.spec.ts) · [discovery.spec.ts](../../../../frontend/e2e/specs/discovery.spec.ts)

**Mocks** — [Find outings](../../../mocks/pages/ahead/outings.html) · [Find outings, scrolled](../../../mocks/pages/ahead/outings-scrolled.html) · **Design system** — [Outing list](../../../design-system/components/outing-list.html)

### Alternatives considered

- **Keep the button and load bigger batches.** Fewer presses, but the page still grows without limit and every card stays in the page.
- **Infinite scroll that only appends.** No button, but after a long scroll every card is in the page, and the scrollbar does not show the length of the list.
- **Angular CDK `cdk-virtual-scroll-viewport`.** It needs its own scroll box and a fixed item size. Cards vary in height and lay out in 1 to 3 columns, and an inner scroll box would change how the page scrolls on phones. It would also add a dependency for one list.

### Delivery slices

1. Computed columns and measured rows in `SearchResults`, with the window and spacers, with unit tests.
2. Focus pinning and `aria-posinset` / `aria-setsize`, with unit tests.
3. Remove "Show more" from component and browser tests. Add a 400-outing browser test for the card limit, focus and Tab order.
4. Mocks, test plan and this design.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-112`](../../../specs/L2.md#l2-112-scroll-through-every-outing) | `L1-009` | Find outings shall list every match in one virtually scrolled list with no "Show more" control. Only rows near the screen shall hold cards. Space for the rest shall be reserved. Focused cards shall stay in the page. Each card shall announce its position and the total. |
| [`L2-041`](../../../specs/L2.md#l2-041-next-7-days) | `L1-009` | Opening all outings exposes local text, time, date, topic, cost and distance filters. The results of those filters are what this list scrolls through. |

## Diagrams

### System context

The household member scrolls and tabs through outings inside Oggio. No external system takes part.

![System context — Scroll through outing results](diagrams/c4-context.png)

### Containers

The web app loads listings from the API once per period, and the search worker orders the ids. Scrolling stays inside the web app.

![Containers — Scroll through outing results](diagrams/c4-container.png)

### Components

`Discover` passes the ordered ids to `SearchResults`. `SearchResults` reads the browser's layout and renders `ListingSource` only for the cards in the page.

![Components — Scroll through outing results](diagrams/c4-component.png)

### Class structure

Every derived value is a signal. The template renders `visible`: card entries and spacers.

![Class structure — Scroll through outing results](diagrams/class-structure.png)

### Behaviour — Scroll the results

New results reset the measurements. Scrolling moves the window in one frame. Keyboard focus pins its row.

![Behaviour — Scroll the results — Scroll through outing results](diagrams/sequence-scroll-the-results.png)
