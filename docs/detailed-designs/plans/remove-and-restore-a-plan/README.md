# Remove and restore a plan

## Overview

Removing a plan frees its weekly time slot. Undo recreates the plan while the removal message is active.

## Description

On the Plans tab, `Plans.remove` closes the editor and opens a [confirmation dialog](../../../../frontend/projects/components/src/lib/dialog/dialog.ts) naming the saved plan and slot. Keep it and Escape restore the unsaved fields and focus Remove this plan. Closing the editor returns focus to the original row. During setup the sheet and pane remove immediately without Undo.

After DELETE succeeds on the Plans tab, the row disappears and a `Toast` offers Undo for 4.5 seconds of inactivity. Undo posts the captured fields with a new ID. If that save fails, the editor shows the captured fields with an alert for retry. The [dialog checks](../../../../frontend/e2e/specs/plan-sheet.spec.ts) and [weekly flows](../../../../frontend/e2e/specs/plans-flow.spec.ts) verify cancellation, focus, removal and restoration.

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
| [`L2-234`](../../../specs/L2.md#l2-234-plan-sheet-and-removal-confirm) | `L1-007` | Given XS or SM, when the sheet opens, then it is a bottom sheet over a scrim; given MD or wider, it is a centred panel at most 512 px wide. It is a `dialog` with `aria-modal`, named by its title, and Escape or the scrim closes it without saving. |

<details>
<summary>L2-028: Remove a plan with confirm and Undo · Implemented in the spec baseline</summary>

1. Given the editor for "Swimming" (Leo, Tuesday 16:00), when "Remove this plan" is activated, then a dialog shows "Remove Swimming?", "Leo's Tue 16:00 slot will be free for picks again." and the buttons "Keep it" and "Remove plan".
2. Given the dialog, when "Remove plan" is activated, then `DELETE` is sent and the message "Swimming removed. Picks can use that time again." appears with "Undo".
3. Given the message, when "Undo" is activated within 4.5 s, then the plan is recreated with the same fields and reappears in the list.
4. Given the onboarding plans step, when a plan is removed from the sheet or from the pane beside the list (L2-233), then it is removed at once, without a confirm dialog and without Undo.

</details>

<details>
<summary>L2-234: Plan sheet and removal confirm · Implemented</summary>

1. Given XS or SM, when the sheet opens, then it is a bottom sheet over a scrim; given MD or wider, it is a centred panel at most 512 px wide. It is a `dialog` with `aria-modal`, named by its title, and Escape or the scrim closes it without saving.
2. Given the sheet for a new plan, when it renders, then its title is "Add a regular plan", Activity has focus and the footer holds the primary "Add plan" (disabled while Activity is blank). Given an existing plan, its title is "Change plan" and the footer holds "Save changes" and a ghost danger "Remove this plan" with a trash icon, at the start from SM.
3. Given the footer, when it renders on XS, then the buttons stack with the primary on top at full width; from SM they share one row with the primary at the end and at least 200 px wide.
4. Given "Remove this plan" on the Plans tab, when activated, then the sheet closes and the dialog of L2-028 opens. During setup it removes at once (L2-028 criterion 4).
5. Given a save, when it is pending, then the fields are read-only, the button reads "Adding plan…" or "Saving…" with `aria-busy`, and Escape and the scrim wait; given it fails, then the message of L2-025 or "Couldn't update your plans. Please try again." shows at the top of the sheet and nothing typed is lost.
6. Given the sheet closes, when focus returns, then it goes to the control that opened it.
7. Given reduced motion, when the sheet opens, then it does not slide.
8. Given the dialog of L2-028, or any other that asks for a yes or no, when it opens at any width, then it is a small centred panel at most 384 px wide with space on every side. Its buttons stack below MD, with the one that acts on top, and share a row from MD.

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
