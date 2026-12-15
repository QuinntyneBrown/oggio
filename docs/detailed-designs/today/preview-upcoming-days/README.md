# Preview upcoming days

## Overview

The Coming up panel gave a household a four-day preview beside today’s picks. The Today design has no such panel, so it is removed from Today (L2-036). This design now covers only tomorrow’s pick on an empty day; the week is on Ahead.

## Description

The panel is not part of Today any more. It formerly activated from 768 px. It uses `OutingsClient.forecast` with seven days and takes positions one through four after today. The same resource supplies tomorrow on an empty day.

Each row pairs its date with the first title or the home-day fallback and a labelled meter. The Whole week link opens `/ahead`. A preview failure leaves the daily result visible.

**Proposed design elements** — `ConfidenceMeter`.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [empty](../../../mocks/pages/today/empty.html) |
| Ahead | [default](../../../mocks/pages/ahead/default.html) |

**Implementation references** — [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [GetForecastHandler.cs](../../../../backend/src/Oggio.Application/Outings/GetForecast/GetForecastHandler.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-036`](../../../specs/L2.md#l2-036-coming-up-panel) | `L1-008` | Given MD or wider, when Today renders, then a "Coming up" panel lists the next 4 days with date, the top pick title or "A day at home", and the confidence meter, plus a "Whole week →" link to Ahead. |

<details>
<summary>L2-036: Coming up panel · Gap in the spec baseline</summary>

1. Given MD or wider, when Today renders, then a "Coming up" panel lists the next 4 days with date, the top pick title or "A day at home", and the confidence meter, plus a "Whole week →" link to Ahead.
2. Given XS or SM, when Today renders, then the panel is not shown.

</details>

## Diagrams

### System context

A household can inspect the next four days from Today on larger screens.

![System context — Preview upcoming days](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — Preview upcoming days](diagrams/c4-container.png)

### Components

Today takes a four-day slice from the weekly query and supplies the labels to `ConfidenceMeter`.

![Components — Preview upcoming days](diagrams/c4-component.png)

### Class structure

The preview consumes a subset of the same week displayed in Ahead.

![Class structure — Preview upcoming days](diagrams/class-structure.png)

### Behaviour — Load the preview

The preview skips the first forecast entry because it represents today.

![Behaviour — Load the preview — Preview upcoming days](diagrams/sequence-load-the-preview.png)
