# Restart setup

## Overview

An unfinished household can start again. A separate, one-time acknowledgement tells a visitor when deletion from Household has succeeded.

## Description

`FamilyClient.erase()` deletes the household before clearing its signal and every tab-local `draft.*` key. The proposed Welcome action chains `open()` only after success and then opens the `about` group. A failed delete keeps the old journey available for retry.

Deletion from Household sets a transient flag in memory before routing to Welcome. A reload clears the flag. If creating a replacement fails after deletion, the retry starts at creation.

**Proposed design elements** — `Welcome`, `HouseholdPage`.

| Mock | States |
|---|---|
| Welcome | [resume](../../../mocks/pages/welcome/resume.html) · [deleted](../../../mocks/pages/welcome/deleted.html) · [error](../../../mocks/pages/welcome/error.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-003`](../../../specs/L2.md#l2-003-start-over) | `L1-001` | Given the resume state, when the visitor activates "Start over", then `DELETE /api/household` is sent, every `draft.*` key is removed from sessionStorage, a new household is created and the `about` group is shown empty. |
| [`L2-004`](../../../specs/L2.md#l2-004-deleted-confirmation) | `L1-001` | Given a household was just deleted from Household, when Welcome renders, then it shows a status toast reading "Everything’s deleted. Your household is gone from Oggio." over the first-visit landing screen (above the sticky footer below MD, and 40 px from the bottom from MD). |

<details>
<summary>L2-003: Start over · Partial in the spec baseline</summary>

"Start over" discards the unfinished household and begins again.

1. Given the resume state, when the visitor activates "Start over", then `DELETE /api/household` is sent, every `draft.*` key is removed from sessionStorage, a new household is created and the `about` group is shown empty.
2. Given the delete request fails, when "Start over" is activated, then the visitor stays on Welcome and sees "Couldn’t delete. Please try again."

</details>

<details>
<summary>L2-004: Deleted confirmation · Gap in the spec baseline</summary>

1. Given a household was just deleted from Household, when Welcome renders, then it shows a status toast reading "Everything’s deleted. Your household is gone from Oggio." over the first-visit landing screen (above the sticky footer below MD, and 40 px from the bottom from MD).
2. Given the deleted message is shown, when the visitor reloads the page, then the message is no longer shown.

</details>

## Diagrams

### System context

The visitor chooses whether deletion leads to a fresh setup or a confirmation.

![System context — Restart setup](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and browser services.

![Containers — Restart setup](diagrams/c4-container.png)

### Components

`FamilyClient` coordinates server deletion and draft cleanup. `Welcome` creates another session only on the restart path.

![Components — Restart setup](diagrams/c4-component.png)

### Class structure

The erase operation and the create operation have separate outcomes.

![Class structure — Restart setup](diagrams/class-structure.png)

### Behaviour — Replace an unfinished household

The replacement starts with an empty name after deletion succeeds.

![Behaviour — Replace an unfinished household — Restart setup](diagrams/sequence-replace-an-unfinished-household.png)

### Behaviour — Acknowledge deletion

The confirmation belongs to a single visit to Welcome.

![Behaviour — Acknowledge deletion — Restart setup](diagrams/sequence-acknowledge-deletion.png)
