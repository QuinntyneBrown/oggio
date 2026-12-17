# Review import notes

## Overview

An editor or owner checks the result of an [event import](../confirm-event-import/README.md). No row is rejected. A **note** names a field that is missing or unreadable. A **possible duplicate** matches an earlier row or catalogue event and is still imported. An **unprocessed row** remained when an import stopped.

Staff can download the rows with notes to complete them. The run keeps its counts and its own [undo action](../undo-event-import/README.md).

## Description

**Reconcile the run.** The proposed `ImportResult` loads `GET /{runId}` through `ImportsApi` under `/api/admin/jobs/imports`. `AdminImportsController` checks current staff access. `ResultReader` reads the run header, rows and committed changes for that ID from `FamilyDb`. It presents the same result after confirmation and on [history selection](../revisit-event-imports/README.md).

Added equals new plus updated. Drafts needing attention counts added rows with notes. Unprocessed equals rows minus committed at a stop.

| Brighton outcome | New | Updated | Added | Needing attention | Unprocessed | Total |
|---|---:|---:|---:|---:|---:|---:|
| Finished | 11 | 1 | 12 | 2 | 0 | 12 |
| Stopped after four writes | 3 | 1 | 4 | 1 | 8 | 12 |

The [Import stats](../../../design-system/components/import-stats.html) description list keeps Added, Updated and Needing attention in three columns including zero counts. The total line shows any unprocessed rows. The summary names the file and status, distinguishes drafts from live events and links to Events. It offers “Upload a file” for another batch. A result without notes hides the report controls. A stopped run exposes [Retry for remaining rows](../revisit-event-imports/README.md). An undone run keeps its original counts and labels the reversal separately.

**Show the notes.** The list shows original row, event, field and note. A separate list names each possible duplicate and what it matches.

**Export and complete.** `ReportWriter` reads only the retained rows with notes belonging to the requested run. Each GET checks current staff access, expiry and report availability before sending an attachment. The server controls the download name, escapes text for its output format and sends `Cache-Control: no-store`.

| Relative route | File contract |
|---|---|
| `GET /{runId}/noted.json` | UTF-8 array of the original values of rows with notes, in source order, once per row. No report wrapper or extra row-number fields. The [editable example](../../../mocks/assets/imports/brighton-noted.json) contains two events. |
| `GET /{runId}/notes.csv` | UTF-8 `row,title,field,note` in source order, once per note. The [example CSV](../../../mocks/assets/imports/brighton-notes.csv) contains three data lines. |

The CSV writer quotes cells containing quotes, commas or line breaks and doubles embedded quotes. It prefixes a single quote to text with a formula marker (`=`, `+`, `-` or `@`) after leading whitespace or control characters. It also protects cells beginning with a tab or line break. JSON keeps the editable values unchanged.

“Upload completed rows” enters [file selection](../upload-event-file/README.md) with a new attempt, fresh numbering, draft default and a new preview. The reviewer confirms the new preview separately. Retrying a failed download requests the same run and format only. At [expiry](../revisit-event-imports/README.md) the page replaces the reports and their actions with an explanation.

**Feedback.** The existing [Feedback](../../../../frontend/projects/admin/src/app/feedback.ts) replaces its current notice. The proposed `ImportNotices` stores one entry per run and message with its own dismiss action. It renders each [Toast](../../../../frontend/projects/components/src/lib/toast/toast.ts) with `inline` enabled and sets `duration` to zero for persistent failures. Success pauses on hover or focus. Errors persist until dismissed or resolved. Each notice carries text as well as tone. Review, Retry and Undo retain the originating run ID even if another summary opens. A status region announces completion once and alerts announce failures.

**Walkthrough** — [Mixed result](../../../mocks/pages/admin-import/success.html) · [Completed rows](../../../mocks/pages/admin-import/corrected-preview.html) · [Clean result](../../../mocks/pages/admin-import/clean.html) · [Remaining rows added](../../../mocks/pages/admin-import/resumed.html) · [Success](../../../mocks/notifications/admin-import-feedback/success.html) · [Review](../../../mocks/notifications/admin-import-feedback/with-action.html) · [Download failure](../../../mocks/notifications/admin-import-feedback/persistent.html) · [Stacked notices](../../../mocks/notifications/admin-import-feedback/stacked.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-272`](../../../specs/L2.md#l2-272-reconcile-results-and-review-notes) | `L1-030` | Given a finished or stopped run, when opening its summary, then show Added (including the updated subset) and Drafts needing attention. Each row contributes once. For a stopped run also show unprocessed so all counts sum to the file total. Distinguish new and restored records in undo.<br><br>Given rows with notes, when viewing results, then show original row number, event, field and note for each. List possible duplicates separately with their matching row or catalogue reference.<br><br>Given a retained result, when downloading, then provide the rows with notes as editable JSON and a CSV of row, title, field and note with spreadsheet formulas neutralised. Hide these actions for a run without notes. |

## Diagrams

Staff take rows with notes out to complete them. Oggio keeps the outcome of the first import.

![System context — Review import notes](diagrams/c4-context.png)

Admin requests one run at a time. The API returns counts separately from downloadable files.

![Containers — Review import notes](diagrams/c4-container.png)

`ResultReader` explains the original run. A corrected file goes through the upload handler as a new attempt.

![Components — Review import notes](diagrams/c4-component.png)

One row can carry several notes. The two report formats therefore have different record counts.

![Class structure — Review import notes](diagrams/class-structure.png)

The summary counts a row once even when the issue table lists it twice.

![Reconcile counts and notes — Review import notes](diagrams/sequence-reconcile.png)

The paired reports use the same rows. Uploading completed rows starts a new preview.

![Download and complete noted rows — Review import notes](diagrams/sequence-correct.png)
