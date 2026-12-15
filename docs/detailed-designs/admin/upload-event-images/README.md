# Upload event images

## Overview

Editors and owners add photos to an event from its image gallery. The **upload dialog** accepts several photos at once and reports a separate result for each.

The **queue** is the list of chosen files in the dialog. A **local check** runs in the browser before any upload. A **rejected photo** passed the local checks and was not accepted by the server, or its request failed. An **added photo** is stored and visible in the gallery.

A photo remains private to Admin until its event goes live on Welcome.

## Description

`Upload` (`upload.ts`, `upload.html`) owns the queue. The file picker and the drop area feed the same `add` function. A drop on an empty gallery opens the dialog with the dropped files. A drop without files has no effect.

The browser and the server apply the same limits:

| Rule | Browser | Server |
|---|---|---|
| JPEG or PNG | File type | Detected from the file contents |
| Up to 8 MiB | File size | Request size, file size and re-encoded size |
| Readable image | Browser decoder | Every pixel decoded by SkiaSharp |
| Landscape, at least 1600 px wide | Decoded dimensions | Decoded dimensions and upright orientation |
| Up to 24 megapixels | Decoded dimensions | Decoded dimensions |

A file that fails a local check stays in the queue with its reason and a Remove button. It is never sent.

`save` uploads the ready photos one at a time, each in its own request. One failure does not stop the next photo. `AdminApi.upload` reports progress up to 99%. The last step waits for the server's answer. The dialog cannot close during an upload.

| Result | Row | Announcement |
|---|---|---|
| Local check failed | Reason and Remove | `notes.txt: Choose a JPG or PNG.` |
| Added | "Added" | `green.png added.` |
| Not accepted | Reason, Retry and Remove | `park.jpg: Couldn’t save your changes. Please try again.` |

The announcements go to one region with `role="log"`. Each result adds one line, so assistive technology reads it once. The rows carry no live region of their own.

`retry` sends only its own photo. An added photo never enters a second request. The button is disabled during the upload and takes focus again after another failure. After success focus moves to the list of photos. The dialog closes when every photo is added. Otherwise Done closes it and reports the number added.

A request can fail after the server has stored the photo, for example when the connection drops before the answer. Retry then adds the photo again, and the editor can delete the extra copy.

`PhotoUpload.Read` (`PhotoUpload.cs`) decodes one photo at a time to limit memory. It encodes the pixels again in the same format at quality 90. The new file omits the original file name, location and other embedded metadata. `AdminCatalogue.Add` stores the photo and appends it to the gallery without alt text.

**Implementation references** — [upload.ts](../../../../frontend/projects/admin/src/app/upload.ts) · [upload.html](../../../../frontend/projects/admin/src/app/upload.html) · [images.html](../../../../frontend/projects/admin/src/app/images.html) · [admin-api.ts](../../../../frontend/projects/admin/src/app/admin-api.ts) · [PhotoUpload.cs](../../../../backend/src/Oggio.Api/Admin/PhotoUpload.cs) · [AdminEventsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminEventsController.cs)

**Acceptance tests** — [admin-upload.spec.ts](../../../../frontend/e2e/specs/admin-upload.spec.ts) · [AdminApiTests.cs](../../../../backend/tests/Oggio.Tests/AdminApiTests.cs)

**Mocks** — [Empty dialog](../../../mocks/dialogs/admin-upload/default.html) · [Uploading with a file error](../../../mocks/dialogs/admin-upload/uploading.html) · [Mixed results](../../../mocks/dialogs/admin-upload/mixed.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-116`](../../../specs/L2.md#l2-116-event-images) | `L1-025` | File selection and drag and drop shall accept multiple landscape JPEG or PNG images at least 1600 px wide, up to 8 MiB and 24 megapixels. The dialog shall show progress and errors per file, announce each result once and offer Retry for a photo the server did not accept. The server shall validate, decode and re-encode each photo and remove embedded metadata. |
| [`L2-088`](../../../specs/L2.md#l2-088-forms-and-announcements) | `L1-020` | Controls shall have names and results shall be announced. |

## Diagrams

### System context

The editor supplies the photos. No external service takes part.

![System context — Upload event images](diagrams/c4-context.png)

### Containers

Each photo travels in its own request, so each has its own result.

![Containers — Upload event images](diagrams/c4-container.png)

### Components

`Upload` holds the queue. `PhotoUpload` repeats every check on the server.

![Components — Upload event images](diagrams/c4-component.png)

### Class structure

`QueuedImage.failed` marks a photo that Retry can send again.

![Class structure — Upload event images](diagrams/class-structure.png)

### Behaviour — Check chosen files

Local checks give an answer before any upload starts.

![Behaviour — Check chosen files](diagrams/sequence-check-chosen-files.png)

### Behaviour — Upload and retry

Photos that were added stay added while the editor retries the rest.

![Behaviour — Upload and retry](diagrams/sequence-upload-and-retry.png)
