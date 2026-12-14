# Save and restore answers

## Overview

A draft is an unsent answer in the current tab. A saved answer belongs to the household and survives tab closure.

## Description

`Wizard` restores `draft.<stepKey>` before saved values. Text changes and chip toggles update session storage. A busy signal suppresses duplicate submissions. Navigation invalidates pending location callbacks.

`FamilyClient.save` sends a string array to `PUT /api/steps/{key}`. `SaveStepHandler` loads the household, validates the visible key and saves through `Households`. Only success clears the draft and advances the route. Rejection announces the detail or the network fallback.

| Mock | States |
|---|---|
| Setup · First name | [default](../../../mocks/pages/setup-name/default.html) · [empty](../../../mocks/pages/setup-name/empty.html) · [loading](../../../mocks/pages/setup-name/loading.html) · [error](../../../mocks/pages/setup-name/error.html) · [invalid](../../../mocks/pages/setup-name/invalid.html) · [submitting](../../../mocks/pages/setup-name/submitting.html) |
| Setup · Location | [submitting](../../../mocks/pages/setup-location/submitting.html) · [error](../../../mocks/pages/setup-location/error.html) |
| Setup · Partner’s interests | [invalid](../../../mocks/pages/setup-partner-interests/invalid.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-006`](../../../specs/L2.md#l2-006-save-each-answer-and-resume) | `L1-002` | Given a valid answer, when the visitor activates "Continue", then `PUT /api/steps/{key}` is sent with a JSON string array and the response's `next` question is shown. |
| [`L2-008`](../../../specs/L2.md#l2-008-drafts) | `L1-002` | Given the visitor typed "Ma" into `name` without continuing, when the page reloads, then the field contains "Ma". |
| [`L2-010`](../../../specs/L2.md#l2-010-save-errors-and-double-submits) | `L1-002` | Given a key that is not on the visible path, when `PUT /api/steps/{key}` is sent, then the API returns 400 with detail "Return to your current question." |

<details>
<summary>L2-006: Save each answer and resume · Implemented in the spec baseline</summary>

1. Given a valid answer, when the visitor activates "Continue", then `PUT /api/steps/{key}` is sent with a JSON string array and the response's `next` question is shown.
2. Given answers saved up to `location`, when the visitor closes the tab and reopens Oggio in the same browser, then setup resumes at `location`.
3. Given a deep link `/setup/{key}` to a question not yet reachable, when it opens, then the app redirects to `/setup/{next}`.
4. Given setup is complete, when the visitor opens `/setup/name`, then the saved answer is shown for editing.

</details>

<details>
<summary>L2-008: Drafts · Implemented in the spec baseline</summary>

1. Given the visitor typed "Ma" into `name` without continuing, when the page reloads, then the field contains "Ma".
2. Given the answer saves successfully, when the response arrives, then `draft.name` is removed from sessionStorage.
3. Given chips were toggled on an interests step, when the page reloads, then the same chips are pressed.
4. Given the tab is closed, when a new tab opens Oggio, then no draft from the closed tab is restored.

</details>

<details>
<summary>L2-010: Save errors and double submits · Implemented in the spec baseline</summary>

1. Given a key that is not on the visible path, when `PUT /api/steps/{key}` is sent, then the API returns 400 with detail "Return to your current question."
2. Given the server rejects an answer with a ProblemDetails detail, when the response arrives, then the detail is shown, announced, and the typed answer is kept.
3. Given a network failure, when saving, then "Couldn’t save. Please try again." is shown.
4. Given a save is in flight, when "Continue" is activated again, then no second request is sent.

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
