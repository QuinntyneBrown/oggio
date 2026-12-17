# Upload an event file

## Overview

Oggio staff import events from a JSON file on the [Sources page](../../../mocks/pages/admin-sources/default.html). A **source** is the calendar responsible for the events. An **attempt** is one accepted upload with its own identifier and history entry. A **draft** is an event or revision visible only in Admin.

The page checks one file before showing a [row preview](../preview-event-import/README.md). Uploading a file writes no events. Only [explicit confirmation](../confirm-event-import/README.md) can change the catalogue. The [operator transfer format](../../cli/validate-event-files/README.md) and [photo picker](../upload-event-images/README.md) have separate contracts.

After confirmation, staff can [correct rejected events](../correct-rejected-events/README.md), [revisit earlier uploads](../revisit-event-imports/README.md) or [undo a specific import](../undo-event-import/README.md).

## Description

**Entry and permissions.** The proposed `ImportEvents` page adds an `import` child to the guarded `jobs` routes in [app.routes.ts](../../../../frontend/projects/admin/src/app/app.routes.ts). [Jobs](../../../../frontend/projects/admin/src/app/jobs.html) links “Import events” beside the Sources actions. [Shell](../../../../frontend/projects/admin/src/app/shell.html) keeps Sources current on `/jobs/import`. The back link returns to `/jobs`.

`requireAdmin` checks the session before opening the shell. The page loads capabilities and [history](../revisit-event-imports/README.md) independently. A failed admission clears private state and offers sign-in or “Switch account”. A history error leaves file selection available. Offline mode disables uploads and mutations until reconnection.

The proposed `ImportsApi` follows [JobsApi](../../../../frontend/projects/admin/src/app/jobs-api.ts) under `/api/admin/jobs/imports`. All relative API paths in these designs use this root. `AdminImportsController` follows [AdminJobsController](../../../../backend/src/Oggio.Api/Controllers/AdminJobsController.cs) with `[ApiController]`, `[Authorize]` and `[AdminWrites]`. It dispatches typed requests through `IMediator`.

| Boundary | Enforcement |
|---|---|
| Host and session | [AdminHost](../../../../backend/src/Oggio.Api/AdminHost.cs) confines production calls to `admin.oggio.ca`. [AdminServices](../../../../backend/src/Oggio.Api/Admin/AdminServices.cs) checks current membership on every request. Private responses carry `Cache-Control: no-store`. |
| Reads | `GET /options` returns permitted destinations and the format guide. History, attempt status, preview and download each check staff access to the requested data before returning it. |
| Writes | [CrossSiteGuard](../../../../backend/src/Oggio.Api/CrossSiteGuard.cs) checks origin and site. `AdminWrites` checks `X-Oggio-Admin: 1`. Each handler checks `AdminDirectory.Me`, role, source access and attempt state again, including on each file part. |
| Destination | Each fresh selection starts with “Arrive as drafts”. Editors see a disabled live option with its reason. Only an owner with an approved source can select “Go live straight away”. Verification, rights and freshness still apply. |

