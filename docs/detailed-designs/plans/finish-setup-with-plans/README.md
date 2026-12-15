# Finish setup with plans

## Overview

Weekly plans form the final setup question. A household with no recurring commitments can finish immediately.

## Description

`Plans` shares its editor and list with the Plans tab. Each plan saves independently. A pending edit disables Finish. An empty list changes the action label. The setup editor removes plans directly.

`Plans.finish` submits an empty array for the commitments answer. This marks the question complete without replacing the plans array. Success clears `draft.plan`, queues the welcome message and routes to Today. Failure leaves the draft available.

**Proposed design elements** — `Notices`.

| Mock | States |
|---|---|
| Setup · Weekly plans | [default](../../../mocks/pages/setup-plans/default.html) · [empty](../../../mocks/pages/setup-plans/empty.html) · [loading](../../../mocks/pages/setup-plans/loading.html) · [error](../../../mocks/pages/setup-plans/error.html) · [submitting](../../../mocks/pages/setup-plans/submitting.html) |
| Add or change a plan | [default](../../../mocks/dialogs/plan-editor/default.html) |
| Today message | [success](../../../mocks/notifications/today-toast/success.html) |

**Implementation references** — [plans.ts](../../../../frontend/projects/commitments/src/lib/plans/plans.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-030`](../../../specs/L2.md#l2-030-plans-during-setup) | `L1-007` | Given the `commitments` group, when it renders, then it shows "Anything you do every week?", the lead "Lessons, clubs, church. We'll plan around them, with time to get there and back.", the list and "+ Add a plan". |

<details>
<summary>L2-030: Plans during setup · Partial in the spec baseline</summary>

1. Given the `commitments` group, when it renders, then it shows "Anything you do every week?", the lead "Lessons, clubs, church. We'll plan around them, with time to get there and back.", the list and "+ Add a plan".
2. Given no plans, when it renders, then the list is replaced by a quiet panel with a calendar icon and "Nothing yet. Add one, or finish if your weeks are free.", and the main button reads "No regular plans — finish". With plans, it reads "Finish" and the footer note reads "{n} plan saved" or "{n} plans saved" (L2-225).
3. Given either button is activated, when the step saves `{}` (the plans are already saved one by one), then setup completes and Today shows with the welcome message (L2-038).
4. Given XL, when the group renders, then the saved plans and the add or change form sit side by side and "Finish" is the only primary button; below XL the form opens as a sheet (L2-025).

</details>

## Diagrams

### System context

A visitor can finish setup with an empty week or with plans already saved.

![System context — Finish setup with plans](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Finish setup with plans](diagrams/c4-container.png)

### Components

Plans completes the journey through `FamilyClient` after individual commitments have saved.

![Components — Finish setup with plans](diagrams/c4-component.png)

### Class structure

The completion marker and the list of plans occupy distinct fields.

![Class structure — Finish setup with plans](diagrams/class-structure.png)

### Behaviour — Complete the final step

A single step write completes either an empty or a populated week.

![Behaviour — Complete the final step — Finish setup with plans](diagrams/sequence-complete-the-final-step.png)
