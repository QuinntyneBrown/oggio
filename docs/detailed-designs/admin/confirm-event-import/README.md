# Confirm an event import

## Overview

An editor or owner confirms the [reviewed plan](../preview-event-import/README.md) for a real event file. A **run** is the stored attempt identified by `runId`. A **commit** makes one ready row and its result durable together. A **revision** is a saved version of an event. A draft revision remains private to staff.

An upload can stop before the catalogue changes. Once confirmation starts, Cancel preserves every committed row. The [result](../correct-rejected-events/README.md) distinguishes those rows from work still outstanding.

## Description

**Confirm the reviewed plan.** The proposed `ImportPreview` shows the full ready count, update count and destination beside the action. In the Brighton file, “Import 9 events as drafts” includes one update even on the Errors tab. A sample has no action. Zero ready rows or an active request disables confirmation.

`ImportsApi` sends `POST /{runId}/confirm` under `/api/admin/jobs/imports` with `planVersion`, `destination`, `ready` and `updates`. It sends no client-selected rows. `AdminImportsController` checks the [Admin session and write protections](../upload-event-file/README.md) and dispatches to `ConfirmImportHandler`. The handler resolves an existing confirmation before trying to start work.

| Durable state | Behaviour |
|---|---|
| Preview available | Recheck staff role, source permission, destination, complete row identities, target versions and counts against `PreviewPlanner`. Only the reviewed version can transition to Importing. |
| Plan changed | Return a conflict and require a fresh preview. A new or changed duplicate cannot silently change the write set. |
| Importing | Return the existing run and progress. A second confirmation cannot start another execution. |
| Terminal | Return the recorded result, including any later undo. A repeated request cannot reapply events. |

A conditional state change stores the confirming actor and reviewed plan in [FamilyDb](../../../../backend/src/Oggio.Infrastructure/FamilyDb.cs). A proposed `ImportWorker` hosted in the API claims Importing runs from this table. A renewable claim with a generation number lets another worker resume abandoned work. Each transaction checks that generation. Browser disconnects do not start or stop workers.

**Apply one row.** In original order the worker locks the run, checks cancellation and revalidates current authority and the planned target under the same transaction. It checks the source identity range for competing inserts. A change that invalidates the remaining plan stops processing before that row. Committed rows stay counted. Remaining work requires another review.

`ImportWriter` saves the event change, the [undo snapshot](../undo-event-import/README.md), one `ImportChange` and the run counters together. A unique `(runId, originalRow)` key and a conditional target version protect retries. A rollback leaves the row pending. If processing ends in failure, the run records Failed with its actual committed and unprocessed counts. A recovered worker skips every recorded change. Only committed changes increment Added. Updated is a subset.

| Target | Draft destination | Live destination |
|---|---|---|
| New event | Create a private draft. | Create a live event only after source, verification, rights and freshness checks. |
| Existing draft | Save a private revision. | Never promote an existing draft. Flag an incompatible destination during preview and block that change. |
| Live event | Stage a separate private revision. Keep the current public version. | Replace the authorised version only while the publication checks still pass. |

**Catalogue integration.** [AdminCatalogue](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs) reads listings and stores image edits. The proposed `ImportWriter` stores versioned Admin events separately in `FamilyDb`. The design extends `AdminCatalogue.List` to include draft revisions for staff review. The [API grants](../../../../infra/permissions.sql) allow only reads of `Feeds`. The design adds grants for the import tables and leaves publisher snapshots untouched.

The proposed extension to [FeedStore.ReadInventory](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs) incorporates eligible live revisions by source before merging. An update replaces its matched occurrence in that view. Drafts never enter it. [Listing](../../../../backend/src/Oggio.Domain/Listing.cs) needs coordinates and verification evidence beyond the uploaded fields. A live plan stays blocked when these facts or rights cannot be established. **Production mapping from the approved source to verified listing facts** — `<TO SUPPLY>`.

A live write advances a shared catalogue revision in the same transaction. [PublicCalendarIndex.Invalidate](../../../../backend/src/Oggio.Infrastructure/Discovery/PublicCalendarIndex.cs) clears the local fast path after commit. Other replicas compare the shared revision before serving cached listings. A change forces a reload of affected sources. [Undo](../undo-event-import/README.md) uses the same path.

**Progress and recovery.** `GET /{runId}` returns phase, committed count, ready total and terminal counts. `ImportEvents` polls that resource using the [progress panel](../../../design-system/components/import-progress.html) and shows a labelled row progress bar. A lost confirmation response triggers a status read for the same ID. If confirmation never took effect, the same reviewed request can be repeated. The page never creates a second run to resolve uncertainty.

`POST /{runId}/cancel` sets a stop flag under the run lock. The worker checks it before the next transaction. Completion wins if the last row already committed. Otherwise the worker marks the run Cancelled and counts remaining ready rows as unprocessed. At four of nine, rows 1, 2, 4 and 6 have committed. Rows 7, 9, 10, 11 and 12 remain for [Retry](../revisit-event-imports/README.md).

**Walkthrough** — [Four of nine](../../../mocks/pages/admin-import/submitting.html) · [Stopped](../../../mocks/pages/admin-import/stopped.html) · [Partial result](../../../mocks/notifications/admin-import-feedback/warning.html) · [Failure before first write](../../../mocks/pages/admin-import/import-failed.html) · [Draft result](../../../mocks/pages/admin-import/success.html) · [Live result](../../../mocks/pages/admin-import/live-success.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-271`](../../../specs/L2.md#l2-271-confirm-and-track-an-import) | `L1-030` | Given a reviewed file, when the user confirms, then import all ready rows across all pages exactly once with the displayed destination and update count, regardless of filters. Disable confirmation with zero ready rows or while busy. Never promote an existing draft or change a live listing through a draft import.<br><br>Given an active import, when progress changes, then show committed versus ready rows and Cancel. On cancellation stop at a safe boundary, retain committed changes and show an accurate partial result with unprocessed rows separately identified.<br><br>Given a timeout or repeated confirmation, when resolving the same attempt, then recover its durable status and count each committed row once. Do not resubmit an uncertain write as a new attempt. |

## Diagrams

An explicit decision authorises one reviewed file. Cancellation preserves changes already committed.

![System context — Confirm an event import](diagrams/c4-context.png)

The API persists progress independently of the open page. Admin can recover the same result after a timeout.

![Containers — Confirm an event import](diagrams/c4-container.png)

The confirmation handler admits work once. The worker processes durable rows and the writer invalidates changed public listings.

![Components — Confirm an event import](diagrams/c4-component.png)

The worker claim protects the run. The pair of run ID and original row identifies each committed change.

![Class structure — Confirm an event import](diagrams/class-structure.png)

A stale preview requires another review. A timeout leads back to the same run.

![Confirm once and recover status — Confirm an event import](diagrams/sequence-confirm.png)

The transaction records the revision, reversal evidence and count together. A restart cannot count a committed row twice.

![Apply one ready row — Confirm an event import](diagrams/sequence-commit.png)

The run lock orders Cancel against the final write. The status read reports which operation finished first.

![Stop at a row boundary — Confirm an event import](diagrams/sequence-stop.png)
