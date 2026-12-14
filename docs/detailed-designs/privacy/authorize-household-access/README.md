# Authorize household access

## Overview

A household request acts on the record identified by the browser cookie. The client supplies no household identifier in the request body.

## Description

`BrowserSession.Current` ignores cookies of the wrong length. `Require` rejects an absent digest. `IHouseholds.Require` also rejects a digest without a row. The same lookup scopes steps, commitments and outings.

Opening a session is the creation exception. A matching POST reuses the journey and leaves the cookie untouched. An unknown token can initiate a new session without recovering deleted data.

| Mock | States |
|---|---|
| Welcome | [resume](../../../mocks/pages/welcome/resume.html) |
| Household | [default](../../../mocks/pages/household/default.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [BrowserSession.cs](../../../../backend/src/Oggio.Api/BrowserSession.cs) · [GetHouseholdHandler.cs](../../../../backend/src/Oggio.Application/Households/GetHousehold/GetHouseholdHandler.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs) · [OpenHouseholdHandler.cs](../../../../backend/src/Oggio.Application/Households/OpenHousehold/OpenHouseholdHandler.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-068`](../../../specs/L2.md#l2-068-household-access) | `L1-015` | Given a valid cookie for an existing row, when `POST /api/household` is called, then it returns 200 with the journey and no new cookie. |

<details>
<summary>L2-068: Household access · Implemented in the spec baseline</summary>

1. Given a valid cookie for an existing row, when `POST /api/household` is called, then it returns 200 with the journey and no new cookie.
2. Given no cookie, or a cookie for no row, when `GET /api/household`, `PUT /api/steps/{key}`, a plans endpoint, today or forecast is called, then the response is 401.

</details>

## Diagrams

### System context

Oggio scopes access to the household represented by the current cookie.

![System context — Authorize household access](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Authorize household access](diagrams/c4-container.png)

### Components

`BrowserSession` resolves the cookie and the handler checks that the corresponding row still exists.

![Components — Authorize household access](diagrams/c4-component.png)

### Class structure

A valid token shape and a matching row are separate checks.

![Class structure — Authorize household access](diagrams/class-structure.png)

### Behaviour — Read a protected journey

Both a missing cookie and a deleted record yield 401 on protected reads.

![Behaviour — Read a protected journey — Authorize household access](diagrams/sequence-read-a-protected-journey.png)

### Behaviour — Resume an existing session

The matching record prevents a second household from being created.

![Behaviour — Resume an existing session — Authorize household access](diagrams/sequence-resume-an-existing-session.png)
