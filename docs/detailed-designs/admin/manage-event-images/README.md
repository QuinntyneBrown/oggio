# Manage event images

## Overview

Each event has an image gallery in Oggio Admin. Editors and owners describe photos, choose the cover and delete photos they no longer need.

**Alt text** is the description that screen readers read aloud. The **cover** is the photo that represents the event. A **live cover** is the cover of the event on Welcome. **Undo** restores a deleted photo for one minute.

[Upload event images](../upload-event-images/README.md) covers the arrival of new photos.

## Description

`Images` (`images.ts`, `images.html`) shows a tile per photo. A tile names its photo and marks the cover and any missing alt text. Choosing a tile opens the details: a panel beside the gallery from 62rem (992 px), or a dialog below that width.

The details show the photo in two crops, 21:9 for wide screens and 4:3 for phones, with its dimensions, size, uploader and date.

### Description and cover

Alt text is 1 to 140 characters after trimming. "Save alt text" stays disabled for a blank or unchanged value. "Make cover" needs a saved description. The server applies both rules again. A failed save shows the reason and keeps the text in the field. Closing the details discards an unsaved edit.

The first described photo becomes the cover when the event has none. A change to the live cover updates Welcome.

### Deletion and Undo

| Photo | Confirmation |
|---|---|
| Not the cover | It comes off the event. |
| Cover, with another photo | The next photo with alt text becomes the cover. |
| Only photo, event not live | The event will have no picture. |
| Live cover, no other photo with alt text | Delete is disabled, with the reason. |

`AdminCatalogue.Delete` moves the photo to a `DeletedImage` entry. The entry holds the position, the cover state, the admin who deleted it and a deadline one minute later. `Restore` requires the same admin and an earlier time than the deadline. It puts the photo back in its position and returns its cover state. The next save after the deadline removes the stored bytes. A photo that a [collection](../../collections/manage-collections/README.md) uses as its hero stays until a save after the collection lets it go.

The Undo message has its own 60-second limit, which continues while the pointer or keyboard focus is on it. The server decides the outcome. A 404 from `restore` shows "This image can no longer be restored." without suggesting another attempt.

### Keyboard focus

Each change disables or removes the button that started it. `focusPhoto` then chooses the next position:

| Result | Focus |
|---|---|
| Alt text saved or cover changed | That photo |
| Photo deleted | The photo now in its position, the last photo, or the event title |
| Deletion undone | The restored photo, scrolled into view |
| Undo refused | The event title |
| Message expired or dismissed while focused | The event title |

`Feedback` reports the last case through `focusLost`.

**Implementation references** — [images.ts](../../../../frontend/projects/admin/src/app/images.ts) · [images.html](../../../../frontend/projects/admin/src/app/images.html) · [feedback.ts](../../../../frontend/projects/admin/src/app/feedback.ts) · [AdminEventsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminEventsController.cs) · [AdminCatalogue.cs](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs)

**Acceptance tests** — [admin-images.spec.ts](../../../../frontend/e2e/specs/admin-images.spec.ts) · [AdminApiTests.cs](../../../../backend/tests/Oggio.Tests/AdminApiTests.cs)

**Mocks** — [Gallery](../../../mocks/pages/admin-event-images/default.html) · [Image details](../../../mocks/pages/admin-event-images/selected.html) · [Delete the cover](../../../mocks/dialogs/admin-delete-image/cover.html) · [Protected cover](../../../mocks/dialogs/admin-delete-image/only-cover.html) · [Undo](../../../mocks/notifications/admin-image-notice/deleted.html) · [Restored](../../../mocks/notifications/admin-image-notice/info.html) · [Too late](../../../mocks/notifications/admin-image-notice/danger.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-116`](../../../specs/L2.md#l2-116-event-images) | `L1-025` | The details shall show both crops and keep changes on failed saves. A cover shall have a saved description. The last described live cover shall not be deleted. Undo shall be available to the deleting admin for up to one minute. Keyboard focus shall continue from the affected photo. |
| [`L2-087`](../../../specs/L2.md#l2-087-focus-and-dialogs) | `L1-020` | Closing a dialog shall return focus to its opener, or to the result when the opener is gone. |

## Diagrams

### System context

Editors manage photos in Admin. Visitors see only the live cover.

![System context — Manage event images](diagrams/c4-context.png)

### Containers

The API owns the cover rules and the Undo deadline.

![Containers — Manage event images](diagrams/c4-container.png)

### Components

`Images` runs every change through `Action` and reports it through `Feedback`.

![Components — Manage event images](diagrams/c4-component.png)

### Class structure

`DeletedImage` holds what `Restore` needs to rebuild the gallery.

![Class structure — Manage event images](diagrams/class-structure.png)

### Behaviour — Describe and choose a cover

A photo needs a saved description before it can be the cover.

![Behaviour — Describe and choose a cover](diagrams/sequence-describe-and-choose-a-cover.png)

### Behaviour — Delete and undo

The server decides whether Undo is still possible.

![Behaviour — Delete and undo](diagrams/sequence-delete-and-undo.png)
