# Save and restore answers

## Overview

A draft is an unsent answer in the current tab. A saved answer belongs to the household and survives tab closure.

## Description

`Wizard` and `SetupGroup` read the saved household and apply the matching `draft.<groupKey>` in session storage. Reloading a tab restores the draft. A new visit after closing the tab restores the server answers. Input, toggling a chip and opening a card never submit a setup answer.

`Wizard` stores short lists of strings for About you, Faith and Location. An empty Faith list means the visitor cleared the saved selection. Reloading keeps it clear until the visitor selects a faith or skips the group. Navigation invalidates pending location callbacks. [HouseholdFields](../../../../frontend/projects/oggio/src/app/household/fields/household-fields.ts) uses [group drafts](../../../../frontend/projects/oggio/src/app/household/fields/setup-draft.ts) for a partner, children and driving. A person draft retains age as typed and the selected interests. Each child carries its saved position or zero for a new child. The open card is stored separately, including the all-closed state. The saved household supplies original interests and identity. Driving stores the car choice and minutes together. Each input handler writes the draft before returning, so an immediate navigation can recover even the most recent change. An unreadable entry falls back to saved fields.

`FamilyClient.save` sends one JSON object to `PUT /api/steps/{key}` (L2-230). `EditGroupHandler` loads the household, validates every answer of the group against its rules and saves all of it or none. A rejection returns a ProblemDetails `errors` map keyed by field (`partner.age`, `children[1].name`), which the group shows under each field (L2-224). Only success clears the draft and advances the route. [setupFailure](../../../../frontend/projects/api/src/lib/setup-failure.ts) separates a keyed rejection, a plain detail and a failed connection. A keyed rejection opens the affected child and focuses “Some answers need another look.” A detail without keys appears as the alert itself. Losing the connection produces one alert with “Couldn’t save. Please try again.” and a second line, “Your answer is still here.” All three cases keep the draft and the saved household intact.

While the request is pending the primary action shows “Saving…” and a status announces it once. The final weekly group uses “Finishing…”. Back, Skip, the group fields and the primary action are disabled. Each handler ignores a second submit even if it reaches the form directly. [Delayed writes](../../../../frontend/e2e/specs/setup-saving.spec.ts) cover all seven groups. [Retries and correction](../../../../frontend/e2e/specs/setup-recovery.spec.ts) cover a dropped connection, a plain refusal and multiple field errors.

A successful save returns only `{"next":"faith"}` or another applicable key, including `null` after Weekly plans. The client reads `GET /api/household` before publishing the fields and route together. This also picks up a change made meanwhile in another tab. A Household edit uses the same wire contract and preserves the existing Today selection.

[GroupBody](../../../../backend/src/Oggio.Api/Controllers/GroupBody.cs) checks the object shape. [Onboarding.SaveGroup](../../../../backend/src/Oggio.Domain/HouseholdEdit.cs) checks the path and all fields before a single versioned save. Individual keys and excluded groups return 400 with "Return to your current question." Declared and streamed bodies above 16 KiB and lists above ten children fail before a write.

`Onboarding.SetupView` reads an earlier household without rewriting it. It groups name and home, the partner fields, ordered child cards and cars with a travel limit. It preserves skipped faith, empty interests, zero ages, old travel bands and partial answers. The first incomplete group includes the values already known. A completed household reaches Today. A successful Household edit clears the superseded draft and the drafts of people removed by that edit. Unrelated work survives. The [two-tab checks](../../../../frontend/e2e/live/resume.spec.ts) and [reload checks](../../../../frontend/e2e/specs/setup-drafts.spec.ts) cover the same filled, partial and empty form states as the setup mocks.

