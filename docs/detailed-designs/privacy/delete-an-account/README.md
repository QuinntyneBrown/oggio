# Delete an account

## Overview

"Delete account" on My Account closes a family's Oggio account and erases the household with it. The design draws a button under a rule, a dialog "Delete your Oggio account?", a "Deleting…" state and, after about 800 ms, a return to the signed-out Welcome. There is no grace period and no undo, because the dialog says "You can’t undo this."

**erase** — remove rows permanently in one transaction
**deletion ledger** — the account's internal id and the time, kept for 35 days so a restored backup deletes again
**idempotency key** — a UUID made when the dialog opens, so a retry after a lost answer is safe

Deleting the account differs from [deleting a household](../delete-a-household/README.md). "Delete everything" on Household removes the household and keeps the account, its sessions and its settings (L2-219). A household with no account has only that action. Google's own account is never touched, and Oggio holds no Google token to revoke.

## Description

`YourData` places "Delete account" after a rule and the sentence "Closing your account deletes it all. Only want to start your household again? Do that from Household." `DeleteAccountDialog` opens as an alert dialog titled "Delete your Oggio account?" with the design's line, and focuses "Keep my account". Esc, the close button, the backdrop and "Keep my account" close it without a request and return focus to "Delete account" (L2-216). It asks for nothing more: no password exists, and the design draws no typed confirmation.

Confirming calls `AccountApi.deleteAccount(key)`, which sends `DELETE /api/account` with an `Idempotency-Key`. The dialog goes busy within 100 ms: both buttons and the close button are disabled, the confirm button reads "Deleting…" and Esc does nothing. On 204 `BrowserCleaner.clear` drops account values, the `draft.*` keys, the theme choice and account cache entries, and the router goes to Welcome, which shows its deleted state. On a failure, a timeout after 10 seconds, a 5xx or a 429 the dialog stays open with "Couldn’t delete your account. Please try again." and "Nothing was deleted.", and focus moves to "Delete account" (L2-217).

`AccountStore.Erase` runs one transaction that deletes the account, sessions, push subscriptions, email preferences and unsubscribe tokens, exports with their files and tokens, the people saved for [sharing](../../share/share-an-event/README.md) with any queued shares and the stops recorded against this sender, and the attached household with its members, answers, location, plans, saved events, sitter dates and stored picks. The same transaction writes the ledger row and the optional retry digest. The controller reports counts and a salted session hash after commit. It clears `__Host-oggio-session`, and `__Host-oggio` when that cookie points at the deleted household. A retry with the same key within 24 hours answers 204 even though the session is gone. Another browser receives 401 on its next request and is shown Welcome as a first visit, with no message (L2-218, L2-205). A pending export is cancelled and its link answers as expired.

Backups lose the data within 35 days. No email is sent on deletion and the dialog asks for no new sign-in; a stolen session could delete an account, which is recorded as a risk with two unadopted mitigations (L2-220).

The [offline recovery command](../../../deployment.md#recovery) reads the original database and writes only to `oggio-restored`. It reuses `AccountDeletion.Remove` inside one transaction. It carries the original marker times forward and refuses to proceed if the copy still contains an account absent from the source.

[Acceptance coverage](../../../test-plans/account-recovery.md) includes interrupted replay, deletion during export, retry retention, isolation, rollback and latency.

**Mocks** — [Your data](../../../mocks/pages/account/default.html) · [Default](../../../mocks/dialogs/account-delete/default.html) · [Deleting](../../../mocks/dialogs/account-delete/busy.html) · [Failed](../../../mocks/dialogs/account-delete/failed.html) · [Welcome after deleting](../../../mocks/pages/welcome/deleted.html) · [Household, signed in](../../../mocks/pages/household/signed-in.html). The failed dialog is derived, not drawn in Magic Patterns.

**Design system** — [Data panel](../../../design-system/components/data-panel.html) · [Dialog](../../../design-system/components/dialog.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-210`](../../../specs/L2.md#l2-210-your-data-section) | `L1-028`, `L1-015` | The section shall hold the delete action after a rule and a sentence that points to Household for starting over. |
| [`L2-216`](../../../specs/L2.md#l2-216-delete-your-oggio-account-the-confirmation) | `L1-028`, `L1-015` | The action shall open an alert dialog with the design's title and words, focus Keep my account, trap focus and close on Esc without sending anything. |
| [`L2-217`](../../../specs/L2.md#l2-217-deleting-the-account-busy-done-and-failed) | `L1-028`, `L1-015` | Confirming shall show a busy state, then clear the browser and open Welcome's deleted state, or fail with a retry that keeps the account. |
| [`L2-218`](../../../specs/L2.md#l2-218-the-account-deletion-endpoint-and-what-it-removes) | `L1-028`, `L1-015`, `L1-021` | DELETE shall remove the account, sessions, push subscriptions, preferences, exports and household in one transaction, be safe to repeat, and leave backups within 35 days. |
| [`L2-219`](../../../specs/L2.md#l2-219-delete-account-and-delete-household-are-different-and-say-so) | `L1-028`, `L1-015` | Delete everything on Household shall keep the account; Delete account shall remove both; each screen shall say the other exists. |
| [`L2-220`](../../../specs/L2.md#l2-220-export-and-deletion-security-and-privacy) | `L1-028`, `L1-021` | The endpoint shall be limited to the caller's account, refuse cross-site requests, be rate limited and audited without personal data; the risk of no re-authentication is recorded. |
| [`L2-221`](../../../specs/L2.md#l2-221-your-data-layout-and-accessibility) | `L1-028`, `L1-019`, `L1-020` | The dialog shall be a named alert dialog with 44 px targets, stacked buttons below MD and no motion under reduced motion. |
| [`L2-222`](../../../specs/L2.md#l2-222-export-and-deletion-performance) | `L1-028`, `L1-022` | The dialog shall go busy within 100 ms and the server shall finish at p95 within 2 seconds. |

Amended in place for this feature: L1-015, L1-028, L2-160 (criterion 7), L2-169 (criteria 3 and 4). Open questions: a confirmation email and a recent sign-in before deleting are not adopted.

## Diagrams

### System context

Google's account is shown only to say that nothing reaches it.

![System context](diagrams/c4-context.png)

### Containers

Everything the account owns is in one database and one transaction.

![Containers](diagrams/c4-container.png)

### Components

The dialog owns the wording and the idempotency key; the eraser owns the transaction.

![Components](diagrams/c4-component.png)

### Class structure

The 35-day ledger holds the internal account ID and time. The 24-hour retry record holds a digest and time. Neither holds contact details.

![Class structure](diagrams/class-structure.png)

### Behaviour — Delete the account

Keeping the account sends nothing; failure removes nothing.

![Behaviour — Delete the account](diagrams/sequence-delete-the-account.png)

### Behaviour — Another device and a retry

A retry with the same key is safe, and other devices are refused without a message.

![Behaviour — Another device and a retry](diagrams/sequence-another-device-and-a-retry.png)
