# Display the next week

## Overview

The weekly view shows the strongest candidate on each of seven days. A plan tag explains when an outing fits after a commitment.

## Description

`Forecast.count` starts at seven. Each date shows “After {plan title}” when its first pick has an `afterPlan` title from ranking. The tag stays visible when the date is collapsed. Expanding the date reveals each pick’s own [explanation](../../recommendations/explain-a-recommendation/README.md).

Loading keeps the range switch in place. Retry reloads the active range. The all-empty mock supplies introductory copy. The design retains each dated home-day row to satisfy the per-day requirement.

**Proposed design elements** — `ConfidenceMeter`.

| Mock | States |
|---|---|
| Ahead | [default](../../../mocks/pages/ahead/default.html) · [loading](../../../mocks/pages/ahead/loading.html) · [empty](../../../mocks/pages/ahead/empty.html) · [error](../../../mocks/pages/ahead/error.html) |

**Implementation references** — [forecast.ts](../../../../frontend/projects/forecast/src/lib/forecast/forecast.ts) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-041`](../../../specs/L2.md#l2-041-next-7-days) | `L1-009` | Given Ahead, when it renders, then it shows the heading "Coming up", a two-way switch "Next 7 days" / "Next 30 days" (default 7), and a "How sure?" button. |

<details>
<summary>L2-041: Next 7 days · Partial in the spec baseline</summary>

1. Given Ahead, when it renders, then it shows the heading "Coming up", a two-way switch "Next 7 days" / "Next 30 days" (default 7), and a "How sure?" button.
2. Given 7 days, when listed, then each row shows the day ("Today" for the first) and date, the top pick or "A day at home", the confidence meter and label, and "After {plan title}" when the pick follows a weekly plan that day.
3. Given a day with no pick, when listed, then it shows "A day at home" and the note "Nothing fits yet".

</details>

## Diagrams

### System context

The household can review an entire week including days without an outing.

![System context — Display the next week](diagrams/c4-context.png)

### Containers

The Oggio web app boundary contains `Forecast`, `OutingsClient` and `ConfidenceMeter`.

![Containers — Display the next week](diagrams/c4-container.png)

### Components

`Forecast` processes every date in the response. `ConfidenceMeter` presents the evidence for a populated row.

![Components — Display the next week](diagrams/c4-component.png)

### Class structure

The weekly row consumes a leading pick, a label and optional plan context.

![Class structure — Display the next week](diagrams/class-structure.png)

### Behaviour — Read the weekly list

Each day keeps its position even if it contains no pick.

![Behaviour — Read the weekly list — Display the next week](diagrams/sequence-read-the-weekly-list.png)
