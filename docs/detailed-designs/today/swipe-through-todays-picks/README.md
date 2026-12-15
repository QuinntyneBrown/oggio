# Swipe through today's picks

## Overview

Today presents at most two picks (`L1-008`). The Today design in the Magic Patterns project "Curated Family Events" shows them as one horizontal row of cards that snaps as it scrolls. On a phone the second card peeks at the edge so that a swipe is discoverable. From SM both cards sit side by side. The row has no dots, no arrows and no autoplay, and it has no state of its own: the browser's scroll position is the only record of which card is in view.

This design supersedes the earlier lead pick and compact second card. The earlier decision not to adopt the design's picks is reversed (the Decisions table of the specifications).

## Description

`Today` renders `PickSwiper` under the heading. `PickSwiper` is a labelled region ("Today's picks") with `scroll-snap-type: x mandatory` and a scroll padding equal to the page margin. It holds one `PickCard` for each pick in the order the API returned them. Each card is 86% wide below SM, `calc(50% - 8px)` from SM and a two-column card (image 42%) from LG. A single pick is full width and capped at 576 px from SM and 768 px from LG.

`PickCard` shows the 4:3 image, the details row, title, venue, reason, ages, the verification line and `AddToPlansButton`. The listing link, the licence line and the rephrase button are kept under the button; the design omits them, and the choice is open to change. The licence line shows once under the row.

A keyboard moves with Tab through each card's controls. The row is not a tab stop. A control that takes focus scrolls its card into view, without animation when the device asks for reduced motion. Nothing in the row moves by itself. `<TO SUPPLY>`: whether the Angular implementation lets the browser handle focus scrolling or calls `scrollIntoView`.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [second pick in view](../../../mocks/pages/today/second.html) · [one pick](../../../mocks/pages/today/one.html) · [picks only](../../../mocks/pages/today/picks-only.html) · [loading](../../../mocks/pages/today/loading.html) · [nothing today](../../../mocks/pages/today/empty.html) |

**Design system** — [Pick swiper](../../../design-system/components/pick-swiper.html) · [Pick card](../../../design-system/components/pick-card.html)

