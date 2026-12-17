# Upload an event file

## Overview

Oggio staff import events from files on the [Sources page](../../../mocks/pages/admin-sources/default.html). A **source** is the calendar responsible for the events. Every upload comes from Oggio itself, `https://www.oggio.ca`, which the owner has approved. An **attempt** is one accepted file with its own identifier and history entry. A **draft** is an event or revision visible only in Admin.

The upload page accepts every file and rejects none. It reads what it can and shows a [row preview](../preview-event-import/README.md). Uploading a file writes no events. Only [explicit confirmation](../confirm-event-import/README.md) can change the catalogue. The [operator transfer format](../../cli/validate-event-files/README.md) and [photo picker](../upload-event-images/README.md) have separate contracts.

After confirmation, staff can [review import notes](../correct-rejected-events/README.md), [revisit earlier uploads](../revisit-event-imports/README.md) or [undo a specific import](../undo-event-import/README.md).

## Description

**Entry and permissions.** The proposed `ImportEvents` page adds an `import` child to the guarded `jobs` routes in [app.routes.ts](../../../../frontend/projects/admin/src/app/app.routes.ts). [Jobs](../../../../frontend/projects/admin/src/app/jobs.html) links “Import events” beside the Sources actions. [Shell](../../../../frontend/projects/admin/src/app/shell.html) keeps Sources current on `/jobs/import`. The back link returns to `/jobs`.

`requireAdmin` checks the session before opening the shell. The page loads capabilities and [history](../revisit-event-imports/README.md) independently. A failed admission clears private state and offers sign-in or “Switch account”. A history error leaves file selection available. Offline mode disables uploads and mutations until reconnection.

The proposed `ImportsApi` follows [JobsApi](../../../../frontend/projects/admin/src/app/jobs-api.ts) under `/api/admin/jobs/imports`. All relative API paths in these designs use this root. `AdminImportsController` follows [AdminJobsController](../../../../backend/src/Oggio.Api/Controllers/AdminJobsController.cs) with `[ApiController]`, `[Authorize]` and `[AdminWrites]`. It dispatches typed requests through `IMediator`.

| Boundary | Enforcement |
|---|---|
| Host and session | [AdminHost](../../../../backend/src/Oggio.Api/AdminHost.cs) confines production calls to `admin.oggio.ca`. [AdminServices](../../../../backend/src/Oggio.Api/Admin/AdminServices.cs) checks current membership on every request. Private responses carry `Cache-Control: no-store`. |
| Reads | `GET /options` returns permitted destinations and the format guide. History, attempt status, preview and download each check staff access to the requested data before returning it. |
| Writes | [CrossSiteGuard](../../../../backend/src/Oggio.Api/CrossSiteGuard.cs) checks origin and site. `AdminWrites` checks `X-Oggio-Admin: 1`. Each handler checks `AdminDirectory.Me`, role, source access and attempt state again, including on each file part. |
| Destination | Each fresh selection starts with “Arrive as drafts”. Editors see a disabled live option with its reason. An owner can select “Go live straight away”. |

No check depends on a source. An uploaded URL or ID cannot grant access, because sign-in and role decide that.

**Page layout.** The page places the file instructions, Format and “Download template” above a single changing panel. The picker shows “Drop event files here” and “JSON works best. Every file is accepted.” The “Imported events” fieldset groups two native radios. A short “What happens” panel says every file is accepted and events are counted. The picker gives way to progress and then to the list of accepted files.

Below 576 px the radios stack. At 992 px the side panel moves beside the picker. Each file action stays reachable by keyboard and touch. The labelled file input takes multiple files of any type and clears its value after selection, so the same file can be chosen again.

**File guidance.** `ImportFormat` supplies the field names, types, required flags, limits and categories from the [row rules](../preview-event-import/README.md). The Format dialog and “Download template” use the same [UTF-8 example](../../../mocks/assets/imports/oggio-events-template.json), named `oggio-events-template.json`. The example scrolls inside the dialog. Done, close and Escape return focus to Format. “Try with a sample file” shows a local mixed preview. It has no attempt ID. “Use my own file” returns to the picker.

