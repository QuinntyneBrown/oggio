# Create and edit weekly plans

## Overview

A weekly plan reserves the same local weekday and time each week. A household member records a lesson, club or service so that outing suggestions leave time for it.

## Description

`Plans` opens `PlanForm` with a draft. The design adds `who` and nullable `where` to the Angular commitment, `PlanInput` and stored `Commitment`. Older rows display Everyone and an empty place. The new editor defaults to the first household name and Saturday 10:00–11:00.

`PlansClient.save` selects POST for creation and PUT for an existing ID. `SavePlanHandler` checks membership, trimmed title, place length, weekday and increasing clock times before saving the entire household. At 30 plans, both the UI and API block additions. Edits remain available.

The planned `Notices` queue announces confirmed changes politely. Each message offers See week, expires independently after 4.5 s of inactivity and sets a pending update for Today. The editor keeps its draft on failure.

**Proposed design elements** — `Notices`.

| Mock | States |
|---|---|
| Add or change a plan | [default](../../../mocks/dialogs/plan-editor/default.html) · [edit](../../../mocks/dialogs/plan-editor/edit.html) · [busy](../../../mocks/dialogs/plan-editor/busy.html) · [invalid](../../../mocks/dialogs/plan-editor/invalid.html) · [failed](../../../mocks/dialogs/plan-editor/failed.html) |
| Plan message | [success](../../../mocks/notifications/plan-toast/success.html) · [info](../../../mocks/notifications/plan-toast/info.html) · [stacked](../../../mocks/notifications/plan-toast/stacked.html) |
| Plans | [limit](../../../mocks/pages/plans/limit.html) |
| Today message | [info](../../../mocks/notifications/today-toast/info.html) |

**Implementation references** — [plan-form.ts](../../../../frontend/projects/components/src/lib/plan-form/plan-form.ts) · [plans.ts](../../../../frontend/projects/commitments/src/lib/plans/plans.ts) · [plans-client.ts](../../../../frontend/projects/api/src/lib/plans-client.ts) · [PlansController.cs](../../../../backend/src/Oggio.Api/Controllers/PlansController.cs) · [SavePlanHandler.cs](../../../../backend/src/Oggio.Application/Commitments/SavePlan/SavePlanHandler.cs) · [Commitment.cs](../../../../backend/src/Oggio.Domain/Commitment.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-025`](../../../specs/L2.md#l2-025-plan-fields-and-validation) | `L1-007` | A plan has: What (required), Who goes (one household first name or "Everyone"), Every (one weekday), From and Until (24-hour `HH:mm`), and Where (optional). |
| [`L2-026`](../../../specs/L2.md#l2-026-plans-api) | `L1-007` | Given a valid plan, when `POST /api/commitments` is called, then it returns 201 with `Location: /api/commitments/{id}`. |
| [`L2-029`](../../../specs/L2.md#l2-029-plan-change-messages) | `L1-007` | Given a plan is added from the Plans tab, when the save succeeds, then "Plan added. Picks now work around {title}." appears with "See week", which opens Ahead. |
| [`L2-031`](../../../specs/L2.md#l2-031-plan-limit) | `L1-007` | Given 30 plans, when `POST /api/commitments` is called, then it returns 400 "You can keep up to 30 weekly plans.", and the "+ Add" button is disabled with that explanation. |

<details>
<summary>L2-025: Plan fields and validation · Partial in the spec baseline</summary>

A plan has: What (required), Who goes (one household first name or "Everyone"), Every (one weekday), From and Until (24-hour `HH:mm`), and Where (optional).

1. Given the plan editor, when it renders, then it shows "What is it?" (placeholder "Swimming lesson, church, soccer…"), "Who goes" chips for each household first name plus "Everyone" (default the first name), a 7-button "Every" day picker (Mo Tu We Th Fr Sa Su, default Sa), "From" and "Until" time inputs (default 10:00–11:00), and "Where" (placeholder "So we can allow for travel").
2. Given What is blank, when it renders, then the save button is disabled.
3. Given What longer than 60 characters after trimming, a weekday not in Monday–Sunday, a malformed time, or Until ≤ From, when submitted, then the API returns 400 "Enter an activity, weekday and an end time after the start."
4. Given Who goes is not a current household first name or "Everyone", when submitted, then the API returns 400.
5. Given Where is longer than 80 characters, when submitted, then the API returns 400.

</details>

<details>
<summary>L2-026: Plans API · Implemented in the spec baseline</summary>

1. Given a valid plan, when `POST /api/commitments` is called, then it returns 201 with `Location: /api/commitments/{id}`.
2. Given an unknown id, when `PUT` or `DELETE /api/commitments/{id}` is called, then it returns 404.
3. Given a known id, when `DELETE` is called, then it returns 204 and the plan no longer appears in `GET /api/commitments`.
4. Given no valid household cookie, when any plans endpoint is called, then it returns 401.

</details>

<details>
<summary>L2-029: Plan change messages · Gap in the spec baseline</summary>

1. Given a plan is added from the Plans tab, when the save succeeds, then "Plan added. Picks now work around {title}." appears with "See week", which opens Ahead.
2. Given a plan is changed, when the save succeeds, then "Plan changed. Picks now work around {title}." appears with "See week".
3. Given any plan message, when 4.5 s pass without interaction, then it closes. It is announced through a polite live region.
4. Given a plan was added, changed or removed, when Today is next opened, then "Picks updated around your plans." appears with "See week".

</details>

<details>
<summary>L2-031: Plan limit · Gap in the spec baseline</summary>

1. Given 30 plans, when `POST /api/commitments` is called, then it returns 400 "You can keep up to 30 weekly plans.", and the "+ Add" button is disabled with that explanation.

</details>

## Diagrams

### System context

A household member reserves a recurring local time slot and receives confirmation after the change commits.

![System context — Create and edit weekly plans](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Create and edit weekly plans](diagrams/c4-container.png)

### Components

`PlanForm` submits a draft to Plans. A successful save updates the list and triggers a notice.

![Components — Create and edit weekly plans](diagrams/c4-component.png)

### Class structure

The editor carries the participant and location through creation and replacement.

![Class structure — Create and edit weekly plans](diagrams/class-structure.png)

### Behaviour — Create a commitment

The server assigns the identifier after checking the household limit.

![Behaviour — Create a commitment — Create and edit weekly plans](diagrams/sequence-create-a-commitment.png)

### Behaviour — Replace an existing plan

An edit preserves the plan ID and replaces the row only after success.

![Behaviour — Replace an existing plan — Create and edit weekly plans](diagrams/sequence-replace-an-existing-plan.png)

### Behaviour — Follow a change message

The newest message appears below older notices and has its own timeout.

![Behaviour — Follow a change message — Create and edit weekly plans](diagrams/sequence-follow-a-change-message.png)
