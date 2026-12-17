# Undo an event import

## Overview

An owner can reverse a specific event import from its [result](../correct-rejected-events/README.md) or [history entry](../revisit-event-imports/README.md). A **snapshot** records an event’s state before an update. A **receipt** records the completed reversal. Undo removes events created by that run and restores earlier versions of the events it updated.

The reversal is all or nothing. A single later edit protects the entire batch from undo. Separate imports of corrected or remaining rows keep their own changes.

## Description

**Ask about one run.** The proposed `UndoImport` uses the [Admin confirmation pattern](../../../../frontend/projects/admin/src/app/carousel-confirm.ts) with `Dialog` from `@oggio/components`. A result button, history action or success notice passes its own `runId`. `ImportsApi` reloads the authorised summary at `GET /api/admin/jobs/imports/{runId}`. Only an owner sees Undo for a finished or stopped run with committed changes and retained snapshots.

The dialog names the file. It shows removal count as Added minus Updated and restoration count as Updated. For the Brighton file that means eight removals and one restoration. For the stopped run it means three removals and one restoration. A retry of the five remaining rows can only remove those five.

The [Dialog](../../../../frontend/projects/components/src/lib/dialog/dialog.ts) uses `confirmation` and marks “Keep it” with `data-autofocus` for initial focus. Keep, close and Escape dismiss without a write and restore focus to the caller. Below 640 px the dialog becomes a bottom sheet with the same focus trap. Confirmation binds `busy` and `busyStatus` to disable duplicate actions and announce “Undoing import…”. A replacement summary receives focus if the action disappears.

**Capture the evidence.** At [commit](../confirm-event-import/README.md), `ImportWriter` records each `ImportChange` under its run and original row. It stores the source, stable target ID, operation, prior state and version produced by the write. The prior state includes content, publication state and draft and live revision references. A newly created event has no prior state. A staged update of a live event records the draft revision it created.

**Reverse the batch.** `AdminImportsController` accepts `POST /api/admin/jobs/imports/{runId}/undo` with the [Admin write protections](../upload-event-file/README.md). `UndoImportHandler` verifies current owner and source access before exposing a receipt. It starts a transaction in `FamilyDb` and locks the run. A stored `UndoReceipt` returns the original outcome, even after the row snapshots expire.

1. Check run identity, terminal status, committed count and the seven-day deadline. Read the complete change set in stable target order. Check every current target against its recorded post-import version.
2. On a missing target, intervening edit, incomplete evidence or expired snapshot, roll back without reversing any row. The conflict message directs the owner to Events. Expiry removes the action.
3. Delete only creations belonging to this run. Restore prior versions and publication state for updates. Reversing a staged revision removes its private change and preserves the prior live listing. Conditional writes catch a change after the initial checks. A single mismatch rolls back the transaction.
4. Mark the run Undone, preserve its original counts and insert one receipt keyed by run ID with owner, UTC time, removed and restored totals. Advance the shared catalogue revision in the same transaction.
5. After commit, invalidate [PublicCalendarIndex](../../../../backend/src/Oggio.Infrastructure/Discovery/PublicCalendarIndex.cs) immediately. Other replicas check the [shared revision](../confirm-event-import/README.md) before reuse. Refresh the result and the current history query. The receipt announces the two counts once.

A transient failure leaves the dialog open with a persistent error and Retry. A lost response triggers a read of the same run. Repeating the same undo returns its receipt if the transaction committed. A conflict disables confirmation until the owner leaves the dialog.

**Walkthrough** — [Mixed run](../../../mocks/dialogs/admin-import-undo/default.html) · [Live](../../../mocks/dialogs/admin-import-undo/live.html) · [From history](../../../mocks/dialogs/admin-import-undo/confirm.html) · [Corrections](../../../mocks/dialogs/admin-import-undo/clean.html) · [Retry](../../../mocks/dialogs/admin-import-undo/retry.html) · [Stopped](../../../mocks/dialogs/admin-import-undo/stopped.html) · [Remaining rows](../../../mocks/dialogs/admin-import-undo/resumed.html) · [Busy](../../../mocks/dialogs/admin-import-undo/busy.html) · [Retryable failure](../../../mocks/dialogs/admin-import-undo/failed.html) · [Later edit](../../../mocks/dialogs/admin-import-undo/conflict.html) · [Receipt](../../../mocks/notifications/admin-import-feedback/undone.html) · [Original counts](../../../mocks/pages/admin-import/undone.html) · [Earlier undone import](../../../mocks/pages/admin-import/undo-clean.html) · [Earlier run](../../../mocks/pages/admin-import/selected-undone.html) · [Corrections undone](../../../mocks/pages/admin-import/clean-undone.html) · [Retry undone](../../../mocks/pages/admin-import/retry-undone.html) · [Stopped run undone](../../../mocks/pages/admin-import/stopped-undone.html) · [Remaining rows undone](../../../mocks/pages/admin-import/resumed-undone.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-275`](../../../specs/L2.md#l2-275-undo-a-specific-import) | `L1-030` | Given a retained run with committed changes, when an owner requests Undo from the result or history, then name the file and counts to remove and restore. Focus "Keep it". Closing, Escape or keeping makes no changes.<br><br>Given confirmation, when the server verifies ownership permissions, retention, run identity and unchanged event versions, then atomically remove only newly created events and restore prior versions of updates including publication state. Invalidate affected listings immediately, mark the run Undone, retain original counts and record actor and time.<br><br>Given changes since import or expired snapshots, when undo is requested, then leave all events intact and explain the conflict. During undo prevent resubmission, offer retry on transient failure and make repeat requests return the recorded outcome without a second reversal. |

## Diagrams

An owner chooses a single import. Oggio protects changes made after that run.

![System context — Undo an event import](diagrams/c4-context.png)

The API reverses all affected records in one transaction and returns a receipt to Admin.

![Containers — Undo an event import](diagrams/c4-container.png)

The handler compares each recorded version before applying the reversal. Public listings change only after commit.

![Components — Undo an event import](diagrams/c4-component.png)

An update carries prior state. The unique run receipt outlives the retained snapshots.

![Class structure — Undo an event import](diagrams/class-structure.png)

Opening the dialog retrieves the selected counts. Dismissal has no write path.

![Review the reversal — Undo an event import](diagrams/sequence-review.png)

A recorded receipt ends a repeat request. A failed version check rolls back the whole batch.

![Reverse one import atomically — Undo an event import](diagrams/sequence-reverse.png)
