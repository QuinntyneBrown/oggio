# Scroll an event carousel

## Overview

An event carousel is a labelled region with a heading, an optional note and one list of event cards. The list scrolls sideways inside the carousel. The page does not scroll sideways.

A carousel has one of two sizes. A standard carousel uses 4:3 images on cards 148 px wide, or 172 px from SM. A wide carousel uses 16:10 images on cards 248 px wide, or 280 px from SM. The Oggio team chooses the size per carousel.

An event card is one link to the original listing. It shows the image, the start time, the travel time, the price, the title and the venue. A free event carries a "Free" label on the image. An event with an Oggio score carries the small score mark.

The same carousel and card render in the Oggio Admin preview (L2-144), where the card is not a link.

## Description

`EventCarousel` and `CarouselCard` are new components in `@oggio/components`. The library already exports `EventCard`, which wraps a pick. `CarouselCard` is a separate component because a carousel event has no reason text and no confidence. Both components use the classes of the design-system pages [Event carousel](../../../design-system/components/event-carousel.html) and [Event card](../../../design-system/components/event-card.html).

`EventCarousel` (`og-event-carousel`) takes one `TodayCarousel`. It renders a `<section>` labelled by an `<h3>`, the note, the "All {n}" link, two scroll buttons and a `<ul>` track. The "All {n}" link and the trailing "See all {n}" card render only when `count` exceeds `cards.length`.

The track uses CSS only for layout: `overflow-x: auto`, `scroll-snap-type: x mandatory` and `scroll-snap-align: start` on each item. Below MD the track bleeds to both screen edges through the `--carousel-bleed` custom property, and `scroll-padding-inline` aligns the first card with the page margin.

The scroll buttons render from MD. Each draws a 32 px circle inside its 44 px target, level with the title. `EventCarousel.scrollBy(direction)` moves the track by 80% of its client width. It passes `behavior: 'smooth'` unless `(prefers-reduced-motion: reduce)` matches. A `scroll` listener with a passive option sets `atStart` and `atEnd`, which disable the matching button. No timer moves the track.

A card that receives keyboard focus scrolls into view through `scroll-margin-inline` on the item, which keeps the focus ring inside the track padding.

`CarouselCard` (`og-carousel-card`) takes one `CarouselEvent` and renders one `<a>` with `target="_blank"` and `rel="noopener noreferrer"`. `listingUrl` from the existing listing design accepts only `http:` and `https:` URLs. The image has an empty `alt`, `loading="lazy"`, `decoding="async"` and a fixed aspect ratio. An image error swaps the frame to the `Illustration` component.

`TodayCarouselsController` sets each card's `imagePath`. It takes the event's first described photo from `AdminCatalogue.Described`, which puts the cover first, and sends its public address `/api/events/{short id}/photos/{photo}?w=640`. `EventsController.Photo` serves it to anyone, at `CardPicture.Width`, only while it has alt text. An event without one keeps a listing path under `/images/` (`EventPages.Hosted`). A catalogue-only event has no public page, so it shows only a picture under `/images/`. `/api/admin/photos/…` addresses are never sent. `CarouselCard` draws a path under `/images/` or `/api/events/` and the illustration for anything else.

`cardName(event)` builds the accessible name: "{title}, {start}, {n}-minute drive, {price}, {venue}", the score in the words of L2-125, then "(opens in a new tab)". A walking household reads "{n}-minute walk". `cardLine(event)` builds the visible line and omits the price of a free event.

The API sends the Oggio score as `score: number | null` and `scoreNew: boolean`; a new event shows "New" in place of a number. The score design (L2-120 to L2-134) has no detailed design yet. The score mark component is `<TO SUPPLY>` by that design; `CarouselCard` reserves the top-right corner of the image for it.

**Proposed design elements** — `EventCarousel`, `CarouselCard`, `CarouselEvent`, `cardName`, `cardLine`.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [carousels-error](../../../mocks/pages/today/carousels-error.html) · [carousels-loading](../../../mocks/pages/today/carousels-loading.html) · [edge](../../../mocks/pages/today/edge.html) · [empty](../../../mocks/pages/today/empty.html) · [error](../../../mocks/pages/today/error.html) · [loading](../../../mocks/pages/today/loading.html) · [one](../../../mocks/pages/today/one.html) · [picks-only](../../../mocks/pages/today/picks-only.html) · [rephrased](../../../mocks/pages/today/rephrased.html) · [rephrasing](../../../mocks/pages/today/rephrasing.html) · [sample](../../../mocks/pages/today/sample.html) |

