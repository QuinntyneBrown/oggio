# Refresh Today

## Overview

The refresh brings the [Today design](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=ngDqcv14QctH82zpaY9pDm) to the family app ([issue 797](https://github.com/QuinntyneBrown/oggio/issues/797)). It keeps the answer at the top and moves browsing into the first screen.

Today's one or two picks become slim pick strips about 130 px tall, side by side from LG. A line under them names who the picks are for and links to Personalisation and Ahead. Two chip rows narrow what follows: a vibe row before a ranked **Top 10 for you this week** row, and a **When** row before the collection carousels. Every carousel uses tall 2:3 poster cards, with a heart to save and **⋯** for Not interested.

The page keeps its loading, failure, nothing-today and toast behaviour. The places to eat stay at the end.

![Component view](diagrams/c4-component.png)

## Description

### Pick strip

`PickStrip` (`og-pick-strip`) in `@oggio/components` takes one `Pick` and replaces `PickCard` on Today. It renders an `<article>` named by its `<h2>` title. The image link is 104 px tall and 88 px wide, 120 px from SM. The facts row reuses the clock, ticket and car icons and the existing time, price and travel text of `PickCard`. The add button is the existing `AddToPlansButton` with a `compact` input, which draws a 32 px pill inside a 44 px target and keeps every state of L2-240.

The **⋯** button opens a `role="menu"` panel 256 px wide. It holds the reason with "Why it fits:", the on-device rephrase button when `LanguageModel` allows it (L2-073), the verification line, and the items **See the listing ↗**, **Share**, **Save event** and **Not interested**. **Save event** and **Not interested** reuse `SaveEvent` and `NotInterestedButton`. The panel closes on Escape, on an outside press and after an item; focus returns to **⋯**. With reduced motion it fades only.

`Today` lays the strips out with CSS grid: one column below LG, two equal columns from LG, and one half-width column for a single pick. Nothing scrolls sideways, so the old `scrollIntoView` handler of the swipe strip goes away. The line under the picks joins the household's first names with `Intl.ListFormat('en-CA')` and reads the reach from `Day.travelLimit`, `Day.travelMode` and the household's area.

### Chips and filters

`ChipRow` (`og-chip-row`) renders a `role="group"` named by its `label` input, holding one `<button aria-pressed>` per option. Each chip is 36 px high inside a 44 px target. Below MD the row is one line with `overflow-x: auto` and runs to the screen edges; from MD it wraps. `dated` puts the date icon and "When" before the chips. `clearable` lets a second press on the chosen chip set the value to `null`.

`TodayFilters` is a service provided by `Today`. It holds `vibe` (`'all'` at first) and `when` (`null` at first) as signals, and exposes `keeps(event, today)`. An event is kept when the vibe is `'all'` or its `vibes` holds it, and when `when` is null or its local start date is today, on one of this weekend's dates, or within 7 days. `clear()` restores both. Nothing is stored.

The server works out the vibes. `Vibes.Of(Listing)` in `Oggio.Domain` maps the event's activities from `Personalisation.ActivitiesOf`: nature and festivals to `outdoors`; animals to `animals` and `outdoors`; arts and books to `creative`; museums, theatre and films to `culture`; music to `music`; sport and swimming to `active`. A price of 0 adds `free` and a minimum age of 2 or under adds `little`. Tags take no part. `CarouselCard` gains `Vibes`, which `TodayCarouselsController.Card` fills, and a catalogue-only event gets `[]` with `free` when its cost reads "Free".

### Top 10

`TodayTopController` answers `GET /api/today/top` with `TodayTop(CarouselCard[] Events)`. It reads `GetToday` for the household, then `Schedule.Options(family, events, travel, now, 7, catalog, listings.IsMerged)`. It takes every eligible outing of the seven days, drops today's picks, keeps one per listing ID, and orders by score, then start, then listing ID. With fewer than 3 it returns an empty list; otherwise the first 10 become cards. The card building of `TodayCarouselsController` moves into `CarouselCards`, which both controllers use, so a Top 10 card and a carousel card are the same shape. The response is `private, no-store`.

`TodayTop` (`og-today-top`) in `@oggio/today` reads `OutingsClient.top()` and renders one `EventCarousel` titled "Top 10 for you this week" with the note "Ranked for your household" and `ranked` set. `shown` keeps each card's rank from the full list and filters by `TodayFilters.vibe`. "See all" opens `/ahead`. The row is absent while empty, while Today has no picks, and while it loads.

### Poster carousels

`EventCarousel` keeps its inputs and its `ScrollRow` behaviour and changes its look. The title is an `h2` in the display face; "See all" is an underlined link at the right of the title line; the trailing "See all {n}" card goes. Each item is `calc((100% - gaps) / 2.2)` wide, `/ 3.25` from SM and `/ 5.25` from LG, with gaps of 12, 16 and 20 px. From MD a 40 px round button sits over each edge that has more to scroll, 38% down the row, and is removed at that end. The team's standard and wide sizes no longer change the look on Today.

`PosterCard` (`og-poster-card`) replaces `CarouselCard` inside `EventCarousel`. It draws the 2:3 image with 16 px corners, a "New" label when `score` is null, and, with `rank`, the numeral over the bottom-left corner in the display face with a 4 px cream stroke (`paint-order: stroke fill`), hidden from assistive technology. The image, title and two lines form one link to the event's page, whose name starts "{rank}. " when ranked. The heart and **⋯** sit outside the link. The heart calls `HouseholdRecordsClient.save({ listingId })`, moves through `saving` to `saved`, and on failure returns to `idle` with a toast. The hover scale uses `@media (prefers-reduced-motion: no-preference)`. `CarouselFilm` takes the poster shape with "Film · {rating}" in place of the price, and `CarouselPlace` keeps its facts at the poster's size.

`TodayCarousels` drops the visible "Everything else on today" heading, its count line and "That's today.". The heading stays as `.sr-only` and the count goes through `Announcement`. Each row is passed through `TodayFilters.keeps`; a row with no card left is hidden. With none left the section shows "Nothing in our collections matches that yet." and **Clear filters**. The rows keep the team's order.

![Class structure](diagrams/class-structure.png)

### Loading

While `GET /api/today` is pending, `TodayStatus` shows a heading-sized block, two 128 px strip blocks, the vibe chips and five 2:3 poster blocks (two below SM, three from SM). While the carousels are pending, `TodayCarousels` shows three rows of poster blocks.

![Narrow Today by vibe and day](diagrams/sequence-filter-by-vibe.png)

![Load the Top 10](diagrams/sequence-load-top-ten.png)

**Proposed design elements** — `PickStrip`, `ChipRow`, `PosterCard`, `TodayFilters`, `TodayTop`, `TodayTopController`, `CarouselCards`, `Vibes`, `CarouselCard.Vibes`, `OutingsClient.top()`.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [menu](../../../mocks/pages/today/menu.html) · [vibe](../../../mocks/pages/today/vibe.html) · [no-match](../../../mocks/pages/today/no-match.html) · [one](../../../mocks/pages/today/one.html) · [empty](../../../mocks/pages/today/empty.html) · [loading](../../../mocks/pages/today/loading.html) · [carousels-loading](../../../mocks/pages/today/carousels-loading.html) · [films](../../../mocks/pages/today/films.html) |

**Implementation references** — [today.html](../../../../frontend/projects/today/src/lib/today/today.html) · [today-carousels.ts](../../../../frontend/projects/today/src/lib/today-carousels/today-carousels.ts) · [event-carousel.ts](../../../../frontend/projects/components/src/lib/event-carousel/event-carousel.ts) · [carousel-card.ts](../../../../frontend/projects/components/src/lib/carousel-card/carousel-card.ts) · [TodayCarouselsController.cs](../../../../backend/src/Oggio.Api/Controllers/TodayCarouselsController.cs) · [Personalisation.cs](../../../../backend/src/Oggio.Domain/Personalisation.cs) · [design parity](../../../design-parity.md)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-033`](../../../specs/L2.md#l2-033-pick-strip) | `L1-008` | Each pick shall be a slim strip with its image, facts, title, venue, add button and **⋯**. |
| [`L2-034`](../../../specs/L2.md#l2-034-second-pick) | `L1-008` | The second pick shall be a strip the same as the first. |
| [`L2-236`](../../../specs/L2.md#l2-236-todays-picks) | `L1-008` | The picks shall stack below LG and sit side by side from LG, with the line under them. |
| [`L2-237`](../../../specs/L2.md#l2-237-pick-menu) | `L1-008` | **⋯** shall open the reason, verification, listing, Share, Save event and Not interested. |
| [`L2-136`](../../../specs/L2.md#l2-136-carousel-layout-and-scrolling) | `L1-027` | Every carousel shall be a row of poster cards with "See all" and edge chevrons. |
| [`L2-137`](../../../specs/L2.md#l2-137-carousel-poster-card) | `L1-027` | A poster card shall show the image, title, day and start, venue and price, with a heart and **⋯**. |
| [`L2-415`](../../../specs/L2.md#l2-415-vibe-and-date-chips-on-today) | `L1-027` | Vibe and date chips shall narrow the Top 10 and the carousels. |
| [`L2-416`](../../../specs/L2.md#l2-416-top-10-for-you-this-week) | `L1-008` | Today shall show the household's top 10 events of the week, ranked, with large numerals. |
