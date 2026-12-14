# Welcome and resume a household

## Overview

Oggio ties a household to one browser. Welcome lets a visitor choose when to begin and identifies the first unfinished question on a return visit.

## Description

The proposed `Welcome` screen reads the existing journey through `GET /api/household`. The current `FamilyClient.open()` posts eagerly, so a separate read operation on `Family` distinguishes absence (401) from an outage. The browser keeps the cookie HttpOnly.

A pending read reserves the layout. An incomplete journey supplies the saved name when present and the question matching `next`. A complete journey redirects to `/today`. The sample illustration joins the action column from 768 px.

**Proposed design elements** — `Welcome`.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) · [resume](../../../mocks/pages/welcome/resume.html) · [loading](../../../mocks/pages/welcome/loading.html) · [error](../../../mocks/pages/welcome/error.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [GetHouseholdHandler.cs](../../../../backend/src/Oggio.Application/Households/GetHousehold/GetHouseholdHandler.cs) · [OpenHouseholdHandler.cs](../../../../backend/src/Oggio.Application/Households/OpenHousehold/OpenHouseholdHandler.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-001`](../../../specs/L2.md#l2-001-first-visit-welcome) | `L1-001` | A browser without a household cookie opens on the Welcome screen. |
| [`L2-002`](../../../specs/L2.md#l2-002-resume-state) | `L1-001` | A visitor whose household exists but whose setup is unfinished sees where they stopped. |

<details>
<summary>L2-001: First-visit welcome · Gap in the spec baseline</summary>

A browser without a household cookie opens on the Welcome screen.

1. Given no `__Host-oggio` cookie, when the visitor opens `/`, then the page shows the heading "One good thing to do today, picked for your family.", the body "Answer a few questions once. Each morning we check what's on nearby and keep only what fits your people and your plans.", a "Get started" button and the note "No sign-up. About three minutes."
2. Given the Welcome screen, when the visitor activates "Get started", then a household is created (`POST /api/household`) and the first question (`name`) is shown.
3. Given the Welcome screen at XS, when it renders, then the wordmark is at the top and the buttons sit in the bottom third of the viewport.
4. Given the Welcome screen at MD or wider, when it renders, then a second column shows a full-height illustration with a sample pick card.

</details>

<details>
<summary>L2-002: Resume state · Partial in the spec baseline</summary>

A visitor whose household exists but whose setup is unfinished sees where they stopped.

1. Given a household with a saved name "Maya" and `next = "faith"`, when the visitor opens `/`, then the page shows "Welcome back, Maya.", "Your answers are saved. You stopped at" and the quoted question for `faith`.
2. Given the resume state, when the visitor activates "Carry on", then the app navigates to `/setup/faith` with earlier answers intact.
3. Given a household with no saved name, when the visitor opens `/`, then the resume state shows "Welcome back." without a name.
4. Given a household whose setup is complete, when the visitor opens `/`, then the app navigates to `/today`.

</details>

## Diagrams

### System context

Visitors can inspect saved progress before deciding whether to continue.

![System context — Welcome and resume a household](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — Welcome and resume a household](diagrams/c4-container.png)

### Components

`Welcome` reads the journey through `FamilyClient` before it offers creation or resumption.

![Components — Welcome and resume a household](diagrams/c4-component.png)

### Class structure

The existing journey supplies both the greeting and the next question.

![Class structure — Welcome and resume a household](diagrams/class-structure.png)

### Behaviour — Inspect a returning session

The saved question determines the destination of Carry on.

![Behaviour — Inspect a returning session — Welcome and resume a household](diagrams/sequence-inspect-a-returning-session.png)

### Behaviour — Start a new household

Get started creates the browser session exactly once while the action is busy.

![Behaviour — Start a new household — Welcome and resume a household](diagrams/sequence-start-a-new-household.png)
