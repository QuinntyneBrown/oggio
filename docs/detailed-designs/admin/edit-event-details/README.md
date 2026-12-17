# Edit event details

**Status:** Planned in [#536](https://github.com/QuinntyneBrown/oggio/issues/536).

## Overview

Staff can add optional details to an event in Oggio Admin: a summary, a description, things to know, notes on getting there and whether it is sold out or cancelled. The public [event page](../../events/open-an-event-page/README.md) shows each one that exists and leaves out the rest. Details are kept beside the event, one row per key, so a new kind of detail needs no change to the event itself.

**detail** — one optional fact about one event, stored as a key and a JSON value
**known key** — a key the server has a shape and limits for
**revision** — a number that changes whenever any detail changes, so readers can tell cheaply

Photos stay with [Manage event images](../manage-event-images/README.md).

## Description

### Storage

`EventDetails` has one row per event ID and key, with the JSON value, who changed it and when. The key is the event's full ID, so a refresh or an import that brings the same event back finds its details again. Nothing in the event's own record points to them.

`DetailKeys` is the one list of known keys. Each entry reads a JSON value into its typed form or says what is wrong with it: too long, the wrong shape, a control character or a web address. An unknown key in a request is refused. An unknown key in the database is skipped when read, so an older release can run beside a newer one.

Every save bumps one `AdminDocument` row, `event-details`, in the same transaction. `EventDetailsCache` on each replica compares that revision at most every 30 seconds and reloads the table only when it differs.

### The page

`/events/:id/details` opens from the event's menu on Events. One `GET` returns the event's heading, its public address, every stored detail and a version made from the newest change. The form is one signal-based form with a remaining-characters count per field.

`PUT` sends the whole set with that version. The server validates every key before it writes any. A key that arrives empty is deleted. If the stored version differs, nothing is written and the page offers "Reload". The existing unsaved-changes guard asks before leaving.

Editors and owners may save. The role check is the one every Admin write already uses.

### Transfers

`og events export` adds a `details` object to each event that has any. `og events import` and the Admin import store them with the event. A file with no `details` leaves stored ones alone, so an older export never erases staff work.

| Endpoint | Purpose |
|---|---|
| `GET /api/admin/events/{id}/details` | The event's heading, address, details and version |
| `PUT /api/admin/events/{id}/details` | Replaces the set. Needs the version it was read at. |

| Outcome | Result |
|---|---|
| Saved | 200 with the new version, then "Details saved" |
| A field is too long, malformed or holds a web address | 400 ProblemDetails naming each field |
| Changed by someone else | 409, then "Someone else changed these details." |
| Not an editor or owner | 403 |
| Unknown event | 404 |

**Mocks** — [Details](../../../mocks/pages/admin-event-details/default.html) · [Nothing added](../../../mocks/pages/admin-event-details/empty.html) · [Invalid](../../../mocks/pages/admin-event-details/invalid.html) · [Saved](../../../mocks/pages/admin-event-details/saved.html) · [Changed elsewhere](../../../mocks/pages/admin-event-details/stale.html) · [Leave without saving](../../../mocks/dialogs/admin-details-leave/default.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-303`](../../../specs/L2.md#l2-303-event-details-in-oggio-admin) | `L1-034` | Staff shall add, change and clear each optional detail of an event, with validation and protection from concurrent edits. |
| [`L2-304`](../../../specs/L2.md#l2-304-event-detail-store) | `L1-034` | Details shall be stored beside the event by key, validated by a list of known keys, and survive refreshes and transfers. |

## Diagrams

### Components

The Admin writes details. Every replica of the API learns of the change within 30 seconds.

![Components](diagrams/c4-component.png)

### Class structure

One row per event and key. The known keys decide what a value may hold.

![Class structure](diagrams/class-structure.png)

### Behaviour — Save details

Nothing is written unless every field is valid and nobody else has saved since.

![Behaviour — Save details](diagrams/sequence-save-details.png)