The server binds the attempt to a source before matching events. An uploaded URL or ID cannot grant access. The [mock assumptions](../../../mocks/README.md#open-questions-and-assumptions) leave the production source association open. **How a batch identifies its authorised source** — `<TO SUPPLY>`. An unresolved source blocks matching and publication.

**Page layout.** The [Import events pattern](../../../design-system/patterns/imports.html) places the file instructions, Format and “Download template” above a single changing panel. [File upload](../../../design-system/components/file-upload.html) shows “Drop a JSON file here” and “Up to 10 MB and 5,000 events per file”. The “Imported events” fieldset groups two native radios. [Import checks](../../../design-system/components/import-checks.html) explains file type, limits, row validation and duplicates. These controls give way to progress, preview and result in sequence. History stays underneath.

Below 576 px the radios stack. At 992 px the checks move beside the picker and the table cards become columns. Each file action stays reachable by keyboard and touch. The labelled file input uses `accept=".json,application/json"` and clears its value after selection so a corrected file with the same name can trigger another change.

**File guidance.** `ImportFormat` supplies the field names, types, required flags, limits and categories from the [row rules](../preview-event-import/README.md). The Format dialog and “Download template” use the same [UTF-8 example](../../../mocks/assets/imports/oggio-events-template.json), named `oggio-events-template.json`. The example scrolls inside the dialog. Done, close and Escape return focus to Format. “Try with a sample file” shows a local mixed preview. It has no attempt ID. “Use my own file” returns to the picker.

**Selection and transfer.** `ImportEvents.choose` accepts a labelled native picker or a drop. A drag counter keeps the highlight across child elements and clears it on exit or drop. Dismissing the picker changes nothing. A multi-file drop fails as a unit. After a valid choice, the page fixes the selected destination for the attempt.

| Step | Proposed contract and result |
|---|---|
| Check locally | Require one filename ending in `.json` ignoring case and at most 10,485,760 bytes inclusive. The “10 MB” label uses this byte limit. MIME is a hint. Rejection triggers neither an upload nor a history reload. |
| Reserve | `POST /` sends a client request ID, filename, length and destination. `UploadHandler` rechecks metadata, binds the actor and source, then returns a stable `runId`. Repeating the same reservation resolves the same attempt. |
| Transfer | `PUT /{runId}/parts/{offset}` carries raw bytes, at most 16 KiB per request. `ImportRun` accepts contiguous offsets up to the declared length and file cap. Repeating identical bytes at an accepted offset returns the existing byte count. Different bytes, overlaps or gaps fail. |
| Check | After the final acknowledgement, `POST /{runId}/check` verifies actual length and suffix, decodes strict UTF-8 and parses the complete JSON. It accepts an array or an object with an `events` array of 1–5,000 entries. It ignores unknown event fields. |
| Explain a failure | A malformed document, wrong shape, empty array or excess count stops preview. The server records a failed accepted attempt. The page focuses an alert naming the file and linking to the picker. `aria-invalid` and `aria-describedby` connect the picker to the correction. Inline guidance gives the correction and line and column when available. |

[BodyLimit](../../../../backend/src/Oggio.Api/BodyLimit.cs) applies [L2-093 input limits](../../../specs/L2.md#l2-093-input-limits) before controller dispatch. Splitting the file keeps that limit intact. A full file takes 640 parts. The client slices bytes before decoding so a split UTF-8 character survives. `ImportRun` and its private parts live in proposed [FamilyDb](../../../../backend/src/Oggio.Infrastructure/FamilyDb.cs) tables. No file enters a public asset directory.

**Progress and cancellation.** The [progress panel](../../../design-system/components/import-progress.html) shows filename, size, acknowledged bytes and a native `<progress>` labelled by the phase heading. It reports percentage changes through a polite status region at meaningful intervals. At 100% it switches to indeterminate “Checking every row…”. Cancel invalidates the selection token, aborts active requests and sends a separate `POST /{runId}/cancel`. If the reservation response is pending, the client repeats the reservation with its original request ID and cancels the returned run. Reselection is immediate.

The handler atomically marks the accepted attempt Cancelled, clears staged data and records zero writes. Part and check updates compare the attempt state before saving. Late replies cannot replace the current selection. The cancellation notice confirms that nothing was imported. A disconnect keeps the browser `File` in memory while the page stays open. On reconnection [Retry](../revisit-event-imports/README.md) resolves the old attempt before starting another preview. Cancellation during a confirmed import follows [different rules](../confirm-event-import/README.md).

**Page behaviour across all phases.** At 360, 768 and 1,280 CSS pixels, both themes keep keyboard and touch actions within the viewport. Narrow tables become labelled records. Long names wrap. Dialogs trap focus and show a visible focus indicator. The [shared dialog](../../../../frontend/projects/components/src/lib/dialog/dialog.scss) uses a `48rem` breakpoint. The proposed import variant switches to a bottom sheet below 640 px without changing other dialogs. Closing returns focus to the invoking control or the new panel heading if the control disappeared.

`ImportEvents` sets busy or error state within 100 ms of activation. A status region announces phase changes and completion once. Errors remain available until resolved or dismissed. Progress updates avoid per-byte announcements. Text accompanies colour and reduced motion suppresses animation. Angular text bindings display file content literally. Logs exclude file data, credentials and household data.

**Walkthrough** — [Entry](../../../mocks/pages/admin-import/default.html) · [Editor](../../../mocks/pages/admin-import/read-only.html) · [Owner](../../../mocks/pages/admin-import/live.html) · [Denied](../../../mocks/pages/admin-import/forbidden.html) · [Offline](../../../mocks/pages/admin-import/offline.html) · [Format](../../../mocks/dialogs/admin-import-format/default.html) · [Example](../../../mocks/dialogs/admin-import-format/scroll.html) · [Drag over](../../../mocks/pages/admin-import/dragging.html) · [Two files](../../../mocks/pages/admin-import/multiple.html) · [Wrong suffix](../../../mocks/pages/admin-import/invalid.html) · [Size limit](../../../mocks/pages/admin-import/too-large.html) · [Parse error](../../../mocks/pages/admin-import/invalid-json.html) · [Wrong shape](../../../mocks/pages/admin-import/wrong-shape.html) · [Zero rows](../../../mocks/pages/admin-import/empty-file.html) · [5,001 rows](../../../mocks/pages/admin-import/too-many.html) · [Transfer](../../../mocks/pages/admin-import/uploading.html) · [Checking](../../../mocks/pages/admin-import/checking.html) · [Cancelled](../../../mocks/pages/admin-import/cancelled.html) · [Cancellation notice](../../../mocks/notifications/admin-import-feedback/info.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-265`](../../../specs/L2.md#l2-265-enter-through-sources) | `L1-030` | Given an admitted editor or owner, when they choose "Import events" on Sources or open `/jobs/import` on the admin host, then Sources stays current and the back link returns to `/jobs`. Show file instructions, Format, Download template, upload controls, publication options, checks and history.<br><br>Given a signed-out, revoked or unauthorised visitor, when they request the page, a run, a download or a mutation, then apply L2-113 and L2-119 before revealing data. Recheck role and admin write protection on each mutation. A denied user can return to sign-in.<br><br>Given an editor, when choosing a destination, then allow drafts only. Owners can also choose "Go live straight away" for an approved source. Default to "Arrive as drafts" on each fresh upload. Drafts stay private and live events still require normal verification, rights and freshness checks. |
| [`L2-266`](../../../specs/L2.md#l2-266-choose-a-file-and-understand-its-format) | `L1-030` | Given an idle page, when the user drags one file over the target, then highlight it until drop or exit. Drop and the keyboard-accessible file picker start the same checks. Cancelling the picker leaves the page unchanged. Reject a multi-file drop as a whole.<br><br>Given "Download template", when activated, then download a valid UTF-8 `oggio-events-template.json` with an example event. Format opens a dismissible sheet listing every field, type, constraint, required flag, category and the same example.<br><br>Given "Try with a sample file", when activated, then show a mixed preview with no catalogue writes. Require explicit confirmation of a real file before writing any event. |
| [`L2-267`](../../../specs/L2.md#l2-267-accept-every-file) | `L1-030` | Given a chosen file, when its suffix differs from `.json` ignoring case or it exceeds 10,485,760 bytes, then identify the filename and limit before sending any bytes. Accept the exact limit. A browser MIME hint alone cannot prove validity.<br><br>Given an upload, when the server repeats size and type checks and parses UTF-8 JSON, then accept a top-level array or an object with an `events` array of 1–5,000 entries inclusive. Ignore unknown event fields. Reject malformed JSON, wrong shape, zero rows and excess rows before preview, with location where available and corrective guidance.<br><br>Given a file error, when shown, then focus the error summary linked to the labelled picker, preserve the name and offer replacement. No event is written. A local rejection sends no file or history request. Record server failures against the attempt. |
| [`L2-268`](../../../specs/L2.md#l2-268-track-and-cancel-an-upload) | `L1-030` | Given a validated selection, when transfer starts, then show name, size, transferred bytes, a labelled percentage progress bar and Cancel. At 100% announce row checking separately until the preview is ready.<br><br>Given transfer or checking in progress, when cancelled, then stop the request, discard staged rows, ignore late responses, confirm nothing was imported and allow immediate reselection. Record an accepted attempt as Cancelled with zero writes.<br><br>Given a network failure, when the connection drops, then retain the current file while the page is open, explain the failure and offer Retry after reconnection. Never automatically import. |
| [`L2-276`](../../../specs/L2.md#l2-276-operate-safely-across-screen-sizes) | `L1-030` | Given 360, 768 or 1,280 CSS pixels in either theme, when using keyboard or touch, then expose every action without horizontal page scrolling. Use labelled records on narrow screens, visible focus, trapped dialogs with focus return, and bottom sheets below 640 px.<br><br>Given an operation, when activated, then show feedback within 100 ms and announce phase, completion and errors without announcing every byte. Honour reduced motion, use text alongside colour and keep failures until dismissed or resolved.<br><br>Given uploaded values, when displayed, logged or downloaded, then render names and reasons as text, never execute file content or fetch embedded URLs during preview, restrict downloads to authorised staff and exclude payloads, credentials and household data from logs. |

## Diagrams

An editor or owner supplies the file. Oggio checks it before any event can change.

![System context — Upload an event file](diagrams/c4-context.png)

Admin sends bounded file parts to the API. The database holds the accepted attempt independently of the browser.

![Containers — Upload an event file](diagrams/c4-container.png)

`ImportFormat` supplies the guide while `UploadHandler` controls transfer and cancellation.

![Components — Upload an event file](diagrams/c4-component.png)

The selection token guards the visible panel. The run’s byte count guards the next accepted offset.

![Class structure — Upload an event file](diagrams/class-structure.png)

Access checks precede the guide and determine which destination controls are available.

![Open Sources and choose a destination — Upload an event file](diagrams/sequence-enter.png)

A local failure ends at the picker. An accepted upload passes through a distinct checking phase.

![Select and check a file — Upload an event file](diagrams/sequence-transfer.png)

A separate cancellation request survives the browser abort. A lost connection retains the file for an explicit retry.

![Cancel or lose a transfer — Upload an event file](diagrams/sequence-cancel.png)
