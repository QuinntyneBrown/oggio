# Create and edit weekly plans

## Overview

A weekly plan reserves the same local weekday and time each week. A household member records a lesson, club or service so that outing suggestions leave time for it.

## Description

The Plans tab opens `PlanForm` in a modal bottom sheet below 768 px and in a centred dialog at 768 px and above. During setup the same form sits beside the list from 1200 px. Activity and Who goes come first, followed by Where. Every is a native weekday menu. From and Until are native time fields on the same row. A new plan starts with the first household name and Saturday 10:00–11:00. Blank Activity keeps Add plan disabled.

`PlansClient.save` posts a new plan or puts a replacement at its ID. `SavePlanHandler` checks membership, trimmed activity, place length, weekday and increasing clock times before saving the household. At 30 plans, both the UI and API block additions. Edits remain available. While a request is pending the fields and dismissal controls are disabled. A failed save keeps the draft and focuses the alert above the fields. Invalid times point to that alert.

The sheet returns focus to its opener. If that row disappears, focus moves to Add. The Plans tab shows a `Toast` with See week for 4.5 seconds of inactivity and sets `Notices.pending` for Today. [Field checks](../../../../frontend/e2e/specs/plan-editor.spec.ts) cover both surfaces. [Sheet checks](../../../../frontend/e2e/specs/plan-sheet.spec.ts) cover button placement on each side of 576 px, modal behaviour and retry.

| Mock | States |
|---|---|
| Add or change a plan | [default](../../../mocks/dialogs/plan-editor/default.html) · [edit](../../../mocks/dialogs/plan-editor/edit.html) · [busy](../../../mocks/dialogs/plan-editor/busy.html) · [invalid](../../../mocks/dialogs/plan-editor/invalid.html) · [failed](../../../mocks/dialogs/plan-editor/failed.html) |
| Setup · Weekly plans (form beside the list from XL) | [adding](../../../mocks/pages/setup-plans/adding.html) · [editing](../../../mocks/pages/setup-plans/editing.html) · [invalid](../../../mocks/pages/setup-plans/invalid.html) · [saving](../../../mocks/pages/setup-plans/saving.html) |
| Plan message | [success](../../../mocks/notifications/plan-toast/success.html) · [info](../../../mocks/notifications/plan-toast/info.html) · [stacked](../../../mocks/notifications/plan-toast/stacked.html) |
| Plans | [limit](../../../mocks/pages/plans/limit.html) |
| Today message | [info](../../../mocks/notifications/today-toast/info.html) |

**Implementation references** — [plan-form.ts](../../../../frontend/projects/components/src/lib/plan-form/plan-form.ts) · [plans.ts](../../../../frontend/projects/commitments/src/lib/plans/plans.ts) · [plans-client.ts](../../../../frontend/projects/api/src/lib/plans-client.ts) · [PlansController.cs](../../../../backend/src/Oggio.Api/Controllers/PlansController.cs) · [SavePlanHandler.cs](../../../../backend/src/Oggio.Application/Commitments/SavePlan/SavePlanHandler.cs) · [Commitment.cs](../../../../backend/src/Oggio.Domain/Commitment.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-025`](../../../specs/L2.md#l2-025-plan-fields-and-validation) | `L1-007` | Given the plan form, when it renders, then it shows the fields of L2-235 with the defaults Who goes = the first household name, Every = Saturday, From 10:00 and Until 11:00. The form is the same in the sheet (L2-234) and in the pane beside the list (L2-233). |
| [`L2-026`](../../../specs/L2.md#l2-026-plans-api) | `L1-007` | Given a valid plan, when `POST /api/commitments` is called, then it returns 201 with `Location: /api/commitments/{id}`. |
| [`L2-029`](../../../specs/L2.md#l2-029-plan-change-messages) | `L1-007` | Given a plan is added from the Plans tab, when the save succeeds, then "Plan added. Picks now work around {title}." appears with "See week", which opens Ahead. |
| [`L2-031`](../../../specs/L2.md#l2-031-plan-limit) | `L1-007` | Given 30 plans, when `POST /api/commitments` is called, then it returns 400 "You can keep up to 30 weekly plans.", and the "+ Add" button is disabled with that explanation. |
| [`L2-234`](../../../specs/L2.md#l2-234-plan-sheet-and-removal-confirm) | `L1-007` | Given XS or SM, when the sheet opens, then it is a bottom sheet over a scrim; given MD or wider, it is a centred panel at most 512 px wide. It is a `dialog` with `aria-modal`, named by its title, and Escape or the scrim closes it without saving. |
| [`L2-235`](../../../specs/L2.md#l2-235-plan-fields) | `L1-007` | Given the plan form, when it renders, then the fields run in this order: "Activity" (placeholder "Swimming lesson, church, soccer…"), "Who goes" (chips), "Where" (placeholder "So we can allow for travel"), then "Every", "From" and "Until" on one row. |

<details>
<summary>L2-025: Plan fields and validation · Implemented</summary>

A plan has: Activity (required), Who goes (one household first name or "Everyone"), Every (one weekday), From and Until (24-hour `HH:mm`), and Where (optional).

1. Given the plan form, when it renders, then it shows the fields of L2-235 with the defaults Who goes = the first household name, Every = Saturday, From 10:00 and Until 11:00. The form is the same in the sheet (L2-234) and in the pane beside the list (L2-233).
2. Given Activity is blank, when it renders, then the save button is disabled.
3. Given Activity longer than 60 characters after trimming, a weekday not in Monday–Sunday, a malformed time, or Until ≤ From, when submitted, then the API returns 400 "Enter an activity, weekday and an end time after the start."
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

<details>
<summary>L2-235: Plan fields · Implemented</summary>

1. Given the plan form, when it renders, then the fields run in this order: "Activity" (placeholder "Swimming lesson, church, soccer…"), "Who goes" (chips), "Where" (placeholder "So we can allow for travel"), then "Every", "From" and "Until" on one row.
2. Given "Who goes", when it renders, then it is a radio group of chips, one for each household first name in household order, then "Everyone"; exactly one is selected.
3. Given "Every", when it renders, then it is a native select with the days Monday to Sunday spelled in full, with a chevron. "From" and "Until" are native time inputs.
4. Given the row of "Every", "From" and "Until", when it renders, then it is a three-column grid (1.2fr, 1fr, 1fr) at every width and each control is at least 48 px high. From 360 px its text is 16 px like the other fields, so a phone does not zoom in, and the day and both times show in full.
5. Given the sheet or the pane opens for another plan or for a new one, when it renders, then the draft is reset to that plan or to the defaults of L2-025, and a draft survives a width change (L2-233 criterion 9).
6. Given any field, when it is read by a screen reader, then it has a visible label; the Where label has no "optional" tag, since the placeholder says what it is for.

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
