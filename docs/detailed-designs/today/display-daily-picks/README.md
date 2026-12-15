# Display daily picks

## Overview

A pick is a verified outing that fits the household today. Oggio presents the best match first and offers at most one alternative. The Today design shows both as cards in a swipeable row; the row and the card are in [Swipe through today's picks](../swipe-through-todays-picks/README.md), and the add button in [Add an outing to today's plans](../../plans/add-an-outing-to-todays-plans/README.md).

## Description

`Today` reads `OutingsClient.today()`. `GetTodayHandler` builds one local day. The proposed heading combines the saved first name with the returned count. The date uses the household calendar date without conversion to the browser zone.

`EventCard` showed a 16:10 lead illustration and a compact second card (L2-033, L2-034). The adopted design replaces both with one `PickCard` per pick, in a 4:3 frame, inside `PickSwiper` (L2-236, L2-237). A proposed optional same-origin image reference allows an authorized listing image. Image rights and ingestion rules are `<TO SUPPLY>`. The fallback is decorative. The date moves from the page body into the right slot of the top navigation (L2-239). The Coming up panel is removed from Today (L2-036).

**Proposed design elements** — `Notices`.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [second](../../../mocks/pages/today/second.html) · [one](../../../mocks/pages/today/one.html) · [sample](../../../mocks/pages/today/sample.html) · [edge](../../../mocks/pages/today/edge.html) |
| Today message | [info](../../../mocks/notifications/today-toast/info.html) · [success](../../../mocks/notifications/today-toast/success.html) |

**Implementation references** — [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [GetTodayHandler.cs](../../../../backend/src/Oggio.Application/Outings/GetToday/GetTodayHandler.cs) · [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [event-card.ts](../../../../frontend/projects/components/src/lib/event-card/event-card.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-032`](../../../specs/L2.md#l2-032-today-heading-and-pick-count) | `L1-008` | Given two picks for Maya's household, when Today renders, then the heading is "Two good things today, Maya." |
| [`L2-033`](../../../specs/L2.md#l2-033-lead-pick-card) | `L1-008` | Lead pick card (superseded for layout by L2-236 and L2-237) |
| [`L2-034`](../../../specs/L2.md#l2-034-second-pick) | `L1-008` | Superseded by L2-236: given two picks, when Today renders, then the second is the second pick card of the strip, and "Also good today" is not shown. |
| [`L2-038`](../../../specs/L2.md#l2-038-today-messages) | `L1-008` | Given setup just completed, when Today first renders, then the success message "You're all set, {name}. Here's today." appears with "OK" and does not reappear on reload. |

<details>
<summary>L2-032: Today heading and pick count · Partial in the spec baseline</summary>

1. Given two picks for Maya's household, when Today renders, then the heading is "Two good things today, Maya."
2. Given one pick, when Today renders, then the heading is "One good thing today, Maya."
3. Given three or more qualifying events, when `GET /api/today` returns, then it contains exactly 2 picks.
4. Given any width, when Today renders, then the local date shows at the right of the top navigation as, for example, "Saturday 11 July" (L2-239). It no longer shows above the heading from MD.

</details>

<details>
<summary>L2-033: Lead pick card · Partial, superseded for layout by L2-236 and L2-237</summary>

1. Given a lead pick, when it renders, then it shows:
   - an image (16:10, or 16:8 from MD). This is the listing image when the source provides one, otherwise the brand illustration with empty `alt`.
   - a details row with icons for the time range ("11:00 AM – 12:30 PM", or "10:30 AM · end unlisted"), travel ("9 min drive" or "12 min walk") and price ("Free", "$6" or "Check price").
   - the title, then the venue.
   - the reason, prefixed for screen readers with "Why it fits:".
   - the verification line ("Verified today", or "Check source" for unverified forecast days).
   - "See the listing ↗".
2. Given a sample pick in Development, when it renders, then the badge reads "Sample only".

</details>

<details>
<summary>L2-034: Second pick · Superseded by L2-236</summary>

1. Given two picks, when Today renders, then the second is the second pick card of the strip, the same size and content as the first (L2-236 criteria 1 to 3, L2-237). The heading "Also good today" and the compact card are not shown.

</details>

<details>
<summary>L2-038: Today messages · Gap in the spec baseline</summary>

1. Given setup just completed, when Today first renders, then the success message "You're all set, {name}. Here's today." appears with "OK" and does not reappear on reload.
2. Given a plan changed since Today was last shown, when Today renders, then "Picks updated around your plans." appears with "See week".

</details>

## Diagrams

### System context

The household receives at most two recommendations in priority order.

![System context — Display daily picks](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — Display daily picks](diagrams/c4-container.png)

### Components

Today delegates presentation to `EventCard` and consumes pending messages separately.

![Components — Display daily picks](diagrams/c4-component.png)

### Class structure

The card binds one pick and the notice queue supplies transient feedback independently.

![Class structure — Display daily picks](diagrams/class-structure.png)

### Behaviour — Display one or two picks

The response order selects the lead card and the compact alternative.

![Behaviour — Display one or two picks — Display daily picks](diagrams/sequence-display-one-or-two-picks.png)

### Behaviour — Consume pending notices

Setup and plan changes create one-time notices in memory. Reloading clears a consumed notice.

![Behaviour — Consume pending notices — Display daily picks](diagrams/sequence-consume-pending-notices.png)