**Implementation references** — [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts) · [event-card.ts](../../../../frontend/projects/components/src/lib/event-card/event-card.ts) · [pick-card.ts](../../../../frontend/projects/components/src/lib/pick-card/pick-card.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-236`](../../../specs/L2.md#l2-236-swipeable-picks) | `L1-008` | Given XS, when Today renders with two picks, then the picks are a labelled region "Today's picks" holding one row that scrolls sideways while the page does not. Each card is 86% of the row's width with a 16 px gap, so the second card shows its leading 14% (less the gap) at the edge. The row runs to both screen edges, and the first card lines up with the 20 px page margin. |
| [`L2-237`](../../../specs/L2.md#l2-237-pick-card) | `L1-008` | Given a pick, when its card renders, then it shows, top to bottom: the image in a 28 px rounded frame on the lilac surface at 4:3; the details row with the clock, car and ticket icons ("6:30 – 8:40 PM", "24 min drive", "Free"); the title in the display face at 28 px (26 px from LG); the venue; the reason with the Oggio mark in front of it; a line with the ages ("All ages", "Ages 4+") and "Verified today" in the success colour with a badge-check icon; then the add button (L2-240). |

<details>
<summary>L2-236: Swipeable picks · Gap in the spec baseline</summary>

1. Given XS, when Today renders with two picks, then the picks are a labelled region "Today's picks" holding one row that scrolls sideways while the page does not. Each card is 86% of the row's width with a 16 px gap, so the second card shows its leading 14% (less the gap) at the edge. The row runs to both screen edges, and the first card lines up with the 20 px page margin.
2. Given touch or trackpad scrolling, when it stops, then a card's leading edge snaps to the margin (mandatory snap, `scroll-snap-type: x mandatory`), so a swipe past the halfway point settles on the next card and a short swipe returns.
3. Given SM or wider with two picks, when Today renders, then both cards are fully visible side by side, each `calc(50% - 8px)` wide, and nothing needs scrolling. The row keeps its snap so a narrow window still works.
4. Given LG or wider, when a card renders, then its image takes 42% of the card at the left and the details sit to its right with a 24 px gap, aligned to the top of the image.
5. Given one pick, when Today renders, then the heading is "One good thing today, {name}." (L2-032) and the card is full width on XS, at most 576 px wide from SM and at most 768 px from LG, with no row to scroll.
6. Given the strip, when it renders, then the first card is the one Oggio ranks first and the second the next (L2-045), and no pick count other than one or two is ever shown (L2-032).
7. Given a keyboard, when Tab moves through the strip, then focus visits the first card's controls (the add button, then the listing link) and then the second card's, and a control that takes focus scrolls its card fully into view with its leading edge at the margin. The row itself is not a tab stop, so a keyboard user is never trapped. There are no arrow-key shortcuts and no buttons to scroll the row.
8. Given the device asks for reduced motion, when a card scrolls into view because of focus, then it jumps without animation (L2-081). The strip never moves by itself, at any time.
9. Given a screen reader, when it reaches the region, then it is named "Today's picks", and each card is an `article` named by its title (an `h2`). Neither card is hidden from assistive technology when it is off screen, and the heading for the strip's page is the `h1` of L2-032.
10. Given the picks are loading, when Today renders, then the shape of the strip is shown in placeholders (a card on XS, two from SM) and "Checking this morning's listings…" is announced once (L2-037).
11. Given no pick qualifies, when Today renders, then the strip is absent and the nothing state of L2-035 shows, with the top navigation (L2-238) and without the carousels (L2-135 criterion 5).
12. Given the strip is reached on XS at 200% zoom or 320 px, when it renders, then nothing overlaps and the page does not scroll sideways (L2-085).
13. Given the Today page, when it renders, then the picks strip comes first under the heading, then "Everything else on today" and its carousels (L2-135), and any further row a later requirement adds sits among those carousels, never between the heading and the picks.

</details>

<details>
<summary>L2-237: Pick card · Gap in the spec baseline</summary>

1. Given a pick, when its card renders, then it shows, top to bottom: the image in a 28 px rounded frame on the lilac surface at 4:3; the details row with the clock, car and ticket icons ("6:30 – 8:40 PM", "24 min drive", "Free"); the title in the display face at 28 px (26 px from LG); the venue; the reason with the Oggio mark in front of it; a line with the ages ("All ages", "Ages 4+") and "Verified today" in the success colour with a badge-check icon; then the add button (L2-240).
2. Given the listing link and the licence line, when Today renders, then they stay, quietly: "See the listing ↗" is a text link under the add button and the licence line (L2-061) shows once under the strip, not on each card. The design omits both; Oggio keeps them because the listing is the only way to the event itself (L2-039, L2-062). This is an assumption open to change.
3. Given the household's travel is on foot, when the card renders, then the travel reads "{n} min walk" (L2-033).
4. Given an unverified forecast day, when the card renders, then the verification line reads "Check source", as in L2-033.
5. Given the reason, when it renders, then it is prefixed for screen readers with "Why it fits:" and may name a child by first name, as L2-048 allows. The on-device rephrase button (L2-073) stays under the reason, unchanged; the design omits it, and it is open to change.
6. Given the design's example in which `showReasons` can be off, when Oggio renders a pick, then the reason is always shown: a pick without a reason is a pick Oggio cannot explain (L1-008).
7. Given the image, when the listing has none, then the brand illustration shows with empty `alt` (L2-033), and a same-origin image is cropped from its centre.
8. Given the card, when it is measured, then every control is at least 44 × 44 px (the add button is 52 px high) and text and icons meet 4.5:1 and 3:1 in light and dark (L2-089).
9. Given the card's add button, when the card is the second in the strip, then the button sits at the foot of its card, aligned with the first card's button when both are visible side by side (the card's content column stretches).

</details>

## Diagrams

### System context

The household sees at most two picks and moves between them by touch, trackpad or keyboard.

![System context — Swipe through today's picks](diagrams/c4-context.png)

### Containers

The row is presentation only; the API returns the picks in order and the browser keeps the scroll position.

![Containers — Swipe through today's picks](diagrams/c4-container.png)

### Components

`Today` passes the ordered picks to `PickSwiper`, which holds one `PickCard` for each; the card hosts the add control.

![Components — Swipe through today's picks](diagrams/c4-component.png)

### Class structure

The row has no active-index field. The card count and the single-pick flag are all that it derives from the picks.

![Class structure — Swipe through today's picks](diagrams/class-structure.png)

### Behaviour — Bring a pick into view

Touch scrolling snaps to a card's leading edge. A control that takes focus scrolls its card into view.

![Behaviour — Bring a pick into view — Swipe through today's picks](diagrams/sequence-bring-a-pick-into-view.png)