**Implementation references** — [event-card.ts](../../../../frontend/projects/components/src/lib/event-card/event-card.ts) · [illustration](../../../../frontend/projects/components/src/lib/illustration) · [skeleton](../../../../frontend/projects/components/src/lib/skeleton) · [components.css](../../../../docs/design-system/assets/components.css) · [README.md](../../../../frontend/projects/components/README.md)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-136`](../../../specs/L2.md#l2-136-carousel-layout-and-scrolling) | `L1-027` | A carousel shall be a labelled region whose list scrolls sideways in one of two sizes, with scroll buttons from MD, snapping, keyboard reach and no motion of its own. |
| [`L2-137`](../../../specs/L2.md#l2-137-carousel-poster-card) | `L1-027` | An event card shall show the image, time, travel, price, title, venue, Free label and score inside one link to the original listing. |

<details>
<summary>L2-136: Carousel layout and scrolling · Gap in the spec baseline</summary>

1. Given a carousel, when it renders, then its title is a heading one level below "Everything else on today", its note (if any) sits under the title, and the cards form a list that scrolls sideways inside the carousel while the page does not.
2. Given a carousel holding more events than it shows (L2-140), when it renders, then "All {n}" sits at the end of the title's line, level with the title and not its note, and a last card reads "See all {n}". That card is 120 px wide and 4:3, or 140 px and 16:10 in a wide carousel from SM, and never runs past its own place in the list. Both open the carousel's page (L2-138). With nothing more to show, neither appears.
3. Given a standard carousel, when it renders, then cards are 148 px wide below SM and 172 px from SM with 4:3 images. Given a wide carousel, then cards are 248 px and 280 px wide with 16:10 images. The gap between cards is 12 px.
4. Given XS or SM, when a carousel renders, then its list runs to both edges of the screen, the first card lines up with the page margin, and a part of the next card is visible to show there is more.
5. Given touch or trackpad scrolling, when it stops, then a card's leading edge snaps to the start of the list.
6. Given MD or wider, when a carousel renders, then "Scroll {title} back" and "Scroll {title} forward" buttons sit beside "All {n}". Each is a 32 px circle inside a 44 px target, and moves the list by 80% of its visible width. The back button is disabled at the start and the forward button at the end. Below MD the buttons are absent.
7. Given a keyboard, when Tab moves through a carousel, then focus visits "All {n}", the scroll buttons, each card in order and "See all {n}", and a card that receives focus scrolls fully into view.
8. Given the device asks for reduced motion, when a scroll button is used, then the list moves without animation (L2-081). No carousel ever moves by itself.
9. Given viewports from 320 px to XL and 200% zoom, when Today renders with 15 carousels, then nothing overlaps and the page does not scroll sideways (L2-085).
10. Given a screen reader, when it reaches a carousel, then the region is named by its title, the list announces its number of items, and the scroll buttons are named as in criterion 6.

</details>

<details>
<summary>L2-137: Carousel event card · Gap in the spec baseline</summary>

1. Given an event card, when it renders, then it shows, top to bottom: the image; one line "{start} · {travel}" followed by " · {price}" unless the event is free ("1:30 PM · 12 min", "4:00 PM · 9 min · $6", "10:30 AM · 18 min · Check price"); the title on at most two lines; and the venue on one line.
2. Given a free event, when its card renders, then a "Free" label sits on the top-left corner of the image and the price is left out of the line.
3. Given an event with a photo the Oggio team described in Admin (L2-294), when its card renders, then its cover fills the frame from the event's public photo address at card width (`/api/events/{id}/photos/{photo}?w=640`). Without one, a listing image Oggio hosts (L2-033) is used. Either is cropped from its centre, with empty `alt` and lazy loading. Without either, the brand illustration shows. A private Admin photo address never reaches a card.
4. Given a household that travels on foot, when a card renders, then the travel time is the walking time and its accessible text says "walk".
5. Given an event with an Oggio score, when its card renders, then the small mark and number, or "New", show on the top-right corner of the image as in L2-125 criterion 2.
6. Given any card, when it renders, then the whole card is one `<a>` to the listing's http(s) URL with `target="_blank"` and `rel="noopener noreferrer"` (L2-039). Its accessible name is "{title}, {start}, {n}-minute drive, {price}, {venue}", then the score as L2-125 words it, then "(opens in a new tab)". Its target is at least 44 × 44 px.
7. Given a title or venue too long for its space, when the card renders, then the text is cut with an ellipsis and the full text is in the accessible name.
8. Given a source that needs credit (L2-061), when its events appear in carousels, then the licence line shows once under the section rather than on every card.
9. Given an event that does not start today, as in the weekend carousel (L2-246), when its card renders, then the start in criterion 1 leads with the short weekday: "Sat 9:00 AM · 17 min · $35", "Sun 4:00 PM · 16 min". Its accessible name says the full weekday ("Saturday 9:00 AM"). An event that starts today shows no day, as before.

</details>

## Diagrams

### System context

A household member scrolls a carousel and opens a listing on the organiser's site.

![System context — Scroll an event carousel](diagrams/c4-context.png)

### Containers

The carousel is presentation only. Its data arrives with the section request.

![Containers — Scroll an event carousel](diagrams/c4-container.png)

### Components

`EventCarousel` owns the track and its buttons. `CarouselCard` owns the link, the image and the accessible name.

![Components — Scroll an event carousel](diagrams/c4-component.png)

### Class structure

The carousel exposes two inputs. The card derives every string from one event record.

![Class structure — Scroll an event carousel](diagrams/class-structure.png)

### Behaviour — Scroll with the buttons

A scroll button moves the track by 80% of its width and honours the reduced-motion setting.

![Behaviour — Scroll with the buttons — Scroll an event carousel](diagrams/sequence-scroll-with-the-buttons.png)

### Behaviour — Tab to a card and open it

Focus brings a card fully into view. Activation opens the listing in a new tab without a referrer.

![Behaviour — Tab to a card and open it — Scroll an event carousel](diagrams/sequence-open-a-card.png)
