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

The tabs apply after the query. "Needs images" keeps rows with an issue and "Drafts" keeps unpublished rows. “Score review” keeps rows with a proposed score. Each count covers the rows that pass the text search and applied query before the tab takes effect. Every match is one continuous list; see [Scrolling](#scrolling).

### Scrolling

Admin Events follows the [Events design](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=wE29xa2zP5EaRRw46wkpkE): one list with "{shown} of {all}" above it, such as "412 of 1,240", and no "Show more events" button (L2-402). `results` holds every match, so a list of thousands would put thousands of rows, pictures and menus in the page. `VirtualRows` (`virtual-rows.ts`) keeps only the rows near the screen, the way Find outings does (L2-112).

`VirtualRows` takes the keys of the matches in order. It measures where the list sits against the window on scroll and resize, at most once per frame, and the height of each row once it renders. A row that has not rendered yet is assumed to be as tall as the first rows measured, or 88 px before any is. From the offsets it renders the rows on screen plus one screen height above and below, at most 60, and one `aria-hidden` spacer before and after them holding the height of the rest. The scrollbar therefore covers the whole list, and the page does not jump as rows come and go.

Each rendered row carries `aria-posinset` and `aria-setsize`, so a screen reader says "3 of 412". Focus inside the list pins the focused row and its neighbours in the page wherever the window is, so Tab and Shift+Tab reach every row in order and the browser scrolls each into view.

A new set of keys, from the search, filters, query, tab or order, discards the measurements. When the list's top is above the screen at that moment, the window scrolls back to it, so the list starts again from the first match. Nothing is fetched while scrolling: `EventList` loaded every event with one request, and its loading and failure states (`LoadState`) are the only ones the list has.

Each row shows the same facts at every width. Its picture is 80 by 56 px, and 96 by 64 px from 48rem (768 px). The layout changes at 62rem (992 px):

| Width | Image count and issue | Publication state |
|---|---|---|
| Below 992 px | Summary line under the date and venue | `Published` or `Draft` in the same line |
| 992 px and wider | Images column | Dot and word in the Status column |

The template holds both versions and CSS displays one, so assistive technology reads each fact once.

`AdminEventsController.Events` serves `GET /api/admin/events` to signed-in members. `AdminCatalogue.List` starts with the original concert, adds listings that have not ended in start order and applies saved covers and images. A saved event that has left the feed remains as a draft. The selected pick keeps its saved state.

The response includes the Toronto day, public facts keyed by event ID and the distinct activity names from the listing snapshot and the catalogue dictionaries. The activity vocabulary spans all runs and includes names with no current match. Each listing contributes its individual interest tags, local start time, city, age range, price, category and verification. Old edits without listings have limited facts. The API supplies no travel estimates or household checks. A run or source restricts the rows before the browser receives them.

The browser already needs the full inventory for image review. It compiles the same expression once per edit with the picker’s `EventSearch` and runs it on the loaded rows. This avoids a second catalogue request and preserves drafts that the picker excludes. L2-250’s 5,000-row test measures the shared evaluator. The activity counts use one pass over matches with the activity condition removed. Search within Activities hides choices without changing results. Each choice toggles a value in a top-level `activity IN` clause. All activities removes the clause. Grouped alternatives stay intact as a single condition.

`EventFilters`, `QueryField`, `SavedQueries` and `AskEvents` share that search. The Events scope excludes eligibility, distance, drive minutes and FROM in both suggestions and validation. A failed parse leaves the applied query intact. Ask only proposes text for review. The router replaces the current URL with the free text in `q`, applied expression including sort in `query` and tab in `show`. The run and source parameters survive. Reopening a link validates the expression again. The URL carries no saved names or prompts.

From 75rem (1200 px) the score, images and status columns are 130, 150 and 120 px wide. They are narrower from 992 px, where the design's widths would leave no room for the event.

`LoadState` covers loading and failure. With `pictures`, its six blank rows have the size of a real row. The filters show no count and the line under the title stays empty until the list arrives, so nothing moves. A failure shows "Couldn’t load events.", "Check your connection and try again." and "Try again". The alert holds the words alone. An empty catalogue offers "Check again". A search or filter without matches offers "Clear search and filters".

The row link and "Manage images" open `/events/:id/images`. "Put on the home page" opens the confirmation defined by `L2-117`. The action is disabled for the current pick and for an ineligible event. An ineligible event states its reason.

**Implementation references** — [events.ts](../../../../frontend/projects/admin/src/app/events.ts) · [virtual-rows.ts](../../../../frontend/projects/admin/src/app/virtual-rows.ts) · [events.html](../../../../frontend/projects/admin/src/app/events.html) · [events.scss](../../../../frontend/projects/admin/src/app/events.scss) · [catalogue.ts](../../../../frontend/projects/admin/src/app/catalogue.ts) · [models.ts](../../../../frontend/projects/admin/src/app/models.ts) · [AdminEventsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminEventsController.cs) · [AdminCatalogue.cs](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs)

**Acceptance tests** — [admin-events.spec.ts](../../../../frontend/e2e/specs/admin-events.spec.ts) · [admin-events-scroll.spec.ts](../../../../frontend/e2e/specs/admin-events-scroll.spec.ts) · [admin-events-design.spec.ts](../../../../frontend/e2e/specs/admin-events-design.spec.ts)

**Mocks** — [Events](../../../mocks/pages/admin-events/default.html) · [Needs images](../../../mocks/pages/admin-events/needs.html) · [Drafts](../../../mocks/pages/admin-events/drafts.html) · [No results](../../../mocks/pages/admin-events/no-results.html) · [Scrolled](../../../mocks/pages/admin-events/scrolled.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-115`](../../../specs/L2.md#l2-115-admin-event-list) | `L1-025` | `/events` shall list the original concert, upcoming listings and the selected pick. Each row shall show its title, date, venue, cover state, image count, missing descriptions, publication state and any Home marker at every width from 320 px. Search, query, activities, filters and order shall combine with all four tabs and survive reload. Opening an event shall open its gallery. |
| [`L2-402`](../../../specs/L2.md#l2-402-scroll-through-every-admin-event) | `L1-025` | Admin Events shall list every match in one virtually scrolled list with no "Show more events" button, the count "{shown} of {all}" above it, at most 60 rows in the page, positions for assistive technology and every row reachable by keyboard. |
| [`L2-085`](../../../specs/L2.md#l2-085-reflow) | `L1-019` | The event list shall reflow at 320 px without horizontal scrolling. |

## Diagrams

### System context

A member works in Oggio Admin. Discovery supplies the upcoming listings before the member opens the screen.

![System context — Find an event](diagrams/c4-context.png)

### Containers

The admin web app makes one request for the list. The API reads listings and saved edits from the database.

![Containers — Find an event](diagrams/c4-container.png)

### Components

`EventList` owns the data and query. `Events` owns the tab. `VirtualRows` decides which rows are in the page.

![Components — Find an event](diagrams/c4-component.png)

### Class structure

`eventRow` derives the display facts from each `AdminEvent`. The row adds no server state.

![Class structure — Find an event](diagrams/class-structure.png)

### Behaviour — Search and filter events

Search and filters run in the browser on the loaded catalogue. [Activity selections](../../../mocks/pages/admin-events/query.html) and their query reflect the same choices.

![Behaviour — Search and filter events](diagrams/sequence-search-and-filter.png)

### Behaviour — Open a gallery

The row link and the menu reach the same gallery. Publication continues in the `L2-117` confirmation.

![Behaviour — Open a gallery](diagrams/sequence-open-a-gallery.png)

### Behaviour — Scroll through the events

Scrolling only moves the window of rendered rows. New matches start the list again from the top.

![Behaviour — Scroll through the events](diagrams/sequence-scroll.png)
