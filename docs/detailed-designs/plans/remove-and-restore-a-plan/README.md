# Remove and restore a plan

## Overview

Removing a plan frees its weekly time slot. Undo recreates the plan while the removal message is active.

## Description

The current `Plans.remove` deletes immediately. The design adds confirmation on the Plans tab and keeps immediate removal during setup. The dialog names the plan and the slot. Keep it exits before any request.

A successful DELETE removes the row and retains its fields in a transient notice for 4.5 s. Undo consumes the notice once and submits a new POST without the old ID. Failure refreshes the list before offering a retry.

**Proposed design elements** — `DialogFrame`, `Notices`.

| Mock | States |
|---|---|
| Remove plan | [default](../../../mocks/dialogs/remove-plan/default.html) · [busy](../../../mocks/dialogs/remove-plan/busy.html) · [failed](../../../mocks/dialogs/remove-plan/failed.html) |
| Plan message | [with-action](../../../mocks/notifications/plan-toast/with-action.html) |
| Add or change a plan | [edit](../../../mocks/dialogs/plan-editor/edit.html) |

**Implementation references** — [plans.ts](../../../../frontend/projects/commitments/src/lib/plans/plans.ts) · [plans-client.ts](../../../../frontend/projects/api/src/lib/plans-client.ts) · [PlansController.cs](../../../../backend/src/Oggio.Api/Controllers/PlansController.cs) · [DeletePlanHandler.cs](../../../../backend/src/Oggio.Application/Commitments/DeletePlan/DeletePlanHandler.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-028`](../../../specs/L2.md#l2-028-remove-a-plan-with-confirm-and-undo) | `L1-007` | Given the editor for "Swimming" (Leo, Tuesday 16:00), when "Remove this plan" is activated, then a dialog shows "Remove Swimming?", "Leo's Tue 16:00 slot will be free for picks again." and the buttons "Keep it" and "Remove plan". |

<details>
<summary>L2-028: Remove a plan with confirm and Undo · Gap in the spec baseline</summary>

1. Given the editor for "Swimming" (Leo, Tuesday 16:00), when "Remove this plan" is activated, then a dialog shows "Remove Swimming?", "Leo's Tue 16:00 slot will be free for picks again." and the buttons "Keep it" and "Remove plan".
2. Given the dialog, when "Remove plan" is activated, then `DELETE` is sent and the message "Swimming removed. Picks can use that time again." appears with "Undo".
3. Given the message, when "Undo" is activated within 4.5 s, then the plan is recreated with the same fields and reappears in the list.
4. Given the onboarding plans step, when a plan is removed from the editor, then it is removed without a confirm dialog.

</details>

## Diagrams

### System context

A household member can reclaim a weekly slot and reverse that choice briefly.

![System context — Remove and restore a plan](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Remove and restore a plan](diagrams/c4-container.png)

### Components

Plans coordinates confirmation, deletion and a short opportunity to recreate the commitment.

![Components — Remove and restore a plan](diagrams/c4-component.png)

### Class structure

A removal notice retains the fields needed to create a replacement.

![Class structure — Remove and restore a plan](diagrams/class-structure.png)

### Behaviour — Confirm removal

The UI retains the row while deletion is pending or rejected.

![Behaviour — Confirm removal — Remove and restore a plan](diagrams/sequence-confirm-removal.png)

### Behaviour — Undo removal

The new row receives a fresh identifier and the original fields.

![Behaviour — Undo removal — Remove and restore a plan](diagrams/sequence-undo-removal.png)
