# Gate outings on completed setup

## Overview

The setup gate keeps outing calculations tied to a complete household. A location alone gives insufficient information about recurring plans.

## Description

The Angular `resume` guard uses the journey returned by `FamilyClient`. A non-null `next` sends tab requests back to setup. Groups that are already reachable still allow corrections. A group that is half-filled is not saved, so a household is gated on the last group saved whole, never on a partly answered one.

Both outing handlers call `Schedule.Build`. `Household.ReadyHome()` requires a home and a cleared resume key before time-zone conversion. The API maps failure to 400 with the setup detail.

| Mock | States |
|---|---|
| Setup · Weekly plans | [default](../../../mocks/pages/setup-plans/default.html) |
| Today | [default](../../../mocks/pages/today/default.html) |

**Implementation references** — [app.routes.ts](../../../../frontend/projects/oggio/src/app/app.routes.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [Household.cs](../../../../backend/src/Oggio.Domain/Household.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-011`](../../../specs/L2.md#l2-011-setup-gate) | `L1-002` | Given setup is incomplete, when `GET /api/today` or `GET /api/forecast` is called, then the API returns 400 with detail "Finish setup first." |

<details>
<summary>L2-011: Setup gate · Implemented in the spec baseline</summary>

1. Given setup is incomplete, when `GET /api/today` or `GET /api/forecast` is called, then the API returns 400 with detail "Finish setup first."
2. Given setup is incomplete, when the visitor opens `/today`, `/ahead`, `/plans` or `/household`, then the app redirects to `/setup/{next}`.

</details>

## Diagrams

### System context

Oggio postpones recommendations until the household finishes setup.

![System context — Gate outings on completed setup](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — Gate outings on completed setup](diagrams/c4-container.png)

### Components

The `resume` guard selects the route. `Household.ReadyHome` protects the calculation itself.

![Components — Gate outings on completed setup](diagrams/c4-component.png)

### Class structure

The route guard and the domain check enforce the same completion condition at different boundaries.

![Class structure — Gate outings on completed setup](diagrams/class-structure.png)

### Behaviour — Guard a tab

The route guard selects the saved question before rendering any protected tab.

![Behaviour — Guard a tab — Gate outings on completed setup](diagrams/sequence-guard-a-tab.png)

### Behaviour — Reject an early query

The domain check also protects direct HTTP calls.

![Behaviour — Reject an early query — Gate outings on completed setup](diagrams/sequence-reject-an-early-query.png)
