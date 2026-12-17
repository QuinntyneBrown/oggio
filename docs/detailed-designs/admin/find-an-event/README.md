# Find an event

## Overview

Oggio Admin is a separate application at `admin.oggio.ca`. Editors and owners use it to look after event photos and choose the event on Welcome. The **Events** screen is its starting point. It lists each event that a member can curate and shows which ones need work.

An **event** is the original Charlie Brown Christmas concert, an upcoming listing found by discovery, or an earlier listing that has saved edits. A **published** event has a verified listing without a conflicting start time. Every other listing is a **draft**. A **cover** is the photo chosen to represent an event. The **Home marker** identifies the event currently on Welcome. Publication and the Home marker are independent.

## Description

`Events` (`events.ts`, `events.html`) renders the heading, search box, filter tabs and rows. `EventList` (`catalogue.ts`) loads the catalogue once when the screen opens, holds the query and returns the matching rows. Search ignores capitals and surrounding spaces. It compares the query with the title, venue and organiser.

`eventRow` (`models.ts`) describes one event. It resolves the cover, names the first image issue and lists the row actions:

| Condition, in order | Issue |
|---|---|
| The event has no image | `No images` |
| An image has no description | `n missing alt text` |
| No image is the cover | `No cover` |

The tabs apply after the query. "Needs images" keeps rows with an issue and "Drafts" keeps unpublished rows. Each tab count covers the whole catalogue, so a query does not change it. `visible` shows 30 rows. "Show more events" adds 30. A change of query or tab returns to the first 30.

Each row shows the same facts at every width. Its picture is 80 by 56 px, and 96 by 64 px from 48rem (768 px). The layout changes at 62rem (992 px):

| Width | Image count and issue | Publication state |
|---|---|---|
| Below 992 px | Summary line under the date and venue | `Published` or `Draft` in the same line |
| 992 px and wider | Images column | Dot and word in the Status column |

The template holds both versions and CSS displays one, so assistive technology reads each fact once.

`AdminEventsController.Events` serves `GET /api/admin/events` to signed-in members. `AdminCatalogue.List` starts with the original concert, adds listings that have not ended in start order and applies saved covers and images. A saved event that has left the feed remains as a draft. The selected pick keeps its saved state.

From 75rem (1200 px) the score, images and status columns are 130, 150 and 120 px wide. They are narrower from 992 px, where the design's widths would leave no room for the event.

`LoadState` covers loading and failure. With `pictures`, its six blank rows have the size of a real row. The filters show no count and the line under the title stays empty until the list arrives, so nothing moves. A failure shows "Couldn’t load events.", "Check your connection and try again." and "Try again". The alert holds the words alone. An empty catalogue offers "Check again". A search or filter without matches offers "Clear search and filters".

The row link and "Manage images" open `/events/:id/images`. "Put on the home page" opens the confirmation defined by `L2-117`. The action is disabled for the current pick and for an ineligible event. An ineligible event states its reason.

**Implementation references** — [events.ts](../../../../frontend/projects/admin/src/app/events.ts) · [events.html](../../../../frontend/projects/admin/src/app/events.html) · [events.scss](../../../../frontend/projects/admin/src/app/events.scss) · [catalogue.ts](../../../../frontend/projects/admin/src/app/catalogue.ts) · [models.ts](../../../../frontend/projects/admin/src/app/models.ts) · [AdminEventsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminEventsController.cs) · [AdminCatalogue.cs](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs)

**Acceptance tests** — [admin-events.spec.ts](../../../../frontend/e2e/specs/admin-events.spec.ts) · [admin-events-design.spec.ts](../../../../frontend/e2e/specs/admin-events-design.spec.ts)

**Mocks** — [Events](../../../mocks/pages/admin-events/default.html) · [Needs images](../../../mocks/pages/admin-events/needs.html) · [Drafts](../../../mocks/pages/admin-events/drafts.html) · [No results](../../../mocks/pages/admin-events/no-results.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-115`](../../../specs/L2.md#l2-115-admin-event-list) | `L1-025` | `/events` shall list the original concert, upcoming listings and the selected pick. Each row shall show its title, date, venue, cover state, image count, missing descriptions, publication state and any Home marker at every width from 320 px. Search and the three filters shall combine. Opening an event shall open its gallery. |
| [`L2-085`](../../../specs/L2.md#l2-085-reflow) | `L1-019` | The event list shall reflow at 320 px without horizontal scrolling. |

## Diagrams

### System context

A member works in Oggio Admin. Discovery supplies the upcoming listings before the member opens the screen.

![System context — Find an event](diagrams/c4-context.png)

### Containers

The admin web app makes one request for the list. The API reads listings and saved edits from the database.

![Containers — Find an event](diagrams/c4-container.png)

### Components

`EventList` owns the data and query. `Events` owns the tab and the number of visible rows.

![Components — Find an event](diagrams/c4-component.png)

### Class structure

`eventRow` derives the display facts from each `AdminEvent`. The row adds no server state.

![Class structure — Find an event](diagrams/class-structure.png)

### Behaviour — Search and filter events

Search and filters run in the browser on the loaded catalogue.

![Behaviour — Search and filter events](diagrams/sequence-search-and-filter.png)

### Behaviour — Open a gallery

The row link and the menu reach the same gallery. Publication continues in the `L2-117` confirmation.

![Behaviour — Open a gallery](diagrams/sequence-open-a-gallery.png)
