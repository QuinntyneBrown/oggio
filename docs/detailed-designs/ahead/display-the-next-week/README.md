# Display the next week

## Overview

The weekly view shows the strongest candidate on each of seven days. A plan tag explains when an outing fits after a commitment.

## Description

`Forecast.count` starts at seven. `DayList` draws one card for each date. Phones put the day beside the pick. From MD the day sits above it, Today takes the full width, and the other six days form two columns, or three from XL.

`line()` writes the sentence under each title. Today names its second pick and when it starts. Any other day gives the pick’s own [explanation](../../recommendations/explain-a-recommendation/README.md), without the sentence about the plan. The plan has a tag, “After {plan title}”, when ranking returns `afterPlan`. The confidence, the tag, the score and “View {n} outings” sit at the foot of the card, and “Not interested” in its corner.

“View {n} outings” opens the search on that date. `DayList.focusDay` returns focus to it on the way back.

Loading keeps the range switch in place and draws seven blank cards. Retry reloads the active range. A week with nothing in it keeps all seven dated cards under one card that says where else to look.

**Design elements** — `DayList`, `ConfidenceMeter`, `EventScore`, `NotInterestedButton`, `EmptyState`.

| Mock | States |
|---|---|
| Ahead | [default](../../../mocks/pages/ahead/default.html) · [loading](../../../mocks/pages/ahead/loading.html) · [empty](../../../mocks/pages/ahead/empty.html) · [error](../../../mocks/pages/ahead/error.html) |

**Implementation references** — [forecast.ts](../../../../frontend/projects/forecast/src/lib/forecast/forecast.ts) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-041`](../../../specs/L2.md#l2-041-next-7-days) | `L1-009` | Given Ahead, when it renders, then it shows the heading "Coming up" and a two-way switch "Next 7 days" / "Next 30 days" (default 7). Below LG a "How sure?" button follows the switch. From LG the panel beside the days replaces the button (L2-043 criterion 4). |

<details>
<summary>L2-041: Next 7 days</summary>

1. Given Ahead, when it renders, then it shows the heading "Coming up" and a two-way switch "Next 7 days" / "Next 30 days" (default 7). Below LG a "How sure?" button follows the switch. From LG the panel beside the days replaces the button (L2-043 criterion 4).
2. Given 7 days, when listed, then each item shows the day ("Today" for the first) and date, the top pick or "A day at home", one line about it (criterion 5), the confidence meter and label, and "After {plan title}" when the pick follows a weekly plan that day. Phones show one card per day. From MD, the heading and the switch share a row, and Today spans the available width above two columns of days, or three from XL.
3. A day with no pick distinguishes a day without any eligible options from one with lower-scoring options. Each date with options opens a search for that date. Going back returns focus to the button that opened the search.
4. Opening all outings exposes local text, time, date, topic, cost and distance filters. See [discovery checks](../../../test-plans/discovery.md).
5. Given a day in the 7 days, when it renders, then one line follows its title: "Plus {second pick} at {start time}" for today with two picks, why the pick fits for any other pick, and "More nearby options" or "Nothing fits yet" for a day without one. The line leaves out the weekly plan, which has its own tag.
6. Given the forecast is loading, when the 7 days render, then seven blank cards hold the place of the days and "Checking the forecast…" is announced.

</details>

## Diagrams

### System context

The household can review an entire week including days without an outing.

![System context — Display the next week](diagrams/c4-context.png)

### Containers

The Oggio web app boundary contains `Forecast`, `OutingsClient`, `DayList` and `ConfidenceMeter`.

![Containers — Display the next week](diagrams/c4-container.png)

### Components

`Forecast` turns every date in the response into a day preview. `DayList` draws each one as a card, and `ConfidenceMeter` presents the evidence for a day with a pick.

![Components — Display the next week](diagrams/c4-component.png)

### Class structure

Each card consumes a day preview: a leading pick, one line about it, a label and optional plan context.

![Class structure — Display the next week](diagrams/class-structure.png)

### Behaviour — Read the weekly list

Blank cards hold the place of the days. Each day then keeps its position even if it contains no pick.

![Behaviour — Read the weekly list — Display the next week](diagrams/sequence-read-the-weekly-list.png)

### Behaviour — Browse a day and come back

The search opens on the chosen date. Going back returns focus to the button that opened it, or to “Browse outings” when that day has none left.

![Behaviour — Browse a day and come back — Display the next week](diagrams/sequence-browse-a-day.png)
