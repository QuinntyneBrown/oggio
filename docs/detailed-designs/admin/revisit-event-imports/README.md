# Revisit event imports

## Overview

Upload history lets an editor or owner find an earlier event file and reopen its [result](../correct-rejected-events/README.md). An **attempt** is one accepted file transfer or retry with its own run ID. A **retry** starts a linked attempt from a known failure or stop. An **audit entry** preserves the original outcome after detailed data expires.

A lost response to confirmation leaves the outcome uncertain. In that case the page [checks the same run](../confirm-event-import/README.md) before offering any new attempt.

## Description

**Built so far.** `ImportHistory` (`import-history.ts`) sits below the upload on `/jobs/import`, and `AdminImportsController.History` answers it. They do all three steps of **Search and select** except opening a result. The uploads listed are Accepted, Unfinished or Cancelled, with the events found in each ([mock](../../../mocks/pages/admin-import/not-imported.html)). The sections below describe what follows once files can be imported.

**Search and select.** `ImportHistory` owns `HistoryQuery` separately from the active preview and selected result. `ImportsApi` sends `GET /api/admin/jobs/imports?q=…&status=…&page=…`. `AdminImportsController` verifies access. It filters and counts the stored attempts. Uploader names come from the admin directory, so a search by name first finds the matching admins.

1. Match the query as a literal case-insensitive substring of either filename or uploader. Intersect with the status selection. “Tom” with Completed excludes Tom’s failed Hove Library transfer.
2. Sort by upload time descending and then unique run ID descending. Count and read the same filtered set. Return six records per page, the displayed range and total.
3. A change to search or status resets page one. Only the latest query can update the list. The pager disables unavailable directions. Selecting a filename loads `GET /{runId}` above the list without changing the query or page.

The [Import table](../../../design-system/components/import-table.html) names the search landmark “Upload history”. Filename links open results. Each Retry or Undo button includes the filename in its accessible name. Each record shows filename, size, uploader, date and time, status, Added, Needing attention and permitted actions. Long names wrap. Narrow screens pair every value with its label. The API derives actions from current role, run state and retention. Every later request repeats those checks.

| Outcome | Eligible actions while detail remains |
|---|---|
| Completed | View the result. An owner can undo committed changes. |
| With notes | Review notes, download those rows and upload them completed. An owner can undo committed changes. |
| Failed | Retry a transient failure or choose the file again. |
| Cancelled | A cancelled transfer has zero changes. A stopped import offers remaining rows for retry and owner undo for committed changes. |
| Undone | Show the original counts and reversal receipt. Suppress repeat reversal controls. |

A loading skeleton precedes the first result. Empty history offers the first upload. No matches offers clear filters. A failed history read leaves the picker available. Retry repeats the same query. A report failure repeats only the specific [download](../correct-rejected-events/README.md).

**Retry a file.** Both the page and history call `POST /{runId}/retry` with a new request ID. `RetryHandler` checks the original status, retention, role and file availability. Repeating the request ID returns its child attempt. `parentRunId` records the link. The original outcome stays visible.

| Available evidence | Next step |
|---|---|
| Browser still holds the file after a connection loss | Resolve the old run first. Mark an incomplete dropped transfer Failed before retrying. Resend the same `File` for the child if the server lacks complete bytes. |
| Complete retained file after a transient failure | Read the original bytes on the server. Revalidate the file and every candidate against current data. |
| Stopped import | Select only original rows without a committed change. The same exclusion applies after a failure with partial writes. Carry row numbers through the new preview. Rows 5 to 12 form an eight-row run in the walkthrough. |
| Expired detail or no complete copy | Explain why Retry cannot proceed and offer [replacement](../upload-event-file/README.md). No sample substitution. |

The server preserves the original input order. A retry of a stopped run excludes committed rows. The child passes through [preview](../preview-event-import/README.md) with its own destination and current permissions. It cannot write before fresh confirmation. A stopped run and its child have independent receipts and [undo scopes](../undo-event-import/README.md).

**Retention.** The proposed `ImportRetention` service compares server time from `TimeProvider` with `expiresAt` on every detail read and mutation. The design measures seven days from upload acceptance in UTC. A cleanup job deletes file parts, retained bytes, row plans, reports and undo snapshots at expiry. The same cutoff blocks access even when deletion is pending. Each retry keeps only its own eligible input. Deleting the parent’s detail leaves the child’s audit link intact.

