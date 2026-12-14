# View and edit a household

## Overview

Household brings saved people, preferences and privacy controls into one view. Each row opens the question that owns its value.

## Description

The [Household component](../../../../frontend/projects/oggio/src/app/household/household.ts) reads `FamilyClient.state` and renders one link per applicable group. It shows the nearest catalog place and effective travel limit. Long names wrap. The data section separates deletion from the answer links.

Each link opens `/setup/{key}?from=household`. Grouped questions offer [related answers](../../../../frontend/projects/onboarding/src/lib/wizard/household-edit.ts). Edit drafts live under `draft.edit.<key>` in the current tab. Back discards the unsaved answer. Reloading the open question restores the draft.

`PUT /api/steps/{key}?returnToHousehold=true` sends the answer in the body. `Onboarding.Save` removes obsolete answers and finds the first missing question. A skipped optional answer counts as complete. The household stores the return destination while additional questions remain. Both Today and Ahead wait for completion. Ordinary setup advances to the next question in order.

See the [five acceptance checks](../../../test-plans/change-an-answer.md) for examples.

| Mock | States |
|---|---|
| Household | [default](../../../mocks/pages/household/default.html) · [loading](../../../mocks/pages/household/loading.html) · [error](../../../mocks/pages/household/error.html) · [edge](../../../mocks/pages/household/edge.html) |
| Setup · Faith | [empty](../../../mocks/pages/setup-faith/empty.html) |
| Setup · Location | [saved](../../../mocks/pages/setup-location/saved.html) |
| Delete household | [default](../../../mocks/dialogs/delete-household/default.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-064`](../../../specs/L2.md#l2-064-household-screen-rows) | `L1-014` | Household screen rows |
| [`L2-065`](../../../specs/L2.md#l2-065-edit-from-household) | `L1-014` | Given the Faith row is activated, when the faith question opens and Continue or Back is activated, then the app returns to Household with the new value shown. |
| [`L2-066`](../../../specs/L2.md#l2-066-your-data-section) | `L1-014` | Given Household, when it renders, then a "Your data" section shows "There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them." and a "Delete everything" danger button. |

<details>
<summary>L2-064: Household screen rows · Gap in the spec baseline</summary>

1. Given the Household tab, when it renders, then it shows the heading "Your household", the subline "Change an answer and tomorrow's picks follow.", and rows:
   - You: name
   - Partner: "Luca, 38 · Live music, Cooking, Cycling", only when there is a partner
   - Children: "Leo, 8 · Ada, 5", only when there are kids
   - Faith: the faith, or "Not shared"
   - Where you live: the nearest catalog place
   - Getting about: "No car", "One car" or "Two or more cars", followed by "· up to {n} min"
2. Given each row, when rendered, then it is a single control whose accessible name includes the row label and value.

</details>

<details>
<summary>L2-065: Edit from Household · Gap in the spec baseline</summary>

1. Given the Faith row is activated, when the faith question opens and Continue or Back is activated, then the app returns to Household with the new value shown.
2. Given `home` changes from "Just me" to "Me and my kids", when saved from Household, then the child questions follow in order before returning to Household.
3. Given any answer is changed, when Today is next requested, then the ranking uses the new answer.

</details>

<details>
<summary>L2-066: Your data section · Partial in the spec baseline</summary>

1. Given Household, when it renders, then a "Your data" section shows "There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them." and a "Delete everything" danger button.

</details>

## Diagrams

### System context

A household member can correct a saved preference and inspect the data attached to the browser.

![System context — View and edit a household](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — View and edit a household](diagrams/c4-container.png)

### Components

`Household` opens `Wizard` with a return destination. `Onboarding` identifies newly required steps.

![Components — View and edit a household](diagrams/c4-component.png)

### Class structure

An edit origin distinguishes a return to the summary from an ordinary setup continuation.

![Class structure — View and edit a household](diagrams/class-structure.png)

### Behaviour — Inspect saved rows

The screen derives display values from the saved journey.

![Behaviour — Inspect saved rows — View and edit a household](diagrams/sequence-inspect-saved-rows.png)

### Behaviour — Change a saved answer

An edit returns directly to Household unless it introduces unanswered questions.

![Behaviour — Change a saved answer — View and edit a household](diagrams/sequence-change-a-saved-answer.png)
