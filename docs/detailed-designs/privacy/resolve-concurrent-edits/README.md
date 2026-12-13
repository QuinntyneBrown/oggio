# Resolve concurrent edits

## Overview

Two tabs can read the same household version. A concurrent edit occurs when one request changes that row between another request’s read and write.

## Description

`FamilyDb` configures `FamilyRow.Version` as a concurrency token. `Households.Save` serializes the aggregate, sets a new GUID and updates using the original version. A mismatch raises `DbUpdateConcurrencyException`.

The API maps the exception to 409. The target recovery keeps the local draft, reloads the current journey and requests a deliberate resubmission. The token protects overlapping database transactions. Sequential edits that load a newer version use that version.

| Mock | States |
|---|---|
| Setup · First name | [error](../../../mocks/pages/setup-name/error.html) |
| Add or change a plan | [failed](../../../mocks/dialogs/plan-editor/failed.html) |

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs) · [FamilyDb.cs](../../../../backend/src/Oggio.Infrastructure/FamilyDb.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-069`](../../../specs/L2.md#l2-069-concurrent-edits) | `L1-015` | Given two tabs save the same household concurrently, when the second write conflicts, then it returns 409 and the first write is preserved. |

<details>
<summary>L2-069: Concurrent edits · Implemented in the spec baseline</summary>

1. Given two tabs save the same household concurrently, when the second write conflicts, then it returns 409 and the first write is preserved.

</details>

## Diagrams

### System context

Two household members sharing a browser receive an explicit conflict when their saves overlap.

![System context — Resolve concurrent edits](diagrams/c4-context.png)

### Containers

The feature spans the HTTP API and relational storage. The household row holds the private state.

![Containers — Resolve concurrent edits](diagrams/c4-container.png)

### Components

`FamilyDb` checks the original version during the update. The API translates a conflict into an HTTP response.

![Components — Resolve concurrent edits](diagrams/c4-component.png)

### Class structure

The original row version is part of the update condition.

![Class structure — Resolve concurrent edits](diagrams/class-structure.png)

### Behaviour — Compete for one version

Only the first update against a shared original version succeeds.

![Behaviour — Compete for one version — Resolve concurrent edits](diagrams/sequence-compete-for-one-version.png)
