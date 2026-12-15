# View and edit a household

## Overview

Household brings saved people, preferences and privacy controls into one view. Each row opens the question that owns its value.

## Description

The [Household component](../../../../frontend/projects/oggio/src/app/household/household.ts) reads `FamilyClient.state` and renders one link per applicable group. It shows the nearest catalog place and effective travel limit. Long names wrap. The data section separates deletion from the answer links.

Household lists three groups: People (you, partner, children), Place and travel, and Faith. Each row opens `/household/edit/{key}`, where one group is edited with the same form as in setup, inside the app shell ([edit one group from Household](../edit-one-group-from-household/README.md)). Edit drafts live under `draft.edit.<key>` in the current tab. Cancel discards the unsaved edit.

`PUT /api/steps/{key}?returnToHousehold=true` sends the group object in the body. `Onboarding.Save` removes obsolete answers and finds the first missing group. A skipped optional answer counts as complete. The household stores the return destination while another group remains. Both Today and Ahead wait for completion. A saved edit returns to Household with “Saved. Tomorrow’s picks will follow your new answer.”

**Shipped today:** the links open `/setup/{key}?from=household` and relate answers by question.

See the [five acceptance checks](../../../test-plans/change-an-answer.md) for examples.

| Mock | States |
|---|---|
| Household | [default](../../../mocks/pages/household/default.html) · [loading](../../../mocks/pages/household/loading.html) · [error](../../../mocks/pages/household/error.html) · [edge](../../../mocks/pages/household/edge.html) |
| Setup · Faith | [empty](../../../mocks/pages/setup-faith/empty.html) |
| Setup · Location | [saved](../../../mocks/pages/setup-location/saved.html) |
| Edit answer | [default](../../../mocks/pages/household-edit/default.html) · [about](../../../mocks/pages/household-edit/about.html) · [partner](../../../mocks/pages/household-edit/partner.html) · [child-name](../../../mocks/pages/household-edit/child-name.html) · [faith](../../../mocks/pages/household-edit/faith.html) · [location](../../../mocks/pages/household-edit/location.html) · [driving](../../../mocks/pages/household-edit/driving.html) · [invalid](../../../mocks/pages/household-edit/invalid.html) · [loading](../../../mocks/pages/household-edit/loading.html) · [error](../../../mocks/pages/household-edit/error.html) · [saving](../../../mocks/pages/household-edit/saving.html) |
| Delete household | [default](../../../mocks/dialogs/delete-household/default.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-064`](../../../specs/L2.md#l2-064-household-screen-rows) | `L1-014` | Given the Household tab, when it renders, then it shows the heading "Your household", the subline "Change an answer and tomorrow's picks follow.", and three groups, each under a level-2 heading and a hairline list: |
| [`L2-065`](../../../specs/L2.md#l2-065-edit-from-household) | `L1-014` | Given a row of Household is activated, when its group opens at `/household/edit/{about|partner|children|faith|location|driving}`, then it shows the fields of that group as in setup (L2-012 to L2-023) filled with the saved answers, laid out as in L2-229. |
| [`L2-066`](../../../specs/L2.md#l2-066-your-data-section) | `L1-014` | Given Household, when it renders, then a "Your data" section shows "There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them." and a "Delete everything" danger button. |

<details>
<summary>L2-064: Household screen rows · Partial in the spec baseline</summary>

1. Given the Household tab, when it renders, then it shows the heading "Your household", the subline "Change an answer and tomorrow's picks follow.", and three groups, each under a level-2 heading and a hairline list:
   - People: You (the name); Partner ("Luca, 38 · Live music, Cooking, Cycling", only when there is a partner); Children ("Leo, 8 · Ada, 5", only when there are kids)
   - Place & travel: Where you live (the nearest catalog place); Getting about ("No car", "One car" or "Two or more cars", followed by "· up to {n} min")
   - Faith: Faith (the faith, or "Not shared")
2. Given each row, when rendered, then it is a single control whose accessible name includes the row label and value, with a chevron; from SM the label and the value sit side by side (the label 9 rem wide).
3. From LG, Appearance and Your data sit beside the saved answers. On narrower screens they follow the list.
4. Given the visitor returns from a saved edit (L2-065), when Household renders, then a toast with the tone of success reads "Saved. Tomorrow’s picks will follow your new answer." with an "OK" action, announced politely.
5. Given the old order (You, Partner, Children, Faith, Where you live, Getting about), when Household renders, then it is not used; Faith is the last group.

</details>

<details>
<summary>L2-065: Edit from Household · Partial in the spec baseline</summary>

1. Given a row of Household is activated, when its group opens at `/household/edit/{about|partner|children|faith|location|driving}`, then it shows the fields of that group as in setup (L2-012 to L2-023) filled with the saved answers, laid out as in L2-229.
2. Given the answers are valid and changed, when "Save changes" is activated, then `PUT /api/steps/{key}` is sent (L2-230), the app returns to Household and shows the toast of L2-064 criterion 4.
3. Given "Cancel", the back arrow, the link "Your household" or the browser's Back is used, when the edit is open, then Household shows with nothing saved and no confirmation is asked.
4. Given `home` changes in `about` from "Just me" to include a partner or kids, when "Save changes" is activated, then `about` is saved and the group that is now missing (`partner`, then `children`) opens in the same edit form with "Save changes" until none is missing, and then Household shows. Given `home` changes to exclude a partner or kids, then their answers are deleted (L2-007).
5. Given any answer is changed, when Today is next requested, then the ranking uses the new answer, from tomorrow's picks (today's stay).
6. Given the Faith edit, when the selected chip is pressed again so none is selected and "Save changes" is activated, then the saved faith is removed (L2-018 criterion 3). "Save changes" is enabled with none selected, and the edit has no "Skip this question".
7. Given the Where you live edit, when it renders, then the field shows the placeholder "Saved location" rather than the original text and "Save changes" is enabled (L2-021 criterion 2).
8. Given a finished household, when the edit opens, then the section name replaces setup progress (no progress bar, no aside).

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
