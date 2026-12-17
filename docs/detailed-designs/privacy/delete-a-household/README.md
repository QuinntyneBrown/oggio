# Delete a household

## Overview

Deletion removes the browser household, including answers, weekly plans, saved events and sitter dates (L2-247). Outing results derive from those inputs and have no independent household history. For a family with an account, this removes only the household; the account stays signed in. Closing the account is a separate action, [Delete an account](../delete-an-account/README.md) (L2-219).

## Description

The confirmation dialog names the affected people, traps focus and disables both buttons while pending. Busy state also blocks Escape and backdrop dismissal. Failure keeps the dialog open with a retry message.

`DeleteHouseholdHandler` calls `Households.Delete` for the session digest. `HouseholdController.Delete` expires the cookie after deletion and returns 204. `FamilyClient.erase` clears cached state and drafts. The target navigation presents Welcome with a transient confirmation.

The row includes the two bounded arrays in [household records](../../recommendations/fill-saved-and-sitter-carousels/README.md). With accounts enabled, [AccountStore.Forget](../../../../backend/src/Oggio.Api/Accounts/AccountStore.cs) wraps this delete, account detachment, removal of lent keys and removal of the family's [share addresses](../../share/share-an-event/README.md#contacts) in a single transaction. On failure there is no cookie expiry. A later save with the old version cannot recreate the row. A stale cookie on GET or POST returns 401 and expires, so an explicit fresh start can create a new family.

[Database tests](../../../../backend/tests/Oggio.Tests/HouseholdRecordsTests.cs) force a detach failure, retry, replay the old cookie and check household isolation. The [browser journey](../../../../frontend/e2e/live/household.spec.ts) confirms the draft cleanup and one-time Welcome receipt.

| Mock | States |
|---|---|
| Household | [default](../../../mocks/pages/household/default.html) |
| Delete household | [default](../../../mocks/dialogs/delete-household/default.html) · [busy](../../../mocks/dialogs/delete-household/busy.html) · [failed](../../../mocks/dialogs/delete-household/failed.html) |
| Welcome | [deleted](../../../mocks/pages/welcome/deleted.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [DeleteHouseholdHandler.cs](../../../../backend/src/Oggio.Application/Households/DeleteHousehold/DeleteHouseholdHandler.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-070`](../../../specs/L2.md#l2-070-delete-confirmation) | `L1-015` | Given "Delete everything" is activated, when the dialog opens, then it shows "Delete your household?" and "This erases {names}, your weekly plans, your location and every pick we've made. You can't undo it — you'd start again from the first question.", with "Cancel" and "Delete everything". |
| [`L2-071`](../../../specs/L2.md#l2-071-delete-everything) | `L1-015` | Given a valid cookie, when `DELETE /api/household` is called, then the row, its answers, its plans, its saved events and its sitter dates (L2-247) are removed, the cookie is expired, and 204 is returned. |

<details>
<summary>L2-070: Delete confirmation · Partial in the spec baseline</summary>

1. Given "Delete everything" is activated, when the dialog opens, then it shows "Delete your household?" and "This erases {names}, your weekly plans, your location and every pick we've made. You can't undo it — you'd start again from the first question.", with "Cancel" and "Delete everything".
2. Given deletion is in progress, when the dialog renders, then the confirm button reads "Deleting…", both buttons are disabled, and Escape or an outside click does not close it.
3. Given deletion fails, when the response arrives, then "Couldn’t delete. Please try again." is shown and the household remains.
4. Given a household holds saved events or sitter dates (L2-247), when the dialog opens, then its sentence is the same: no screen lists them yet, so none is named. Both are erased with the household (L2-071). When a screen that shows them is specified, the sentence should name them. (Assumption.)

</details>

<details>
<summary>L2-071: Delete everything · Implemented in the spec baseline</summary>

1. Given a valid cookie, when `DELETE /api/household` is called, then the row, its answers, its plans, its saved events and its sitter dates (L2-247) are removed, the cookie is expired, and 204 is returned.
2. Given deletion succeeded, when the client continues, then every `draft.*` sessionStorage key is removed and Welcome shows the deleted state (L2-004).
3. Given the old cookie value is replayed, when any household endpoint is called, then the response is 401.

</details>

## Diagrams

### System context

The household member confirms a permanent deletion before Oggio removes private data.

![System context — Delete a household](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API, relational storage and browser services. The household row holds the private state.

![Containers — Delete a household](diagrams/c4-container.png)

### Components

`DeleteDialog` controls dismissal and `FamilyClient` handles cleanup after `DELETE /api/household` succeeds.

![Components — Delete a household](diagrams/c4-component.png)

### Class structure

The client clears its tab state only after the server completes the deletion.

![Class structure — Delete a household](diagrams/class-structure.png)

### Behaviour — Confirm deletion

Cancellation exits before the request. A pending deletion locks the confirmation controls.

![Behaviour — Confirm deletion — Delete a household](diagrams/sequence-confirm-deletion.png)

### Behaviour — Erase the private row

Local cleanup follows the server acknowledgement.

![Behaviour — Erase the private row — Delete a household](diagrams/sequence-erase-the-private-row.png)