`FamilyDb` keeps run identity, parent link, file metadata, uploader, time, original counts, destination, status and any undo receipt separately. Expiry leaves the catalogue unchanged. Selecting an expired entry explains the seven-day limit and suppresses actions that depend on deleted data. Logs omit queries, uploaded data, credentials and household details.

**Walkthrough** — [Loading](../../../mocks/pages/admin-import/loading.html) · [First use](../../../mocks/pages/admin-import/empty.html) · [Page error](../../../mocks/pages/admin-import/error.html) · [History unavailable](../../../mocks/pages/admin-import/partial.html) · [Search and status](../../../mocks/pages/admin-import/filtered.html) · [No matches](../../../mocks/pages/admin-import/no-results.html) · [Second page](../../../mocks/pages/admin-import/long.html) · [Long filename](../../../mocks/pages/admin-import/edge.html) · [Earlier import](../../../mocks/pages/admin-import/selected.html) · [Transfer lost](../../../mocks/pages/admin-import/upload-failed.html) · [Retry notice](../../../mocks/notifications/admin-import-feedback/danger.html) · [Retrying](../../../mocks/pages/admin-import/retrying.html) · [New preview](../../../mocks/pages/admin-import/retry-preview.html) · [Retry result](../../../mocks/pages/admin-import/retry-success.html) · [Five remaining](../../../mocks/pages/admin-import/remaining.html) · [Expired notes](../../../mocks/pages/admin-import/expired.html) · [Expired failure](../../../mocks/pages/admin-import/expired-parks.html) · [Expired success](../../../mocks/pages/admin-import/expired-dome.html) · [Earlier success](../../../mocks/pages/admin-import/expired-arts.html) · [Expired cancellation](../../../mocks/pages/admin-import/expired-library.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-273`](../../../specs/L2.md#l2-273-retry-an-unsuccessful-attempt) | `L1-030` | Given a transient failure, when Retry is invoked on the page or in history, then use the same retained file, revalidate permissions and data, and open a new preview linked to the failed attempt. Preserve the earlier history and require explicit confirmation again.<br><br>Given a stopped run, when retrying, then exclude already committed rows. Given missing bytes or an expired file, request the file again instead of substituting sample data.<br><br>Given a history or download failure, when Retry succeeds, then restore the same query or retrieve the same report without repeating the import. |
| [`L2-274`](../../../specs/L2.md#l2-274-search-and-page-upload-history) | `L1-030` | Given stored attempts, when history loads, then show six per page, newest first with a stable tie-breaker, filename, size, uploader, date and time, status, Added and Drafts needing attention, plus eligible actions. Distinguish Completed, With notes, Failed, Cancelled and Undone.<br><br>Given a query, when matching a case-insensitive substring of file or uploader and the chosen status, then page only the intersection. Reset to page one on change, show range and total, and disable unavailable directions. Distinguish first use, no matches with clear filters, loading and retryable error.<br><br>Given an earlier upload, when selected, then show that run above history, preserving search and page. After seven days delete uploaded bytes, row reports and undo snapshots. Keep audit counts, uploader, file metadata, status and time, explain expiry and remove unavailable actions. |

## Diagrams

Oggio lets staff return to a specific attempt without repeating the original import.

![System context — Revisit event imports](diagrams/c4-context.png)

The browser owns the current query. The API distinguishes retained detail from permanent counts.

![Containers — Revisit event imports](diagrams/c4-container.png)

History and Retry share a retention check. The cleanup job removes expired detail independently of page visits.

![Components — Revisit event imports](diagrams/c4-component.png)

The optional parent ID links attempts. A new attempt leaves the prior status and counters intact.

![Class structure — Revisit event imports](diagrams/class-structure.png)

The same filters apply to the count and the six displayed records. Selection leaves the current page in place.

![Find and reopen a run — Revisit event imports](diagrams/sequence-search.png)

A retry resolves the earlier outcome and excludes committed rows. Neither a failed read nor a missing file starts an import.

![Retry an unsuccessful run — Revisit event imports](diagrams/sequence-retry.png)

The seven-day cutoff applies to reads even if cleanup has yet to finish.

![Expire detail and preserve audit counts — Revisit event imports](diagrams/sequence-expire.png)
