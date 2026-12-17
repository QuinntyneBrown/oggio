# Correct rejected events

## Overview

An editor or owner checks the result of an [event import](../confirm-event-import/README.md). A **rejection** is one original row that failed validation. An **issue** is one field error on that row. A **skipped row** duplicates a file or catalogue entry. An **unprocessed row** was ready when an import stopped.

Staff can download the rejected events, repair just those records and preview a new file. The original run keeps its counts and its own [undo action](../undo-event-import/README.md).

## Description

**Reconcile the run.** The proposed `ImportResult` loads `GET /{runId}` through `ImportsApi` under `/api/admin/jobs/imports`. `AdminImportsController` checks current staff access. `ResultReader` reads the run header, row dispositions and committed changes for that ID from `FamilyDb`. It presents the same result after confirmation and on [history selection](../revisit-event-imports/README.md).

Added equals new plus updated. Skipped counts duplicates. Rejected counts distinct original rows with issues. Unprocessed equals ready minus committed at a stop. The four counts sum to the parsed file total. A file rejected before parsing or cancelled during transfer has no row plan and zero writes.

| Brighton outcome | New | Updated | Added | Skipped | Rejected | Unprocessed | Total |
|---|---:|---:|---:|---:|---:|---:|---:|
| Finished with errors | 8 | 1 | 9 | 1 | 2 | 0 | 12 |
| Stopped after four writes | 3 | 1 | 4 | 1 | 2 | 5 | 12 |
| Remaining rows in a separate run | 5 | 0 | 5 | 0 | 0 | 0 | 5 |
| Corrected file in a separate run | 2 | 0 | 2 | 0 | 0 | 0 | 2 |

The [Import stats](../../../design-system/components/import-stats.html) description list keeps Added, Skipped and Rejected in three columns including zero counts. The total line shows any unprocessed rows. The summary names the file and status, distinguishes drafts from live events and links to Events. It offers “Upload a file” for another batch. A clean result hides correction controls. A stopped run exposes [Retry for remaining rows](../revisit-event-imports/README.md). An undone run keeps its original counts and labels the reversal separately.

**Explain each problem.** The rejection list shows original row, event, field and correction. Row 3 of the walkthrough uses a word for price. Row 8 lacks an organiser and uses an insecure URL. Two rejected events therefore produce three issues. A separate duplicate list names the earlier row or catalogue match, including row 5’s reference to row 1. It remains available even when there are no rejections.

**Export and correct.** `ReportWriter` reads only retained rejections belonging to the requested run. Each GET checks current staff and source permissions, expiry and report availability before sending an attachment. The server controls the download name, escapes text for its output format and sends `Cache-Control: no-store`.

| Relative route | File contract |
|---|---|
| `GET /{runId}/rejected.json` | UTF-8 array of the original rejected values in source order, once per row. No report wrapper or extra row-number fields. The [editable example](../../../mocks/assets/imports/brighton-rejected.json) contains two events. |
| `GET /{runId}/errors.csv` | UTF-8 `row,title,field,reason` in source order, once per issue. The [example CSV](../../../mocks/assets/imports/brighton-errors.csv) contains three data lines. |

The CSV writer quotes cells containing quotes, commas or line breaks and doubles embedded quotes. It prefixes a single quote to text with a formula marker (`=`, `+`, `-` or `@`) after leading whitespace or control characters. It also protects cells beginning with a tab or line break. JSON keeps the editable values unchanged.

“Upload corrected rows” enters [file selection](../upload-event-file/README.md) with a new attempt, fresh numbering, draft default and complete validation. The reviewer confirms the new preview separately. Retrying a failed download requests the same run and format only. At [expiry](../revisit-event-imports/README.md) the page replaces the reports and their actions with an explanation.

**Feedback.** The existing [Feedback](../../../../frontend/projects/admin/src/app/feedback.ts) replaces its current notice. The proposed `ImportNotices` stores one entry per run and message with its own dismiss action. It renders each [Toast](../../../../frontend/projects/components/src/lib/toast/toast.ts) with `inline` enabled and sets `duration` to zero for persistent failures. Success pauses on hover or focus. Errors persist until dismissed or resolved. Each notice carries text as well as tone. Review, Retry and Undo retain the originating run ID even if another summary opens. A status region announces completion once and alerts announce failures.

**Walkthrough** — [Mixed result](../../../mocks/pages/admin-import/success.html) · [Corrected preview](../../../mocks/pages/admin-import/corrected-preview.html) · [Clean result](../../../mocks/pages/admin-import/clean.html) · [Remaining rows added](../../../mocks/pages/admin-import/resumed.html) · [Success](../../../mocks/notifications/admin-import-feedback/success.html) · [Review](../../../mocks/notifications/admin-import-feedback/with-action.html) · [Download failure](../../../mocks/notifications/admin-import-feedback/persistent.html) · [Stacked notices](../../../mocks/notifications/admin-import-feedback/stacked.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-272`](../../../specs/L2.md#l2-272-reconcile-results-and-correct-rejected-records) | `L1-030` | Given a finished or stopped run, when opening its summary, then show Added (including the updated subset), Skipped and Rejected. Each row contributes once. For a stopped run also show unprocessed so all counts sum to the file total. Distinguish new and restored records in undo.<br><br>Given rejections, when viewing results, then show original row number, event, field and reason for every error. Count a row with multiple errors once. List skipped duplicates separately with their matching row or catalogue reference.<br><br>Given a retained result, when downloading, then provide rejected events as editable JSON and a CSV of row, title, field and reason with spreadsheet formulas neutralised. Use only this run’s rejected rows in source order. Uploading corrected rows starts fresh validation and preview. Hide correction actions for a clean run. |

## Diagrams

Staff take rejected records out for correction. Oggio keeps the outcome of the first import.

![System context — Correct rejected events](diagrams/c4-context.png)

Admin requests one run at a time. The API returns counts separately from downloadable files.

![Containers — Correct rejected events](diagrams/c4-container.png)

`ResultReader` explains the original run. A corrected file goes through the upload handler as a new attempt.

![Components — Correct rejected events](diagrams/c4-component.png)

One rejected row can own multiple issues. The two report formats therefore have different record counts.

![Class structure — Correct rejected events](diagrams/class-structure.png)

The summary counts a row once even when the issue table lists it twice.

![Reconcile counts and issues — Correct rejected events](diagrams/sequence-reconcile.png)

The paired reports use the same rejected row set. Uploading a repair starts a separate validation cycle.

![Download and correct rejected rows — Correct rejected events](diagrams/sequence-correct.png)