**Selection and transfer.** `ImportUpload.choose` accepts a labelled native picker or a drop. A drag counter keeps the highlight across child elements and clears it on exit or drop. Dismissing the picker changes nothing. Several files upload one after another, each as its own attempt. The page fixes the selected destination while they upload.

| Step | Proposed contract and result |
|---|---|
| Reserve | `POST /` sends a client request ID, filename, length and destination. The server binds the actor and returns a stable run ID. A filename over 255 characters is shortened. Repeating the same reservation resolves the same attempt. |
| Transfer | `PUT /{runId}/parts/{offset}` carries raw bytes, at most 16 KiB per request. The server accepts contiguous offsets up to the declared length. Repeating identical bytes at an accepted offset returns the existing byte count. Different bytes, overlaps or gaps are a protocol error. |
| Check | `POST /{runId}/check` confirms every byte arrived, then `ImportFile` counts the entries of an array or an `events` array. Other valid JSON counts as one event. It reads UTF-8 or byte-order-marked UTF-16 and allows comments and trailing commas. |
| Keep the rest | A file that cannot be read, or one over 50 MiB, is accepted all the same. Its attempt carries a note that no events could be read. The 50 MiB ceiling on reading protects the API’s memory. |

[BodyLimit](../../../../backend/src/Oggio.Api/BodyLimit.cs) applies [L2-093 input limits](../../../specs/L2.md#l2-093-input-limits) before controller dispatch. Splitting the file keeps that limit intact. The client slices bytes before decoding, so a split UTF-8 character survives. `ImportRun` and its private parts live in [FamilyDb](../../../../backend/src/Oggio.Infrastructure/FamilyDb.cs) tables. The stored length is a 32-bit number, so a file must be under 2 GiB. No file enters a public asset directory.

**Progress and cancellation.** The [progress panel](../../../design-system/components/import-progress.html) shows filename, size, acknowledged bytes and a native `<progress>` labelled by the phase heading. It reports percentage changes through a polite status region at meaningful intervals. At 100% it switches to indeterminate “Checking every row…”. Cancel invalidates the selection token, aborts active requests and sends a separate `POST /{runId}/cancel`. If the reservation response is pending, the client repeats the reservation with its original request ID and cancels the returned run. Reselection is immediate.

The handler atomically marks the accepted attempt Cancelled, clears staged data and records zero writes. Part and check updates compare the attempt state before saving. Late replies cannot replace the current selection. The cancellation notice confirms that nothing was imported. A disconnect keeps the browser `File` in memory while the page stays open. On reconnection [Retry](../revisit-event-imports/README.md) resolves the old attempt before starting another preview. Cancellation during a confirmed import follows [different rules](../confirm-event-import/README.md).

**Page behaviour across all phases.** At 360, 768 and 1,280 CSS pixels, both themes keep keyboard and touch actions within the viewport. Narrow tables become labelled records. Long names wrap. Dialogs trap focus and show a visible focus indicator. The [shared dialog](../../../../frontend/projects/components/src/lib/dialog/dialog.scss) uses a `48rem` breakpoint. The proposed import variant switches to a bottom sheet below 640 px without changing other dialogs. Closing returns focus to the invoking control or the new panel heading if the control disappeared.

`ImportEvents` sets busy or error state within 100 ms of activation. A status region announces phase changes and completion once. Errors remain available until resolved or dismissed. Progress updates avoid per-byte announcements. Text accompanies colour and reduced motion suppresses animation. Angular text bindings display file content literally. Logs exclude file data, credentials and household data.

**Walkthrough** — [Entry](../../../mocks/pages/admin-import/default.html) · [Editor](../../../mocks/pages/admin-import/read-only.html) · [Owner](../../../mocks/pages/admin-import/live.html) · [Denied](../../../mocks/pages/admin-import/forbidden.html) · [Offline](../../../mocks/pages/admin-import/offline.html) · [Format](../../../mocks/dialogs/admin-import-format/default.html) · [Example](../../../mocks/dialogs/admin-import-format/scroll.html) · [Drag over](../../../mocks/pages/admin-import/dragging.html) · [Accepted](../../../mocks/pages/admin-import/accepted.html) · [Several files](../../../mocks/pages/admin-import/multiple.html) · [Nothing to read](../../../mocks/pages/admin-import/unread.html) · [Transfer](../../../mocks/pages/admin-import/uploading.html) · [Checking](../../../mocks/pages/admin-import/checking.html) · [Cancelled](../../../mocks/pages/admin-import/cancelled.html) · [Cancellation notice](../../../mocks/notifications/admin-import-feedback/info.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-265`](../../../specs/L2.md#l2-265-enter-through-sources) | `L1-030` | Given an admitted editor or owner, when they choose "Import events" on Sources or open `/jobs/import` on the admin host, then Sources stays current and the back link returns to `/jobs`. Show file instructions, Format, Download template, upload controls, publication options, checks and history.<br><br>Given a signed-out, revoked or unauthorised visitor, when they request the page, a run, a download or a mutation, then apply L2-113 and L2-119 before revealing data. Recheck role and admin write protection on each mutation. A denied user can return to sign-in.<br><br>Given an editor, when choosing a destination, then allow drafts only. Owners can also choose "Go live straight away". Default to "Arrive as drafts" on each fresh upload. Drafts stay private. Every upload comes from Oggio itself, `https://www.oggio.ca`, which the owner has approved, so no source check accepts or refuses anything. |
| [`L2-266`](../../../specs/L2.md#l2-266-choose-a-file-and-understand-its-format) | `L1-030` | Given an idle page, when the user drags files over the target, then highlight it until drop or exit. Drop and the keyboard-accessible file picker accept any number of files of any type and send them one after another. Cancelling the picker leaves the page unchanged.<br><br>Given "Download template", when activated, then download a valid UTF-8 `oggio-events-template.json` with an example event. Format opens a dismissible sheet listing every field, type, constraint, required flag, category and the same example.<br><br>Given "Try with a sample file", when activated, then show a sample preview with no catalogue writes. Require explicit confirmation of a real file before writing any event. |
| [`L2-267`](../../../specs/L2.md#l2-267-accept-every-file) | `L1-030` | Given a chosen file, when it has any name, type or size, including empty, then accept it. The upload page never rejects a file.<br><br>Given an upload, when the server reads it, then count the entries of a top-level array or of an object's `events` array, and count any other valid JSON as one event. Read a UTF-8 or byte-order-marked UTF-16 file, allowing comments and trailing commas. There is no row limit.<br><br>Given a file from which no events can be read, or one over 50 MiB, which the server keeps without reading, when the upload finishes, then report it as accepted and say that no events could be read. Show no error. |
| [`L2-268`](../../../specs/L2.md#l2-268-track-and-cancel-an-upload) | `L1-030` | Given a chosen file, when transfer starts, then show name, size, transferred bytes, a labelled percentage progress bar and Cancel. At 100% announce checking separately until the result is ready.<br><br>Given transfer or checking in progress, when cancelled, then stop the request, discard staged bytes, ignore late responses, confirm nothing was imported and allow immediate reselection. Files not yet sent are dropped. Record an accepted attempt as Cancelled with zero writes.<br><br>Given a network failure, when the connection drops, then retain the current file while the page is open, explain the failure and offer Retry after reconnection. Never automatically import. |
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

Every chosen file is sent. It passes through a distinct checking phase and is accepted.

![Select and check a file — Upload an event file](diagrams/sequence-transfer.png)

A separate cancellation request survives the browser abort. A lost connection retains the file for an explicit retry.

![Cancel or lose a transfer — Upload an event file](diagrams/sequence-cancel.png)
