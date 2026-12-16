# Finish setup with plans

## Overview

Weekly plans form the final setup question. A household with no recurring commitments can finish immediately.

## Description

On the commitments step, `Plans` keeps the draft as the viewport crosses 1200 px. The [same form](../../../../frontend/projects/components/src/lib/plan-form/plan-form.ts) opens in a dialog below that width and in a labelled section on wider screens. The pane lists the saved rows on the left and marks the row being changed with `aria-current`. Selecting another row binds its ID and values before the first keystroke. Cancel resets the form and clears the tab draft.

Each plan saves independently. While a write is pending, Back, Finish, row changes and the form are disabled. After success the saved count updates, the form resets and Activity takes focus in the pane. Removal during setup takes effect immediately without a confirmation or Undo. Below 1200 px focus returns to Add a plan when the original row disappears. The [setup checks](../../../../frontend/e2e/specs/setup-plans.spec.ts) cover both paths and an empty week. The [live walkthrough](../../../../frontend/e2e/live/household.spec.ts) reopens the plan from Today through the Plans tab.

`Plans.finish` submits `{}` for the commitments answer and receives `{"next":null}`. This marks the question complete without replacing the plans array. Success clears `draft.plan`, queues the welcome message and routes to Today. Failure leaves the draft available. While the group request is pending, the button reads “Finishing…” and the plan controls and Back are disabled. If the connection fails, the group alert reads “Couldn’t save. Please try again.” and “Your answer is still here.” The saved list stays visible. A failure on an individual plan uses the plan editor’s message (L2-025).

| Mock | States |
|---|---|
| Setup · Weekly plans | [default](../../../mocks/pages/setup-plans/default.html) · [empty](../../../mocks/pages/setup-plans/empty.html) · [loading](../../../mocks/pages/setup-plans/loading.html) · [error](../../../mocks/pages/setup-plans/error.html) · [finish-error](../../../mocks/pages/setup-plans/finish-error.html) · [submitting](../../../mocks/pages/setup-plans/submitting.html) · [adding](../../../mocks/pages/setup-plans/adding.html) · [editing](../../../mocks/pages/setup-plans/editing.html) · [invalid](../../../mocks/pages/setup-plans/invalid.html) · [saving](../../../mocks/pages/setup-plans/saving.html) |
| Add or change a plan | [default](../../../mocks/dialogs/plan-editor/default.html) |
| Today message | [success](../../../mocks/notifications/today-toast/success.html) |

**Implementation references** — [plans.ts](../../../../frontend/projects/commitments/src/lib/plans/plans.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [EditGroupHandler.cs](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-030`](../../../specs/L2.md#l2-030-plans-during-setup) | `L1-007` | Given the `commitments` group, when it renders, then it shows "Anything you do every week?", the lead "Lessons, clubs, church. We'll plan around them, with time to get there and back.", the list and "+ Add a plan". |
| [`L2-233`](../../../specs/L2.md#l2-233-plans-step-pane-beside-the-list-from-xl-sheet-below) | `L1-007` | Given XL, when the `commitments` group renders, then two columns show: "Saved so far" (the list of L2-027 rows) and a pane that is a card with a hairline, headed "Add a plan", with the fields of L2-235, a secondary "Add plan" button with a plus icon (disabled while Activity is blank) and no "Add a plan" tile. "Finish" in the footer remains the only primary button. |

<details>
<summary>L2-030: Plans during setup · Implemented</summary>

1. Given the `commitments` group, when it renders, then it shows "Anything you do every week?", the lead "Lessons, clubs, church. We'll plan around them, with time to get there and back.", the list and "+ Add a plan".
2. Given no plans, when it renders, then the list is replaced by a quiet panel with a calendar icon and "Nothing yet. Add one, or finish if your weeks are free.", and the main button reads "No regular plans — finish". With plans, it reads "Finish" and the footer note reads "{n} plan saved" or "{n} plans saved" (L2-225).
3. Given either button is activated, when the step saves `{}` (the plans are already saved one by one), then setup completes and Today shows with the welcome message (L2-038).
4. Given XL, when the group renders, then the saved plans and the add or change form sit side by side and "Finish" is the only primary button (L2-233); below XL the form opens as a sheet (L2-234).

</details>

<details>
<summary>L2-233: Plans step: pane beside the list from XL, sheet below · Implemented</summary>

This is the one place the design edits a plan inline. It applies to the `commitments` group of onboarding only (the Plans tab: L2-232).

1. Given XL, when the `commitments` group renders, then two columns show: "Saved so far" (the list of L2-027 rows) and a pane that is a card with a hairline, headed "Add a plan", with the fields of L2-235, a secondary "Add plan" button with a plus icon (disabled while Activity is blank) and no "Add a plan" tile. "Finish" in the footer remains the only primary button.
2. Given a row's "Change {title}" button, when it is activated at XL, then that row is outlined and `aria-current="true"`, the pane is headed "Change {title}" and holds the plan's values, and its buttons are "Save changes", "Cancel" and an icon-only "Remove {title}" at the end, in the danger tone.
3. Given "Add plan" or "Save changes", when the save succeeds, then the row appears or changes in order, the pane returns to a blank "Add a plan" with the defaults of L2-025, the footer note updates (L2-225) and focus goes to the pane's Activity field.
4. Given "Cancel", when activated, then nothing is saved and the pane returns to a blank "Add a plan".
5. Given "Remove {title}" in the pane, when activated, then the plan is removed at once without a confirm and without Undo (L2-028), and the pane returns to a blank "Add a plan".
6. Given the API refuses the plan (L2-025 criterion 3), when the answer arrives, then the message shows above the fields as an alert, focus moves to it, the From and Until fields are marked `aria-invalid`, and nothing typed is lost.
7. Given a request is in flight, when it is pending, then the fields are read-only, the button reads "Adding plan…" with `aria-busy`, and "Finish" is disabled until it ends.
8. Given below XL, when the group renders, then the pane is not in the page, the list shows with an "Add a plan" dashed tile, and the tile and each "Change {title}" open the sheet of L2-234.
9. Given the viewport crosses XL while the pane or the sheet is open, when it resizes, then the draft is kept and shown in the surface of the new width.
10. Given a keyboard, when Tab is pressed at XL, then the order is Back, the rows' "Change" buttons, the pane's fields and buttons, then "Finish". The pane is a `section` named by its heading.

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

### Behaviour — Change a plan beside the list

From XL the pane takes the chosen plan; below XL the sheet does. Remove skips the confirm in both.

![Behaviour — Change a plan beside the list — Finish setup with plans](diagrams/sequence-change-a-plan-beside-the-list.png)
