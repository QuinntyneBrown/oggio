# Save and restore answers

## Overview

A draft is an unsent answer in the current tab. A saved answer belongs to the household and survives tab closure.

## Description

A draft is the unsent state of one group in the current tab. A saved answer is the whole group, owned by the household, and survives tab closure.

`Wizard` restores `draft.<groupKey>` as a JSON object before saved values. Text changes, stepper presses and chip toggles update session storage. A busy signal suppresses duplicate submissions and makes every control of the group read-only. Navigation invalidates pending location callbacks.

`FamilyClient.save` sends one JSON object to `PUT /api/steps/{key}` (L2-230). `SaveStepHandler` loads the household, validates every answer of the group against its rules and saves all of it or none. A rejection returns a ProblemDetails `errors` map keyed by field (`partner.age`, `children[1].name`), which the group shows under each field (L2-224). Only success clears the draft and advances the route. A network failure announces "Couldn’t save. Please try again." and keeps what was typed.

**Shipped today:** the client still sends a string array per question and saves each question separately.

| Mock | States |
|---|---|
| Setup · About you | [default](../../../mocks/pages/setup-about/default.html) · [empty](../../../mocks/pages/setup-about/empty.html) · [invalid](../../../mocks/pages/setup-about/invalid.html) · [solo](../../../mocks/pages/setup-about/solo.html) · [with-partner](../../../mocks/pages/setup-about/with-partner.html) · [with-kids](../../../mocks/pages/setup-about/with-kids.html) · [loading](../../../mocks/pages/setup-about/loading.html) · [error](../../../mocks/pages/setup-about/error.html) · [submitting](../../../mocks/pages/setup-about/submitting.html) |
| Setup · Location | [submitting](../../../mocks/pages/setup-location/submitting.html) · [error](../../../mocks/pages/setup-location/error.html) |
| Setup · Partner | [invalid](../../../mocks/pages/setup-partner/invalid.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-006`](../../../specs/L2.md#l2-006-save-each-answer-and-resume) | `L1-002` | Given a valid group, when the visitor activates "Continue", then `PUT /api/steps/{key}` is sent with a JSON object holding the group's answers (L2-230) and the response's `next` group is shown. |
| [`L2-008`](../../../specs/L2.md#l2-008-drafts) | `L1-002` | Given the visitor typed "Ma" into the first name without continuing, when the page reloads, then the field contains "Ma". |
| [`L2-010`](../../../specs/L2.md#l2-010-save-errors-and-double-submits) | `L1-002` | Given a key that is not on the visible path, when `PUT /api/steps/{key}` is sent, then the API returns 400 with detail "Return to your current question." |

<details>
<summary>L2-006: Save each answer and resume · Partial in the spec baseline</summary>

1. Given a valid group, when the visitor activates "Continue", then `PUT /api/steps/{key}` is sent with a JSON object holding the group's answers (L2-230) and the response's `next` group is shown.
2. Given groups saved up to `location`, when the visitor closes the tab and reopens Oggio in the same browser, then setup resumes at `location`.
3. Given a deep link `/setup/{key}` to a group not yet reachable, when it opens, then the app redirects to `/setup/{next}`.
4. Given setup is complete, when the visitor opens `/setup/about`, then the saved answers are shown for editing.
5. Given a group that only part of was answered before the visitor left, when setup resumes, then nothing of it was saved and the group opens with what the draft held (L2-008), or empty.

</details>

<details>
<summary>L2-008: Drafts · Partial in the spec baseline</summary>

1. Given the visitor typed "Ma" into the first name without continuing, when the page reloads, then the field contains "Ma".
2. Given the group saves successfully, when the response arrives, then its `draft.<key>` entry is removed from sessionStorage.
3. Given interest chips were toggled, an age was changed or a child card was added or filled in on a group, when the page reloads, then the same chips are pressed, the same ages show and the same child cards are present with the same card open.
4. Given the slider and the cars choice on `driving` were changed, when the page reloads, then both show the changed values.
5. Given the tab is closed, when a new tab opens Oggio, then no draft from the closed tab is restored.

</details>

<details>
<summary>L2-010: Save errors and double submits · Partial in the spec baseline</summary>

1. Given a key that is not on the visible path, when `PUT /api/steps/{key}` is sent, then the API returns 400 with detail "Return to your current question."
2. Given the server rejects an answer with a ProblemDetails detail, when the response arrives, then the detail is shown, announced, and everything typed is kept (L2-224 criterion 4 for field messages).
3. Given a network failure, when saving, then "Couldn’t save. Please try again." is shown with the line "Your answer is still here."
4. Given a save is in flight, when "Continue" is activated again, then no second request is sent, the button reads "Saving…" and every control of the group is read-only.

</details>

## Diagrams

### System context

A visitor can leave an answer unfinished in one tab and resume it after reload.

![System context — Save and restore answers](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, browser services, the HTTP API and relational storage. The household row holds the private state.

![Containers — Save and restore answers](diagrams/c4-container.png)

### Components

`Wizard` updates `sessionStorage` during input and delegates submission to `FamilyClient`.

![Components — Save and restore answers](diagrams/c4-component.png)

### Class structure

The client owns the draft while the server owns the saved journey.

![Class structure — Save and restore answers](diagrams/class-structure.png)

### Behaviour — Restore a draft

A reload in the same tab restores an unfinished answer.

![Behaviour — Restore a draft — Save and restore answers](diagrams/sequence-restore-a-draft.png)

### Behaviour — Submit an answer

A server rejection leaves the form available for correction.

![Behaviour — Submit an answer — Save and restore answers](diagrams/sequence-submit-an-answer.png)
