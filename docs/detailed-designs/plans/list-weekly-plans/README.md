# List weekly plans

## Overview

The Plans tab is a Monday-first agenda of weekly commitments. The time block identifies the start of each plan at a glance.

## Description

`PlansClient.list` requests `GET /api/commitments`. `GetPlansHandler` returns the current household array. `Plans` orders a view by weekday index and then by zero-padded start time. A change action carries the title in its accessible name.

The proposed list reserves rows during loading. A failed request exposes retry. A successful empty array reveals the first-plan invitation. The location appears only when supplied.

| Mock | States |
|---|---|
| Plans | [default](../../../mocks/pages/plans/default.html) · [loading](../../../mocks/pages/plans/loading.html) · [empty](../../../mocks/pages/plans/empty.html) · [error](../../../mocks/pages/plans/error.html) · [limit](../../../mocks/pages/plans/limit.html) |

**Implementation references** — [plans.ts](../../../../frontend/projects/commitments/src/lib/plans/plans.ts) · [plans-client.ts](../../../../frontend/projects/api/src/lib/plans-client.ts) · [PlansController.cs](../../../../backend/src/Oggio.Api/Controllers/PlansController.cs) · [GetPlansHandler.cs](../../../../backend/src/Oggio.Application/Commitments/GetPlans/GetPlansHandler.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-027`](../../../specs/L2.md#l2-027-plans-tab-list) | `L1-007` | Given the Plans tab, when it renders, then it shows the heading "Every week", the subline "Picks always leave room for these." and an "+ Add" button. |

<details>
<summary>L2-027: Plans tab list · Partial in the spec baseline</summary>

1. Given the Plans tab, when it renders, then it shows the heading "Every week", the subline "Picks always leave room for these." and an "+ Add" button.
2. Given plans exist, when listed, then they are sorted Monday to Sunday and then by start time. Each row shows a block like "TUE 16:00", the title, who goes, "{from} – {until}", the place when set, and an edit button named "Change {title}".
3. Given no plans, when the tab renders, then it shows "No regular plans" and "Add lessons, clubs or services and we'll pick around them, travel included."

</details>

## Diagrams

### System context

A household member reviews commitments in the order they occur each week.

![System context — List weekly plans](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — List weekly plans](diagrams/c4-container.png)

### Components

`PlansClient` reads the scoped agenda through `PlansController` and `GetPlansHandler`.

![Components — List weekly plans](diagrams/c4-component.png)

### Class structure

The list projects a sorted agenda from the saved commitments.

![Class structure — List weekly plans](diagrams/class-structure.png)

### Behaviour — Load the agenda

The response distinguishes an empty week from a failed request.

![Behaviour — Load the agenda — List weekly plans](diagrams/sequence-load-the-agenda.png)
