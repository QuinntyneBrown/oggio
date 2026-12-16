# Record or remove faith

## Overview

An optional faith answer informs community event ranking. Skipping records a completed question with no preference.

## Description

The `faith` group keeps its own screen. `Wizard` offers nine named choices. Activating the selected chip clears it. Continue requires a selection while Skip submits `{"faith":null}`. The server stores an empty selection. The same operation removes a prior preference during Household editing.

`Onboarding.SaveGroup` accepts zero or one catalog value. The household row holds the answer. Discovery, external requests, diagnostic attributes and event links omit it.

| Mock | States |
|---|---|
| Setup · Faith | [default](../../../mocks/pages/setup-faith/default.html) · [empty](../../../mocks/pages/setup-faith/empty.html) · [loading](../../../mocks/pages/setup-faith/loading.html) · [error](../../../mocks/pages/setup-faith/error.html) · [submitting](../../../mocks/pages/setup-faith/submitting.html) |
| Household | [default](../../../mocks/pages/household/default.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [EditGroupHandler.cs](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-017`](../../../specs/L2.md#l2-017-faith-question) | `L1-004` | Given the `faith` question, when it renders, then it shows "Does your family follow a faith?" and the lead "It helps us suggest festivals and community events, and steer clear of clashes with services. Entirely optional." It offers single-select chips "Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh", "Buddhist", "Something else", "No faith", and shows the note "We never share this, and you can change or remove it any time from Household." |
| [`L2-018`](../../../specs/L2.md#l2-018-faith-data-protection) | `L1-004` | Given a stored faith, when any outbound request is made by the API or the discovery job, then the faith value is absent from the URL, headers and body. |

<details>
<summary>L2-017: Faith question · Gap in the spec baseline</summary>

1. Given the `faith` question, when it renders, then it shows "Does your family follow a faith?" and the lead "It helps us suggest festivals and community events, and steer clear of clashes with services. Entirely optional." It offers single-select chips "Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh", "Buddhist", "Something else", "No faith", and shows the note "We never share this, and you can change or remove it any time from Household."
2. Given no chip is selected, when it renders, then "Continue" is disabled and "Skip this question" is offered.
3. Given "Skip this question" is activated, when saved, then an empty array is stored and the next question shows.
4. Given the selected chip is activated again by pointer or Space, when it clears, then no faith is selected.
5. Given a value outside the list, when submitted, then the API returns 400 "Choose an option."

</details>

<details>
<summary>L2-018: Faith data protection · Partial in the spec baseline</summary>

1. Given a stored faith, when any outbound request is made by the API or the discovery job, then the faith value is absent from the URL, headers and body.
2. Given a stored faith, when server logs and telemetry are inspected after a save, then the value does not appear.
3. Given a stored faith, when the visitor skips the faith question from Household, then the stored value is removed.

</details>

## Diagrams

### System context

The visitor controls whether faith participates in later ranking.

![System context — Record or remove faith](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Record or remove faith](diagrams/c4-container.png)

### Components

`EditGroupHandler` persists a validated choice or an empty selection in the household document.

![Components — Record or remove faith](diagrams/c4-component.png)

### Class structure

An empty answer marks completion and removes the previous preference.

![Class structure — Record or remove faith](diagrams/class-structure.png)

### Behaviour — Save or skip faith

Skipping replaces the previous answer and prevents later ranking adjustments.

![Behaviour — Save or skip faith — Record or remove faith](diagrams/sequence-save-or-skip-faith.png)