| Mock | States |
|---|---|
| Setup · About you | [default](../../../mocks/pages/setup-about/default.html) · [empty](../../../mocks/pages/setup-about/empty.html) · [invalid](../../../mocks/pages/setup-about/invalid.html) · [solo](../../../mocks/pages/setup-about/solo.html) · [with-partner](../../../mocks/pages/setup-about/with-partner.html) · [with-kids](../../../mocks/pages/setup-about/with-kids.html) · [removes](../../../mocks/pages/setup-about/removes.html) · [loading](../../../mocks/pages/setup-about/loading.html) · [error](../../../mocks/pages/setup-about/error.html) · [submitting](../../../mocks/pages/setup-about/submitting.html) |
| Setup · Location | [submitting](../../../mocks/pages/setup-location/submitting.html) · [error](../../../mocks/pages/setup-location/error.html) |
| Setup · Partner | [invalid](../../../mocks/pages/setup-partner/invalid.html) · [error](../../../mocks/pages/setup-partner/error.html) · [submitting](../../../mocks/pages/setup-partner/submitting.html) |
| Setup · Weekly plans | [finishing](../../../mocks/pages/setup-plans/submitting.html) · [retry Finish](../../../mocks/pages/setup-plans/finish-error.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [EditGroupHandler.cs](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-006`](../../../specs/L2.md#l2-006-save-each-answer-and-resume) | `L1-002` | Given a valid group, when the visitor activates "Continue", then `PUT /api/steps/{key}` is sent with a JSON object holding the group's answers (L2-230) and the response's `next` group is shown. |
| [`L2-008`](../../../specs/L2.md#l2-008-drafts) | `L1-002` | Given the visitor typed "Ma" into the first name without continuing, when the page reloads, then the field contains "Ma". |
| [`L2-010`](../../../specs/L2.md#l2-010-save-errors-and-double-submits) | `L1-002` | Given a key that is not on the visible path, when `PUT /api/steps/{key}` is sent, then the API returns 400 with detail "Return to your current question." |
| [`L2-230`](../../../specs/L2.md#l2-230-group-answer-contract) | `L1-002` | Seven object bodies, one atomic write, one next key and read compatibility for earlier households. |

<details>
<summary>L2-006: Save each answer and resume · Implemented</summary>

1. Given a valid group, when the visitor activates "Continue", then `PUT /api/steps/{key}` is sent with a JSON object holding the group's answers (L2-230) and the response's `next` group is shown.
2. Given groups saved up to `location`, when the visitor closes the tab and reopens Oggio in the same browser, then setup resumes at `location`.
3. Given a deep link `/setup/{key}` to a group not yet reachable, when it opens, then the app redirects to `/setup/{next}`.
4. Given setup is complete, when the visitor opens `/setup/about`, then the saved answers are shown for editing.
5. Given a group that only part of was answered before the visitor left, when setup resumes, then nothing of it was saved and the group opens with what the draft held (L2-008), or empty.

</details>

<details>
<summary>L2-008: Drafts · Implemented</summary>

1. Given the visitor typed "Ma" into the first name without continuing, when the page reloads, then the field contains "Ma".
2. Given the group saves successfully, when the response arrives, then its `draft.<key>` entry is removed from sessionStorage.
3. Given interest chips were toggled, an age was changed or a child card was added or filled in on a group, when the page reloads, then the same chips are pressed, the same ages show and the same child cards are present with the same card open.
4. Given the slider and the cars choice on `driving` were changed, when the page reloads, then both show the changed values.
5. Given the tab is closed, when a new tab opens Oggio, then no draft from the closed tab is restored.

</details>

<details>
<summary>L2-010: Save errors and double submits · Implemented</summary>

1. Given a key that is not on the visible path, when `PUT /api/steps/{key}` is sent, then the API returns 400 with detail "Return to your current question."
2. Given the server rejects an answer with a ProblemDetails detail, when the response arrives, then the detail is shown, announced, and everything typed is kept (L2-224 criterion 4 for field messages).
3. Given a network failure, when saving, then "Couldn’t save. Please try again." is shown with the line "Your answer is still here."
4. Given a save is in flight, when "Continue" is activated again, then no second request is sent, the button reads "Saving…" and every control of the group is read-only.

</details>

<details>
<summary>L2-230: Group answer contract · Implemented</summary>

1. Given each key, when `PUT /api/steps/{key}` is called, then the body is a JSON object: `about` `{"name": "Maya", "home": "family"}` with `home` one of `solo`, `partner`, `kids`, `family`; `partner` `{"name", "age", "interests": []}`; `children` `{"children": [{"name", "age", "interests": []}]}` in order; `faith` `{"faith": "Catholic"}` or `{"faith": null}`; `location` `{"place": "Ottawa"}` or `{"point": [lat, lon, zone]}` as in L2-020; `driving` `{"cars": 0|1|2, "minutes": 25}`; `commitments` `{}`.
2. Given a group is valid, when it is saved, then the response is `{"next": "<key>"|null}` and the stored household holds the group in one write.
3. Given any field in a group is invalid, when the request is handled, then the API returns 400 ProblemDetails with `detail` "Some answers need another look." and `errors` keyed by field, stores nothing from the group and leaves earlier groups as they were.
4. Given a household whose `home` excludes the partner or the children, when their key is sent, then the API returns 400 "Return to your current question."
5. Given a household started under the one-question-per-screen flow, when it is read, then its saved answers are converted to groups without asking again: `about` is answered when name and home are, `partner` when name, age and interests are, `children` when every child has name, age and interests, `driving` when cars and the limit are. A group with only some of its questions answered is offered again with those answers filled in.
6. Given the old keys, when `PUT /api/steps/{old key}` is called after the release, then the API returns 400 "Return to your current question."
7. Given a request body larger than 16 KB or a group with more than 10 children, when it is sent, then the API returns 400 and stores nothing (L2-093).

</details>

[SQLite contract tests](../../../../backend/tests/Oggio.Tests/SetupGroupTests.cs) · [Body limits](../../../../backend/tests/Oggio.Tests/BodyLimitTests.cs) · [Live journeys](../../../../frontend/e2e/live/household.spec.ts)

## Diagrams

### System context

A visitor can leave an answer unfinished in one tab and resume it after reload.

![System context — Save and restore answers](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, browser services, the HTTP API and relational storage. The household row holds the private state.

![Containers — Save and restore answers](diagrams/c4-container.png)

### Components

`Wizard`, `SetupGroup` and `Plans` use `FamilyClient` for a group save. The three screens share the same rules for interpreting a rejection.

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
