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

Admin Events follows the [Events design](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=wE29xa2zP5EaRRw46wkpkE): one list with "{shown} of {all}" above it, such as "412 of 1,240", and no "Show more events" button (L2-403). `results` holds every match, so a list of thousands would put thousands of rows, pictures and menus in the page. `VirtualRows` (`virtual-rows.ts`) keeps only the rows near the screen, the way Find outings does (L2-112).

`VirtualRows` takes the keys of the matches in order. It measures where the list sits against the window on scroll and resize, at most once per frame, and the height of each row once it renders. A row that has not rendered yet is assumed to be as tall as the first rows measured, or 88 px before any is. From the offsets it renders the rows on screen plus one screen height above and below, at most 60, and one `aria-hidden` spacer before and after them holding the height of the rest. The scrollbar therefore covers the whole list, and the page does not jump as rows come and go.

Each rendered row carries `aria-posinset` and `aria-setsize`, so a screen reader says "3 of 412". Focus inside the list pins the focused row and its neighbours in the page wherever the window is, so Tab and Shift+Tab reach every row in order and the browser scrolls each into view.

A new set of keys, from the search, filters, query, tab or order, discards the measurements. When the list's top is above the screen at that moment, the window scrolls back to it, so the list starts again from the first match. The list sets `overflow-anchor: none`, so the browser never shifts the page to make up for rows that come and go. Returning to the list (`L2-402`) records where the opened row stood in the window, and `reveal` puts it back there, measuring again as rows render until it stands in the same place.

Nothing is fetched while scrolling: `EventList` loaded every event with one request, and its loading and failure states (`LoadState`) are the only ones the list has.

Each row shows the same facts at every width. Its picture is 80 by 56 px, and 96 by 64 px from 48rem (768 px). The layout changes at 62rem (992 px):

| Width | Image count and issue | Publication state |
|---|---|---|
| Below 992 px | Summary line under the date and venue | `Published` or `Draft` in the same line |
| 992 px and wider | Images column | Dot and word in the Status column |

The template holds both versions and CSS displays one, so assistive technology reads each fact once.

`AdminEventsController.Events` serves `GET /api/admin/events` to signed-in members. `AdminCatalogue.List` starts with the original concert, adds listings that have not ended in start order and applies saved covers and images. A saved event that has left the feed remains as a draft. The selected pick keeps its saved state.

The response includes the Toronto day, public facts keyed by event ID and the distinct activity names from the listing snapshot and the catalogue dictionaries. The activity vocabulary spans all runs and includes names with no current match. Each listing contributes its individual interest tags, local start time, city, age range, price, category and verification. Old edits without listings have limited facts. The API supplies no travel estimates or household checks. A run or source restricts the rows before the browser receives them.

The browser already needs the full inventory for image review. It compiles the same expression once per edit with the picker’s `EventSearch` and runs it on the loaded rows. This avoids a second catalogue request and preserves drafts that the picker excludes. L2-250’s 5,000-row test measures the shared evaluator. The activity counts use one pass over matches with the activity condition removed. Search within Activities hides choices without changing results. Each choice toggles a value in a top-level `activity IN` clause. All activities removes the clause. Grouped alternatives stay intact as a single condition.

`EventFilters`, `QueryField`, `SavedQueries` and `AskInWords` share that search. The Events scope excludes eligibility, distance, drive minutes and FROM in both suggestions and validation. A failed parse leaves the applied query intact. Ask writes a query for review and runs it only on Use query. The router replaces the current URL with the free text in `q`, applied expression including sort in `query` and tab in `show`. The run and source parameters survive. Reopening a link validates the expression again. The URL carries no saved names or prompts.

From 75rem (1200 px) the score, images and status columns are 130, 150 and 120 px wide. They are narrower from 992 px, where the design's widths would leave no room for the event.

`LoadState` covers loading and failure. With `pictures`, its six blank rows have the size of a real row. The filters show no count and the line under the title stays empty until the list arrives, so nothing moves. A failure shows "Couldn’t load events.", "Check your connection and try again." and "Try again". The alert holds the words alone. An empty catalogue offers "Check again". A search or filter without matches offers "Clear search and filters".

The row link and "Manage images" open `/events/:id/images`. "Put on the home page" opens the confirmation defined by `L2-117`. The action is disabled for the current pick and for an ineligible event. An ineligible event states its reason.

### Return to the list

An editor often works through many events one by one, so coming back must not lose their place (`L2-402`). `EventsReturn` (`events-return.ts`) is a root service that holds one place in memory: the list's address, the event that was opened and how far the window was scrolled.

`Events` listens to the router. When a navigation starts towards `/events/:id/images`, `/score` or `/details`, from a row link or the actions menu, it calls `leave` with the address the browser shows. That address already holds the search in `q`, the query in `query`, the tab in `show` and any tags, because the list replaces its address as they change.

The back link on Images, Score and Details, and their "Return to Events" and "Back to events" links, ask `link(id)` for their address. When the place names this event they get the list's address; otherwise, after a direct link or a reload, they get the plain `/events`. Moving between an event's views keeps the place, so the way back still works.

When `Events` opens, it calls `find` with its own address. A match means it was reached by "< Events" or by the browser's Back, which returns to the history entry the list replaced. Every match is in the list again (see [Scrolling](#scrolling)). It loads the events again, so a change saved on the event's page shows in its row. After the router's own scroll to the top, and once the rows have rendered, the list scrolls back. If the opened event is still out of view, because rows changed or were measured again, `VirtualRows.reveal` scrolls it to the middle of the window and so brings it into the page. Then the place stops applying, and a new query or tab starts the list again from the top.

The place is not stored in the browser, so a reload or a new tab opens the list from its address alone, as a shared link does.

### Write a query from plain words

An editor should not need to know the fields, the date format or every city of a region to search (`L2-405`). Ask on Events holds `AskInWords` (`ask-in-words.ts`), which turns words such as "events happening in the GTA tomorrow" into a query of the Events language, shows it, and offers **Copy** and **Use query**.

The words are read in the browser by `writeQuery` (`plain-query.ts`), a pure function with no model and no request. It is given the words, today in Toronto, the areas and their cities, and the activities, categories, cities and tags of the loaded events. It reads the words from left to right, longest phrase first, and keeps a term for each thing it recognises:

| Words | Term |
|---|---|
| today, tonight, tomorrow, this weekend, next 7 days, next week, a day of the week | `date >= "…" AND date <= "…"` from `datePresets`, so a day is counted as the Date filter counts it. Tonight adds the Evening time. |
| An area's name or another name for it, such as "GTA" | The area's cities that events are in, merged with any city named into one `city IN (…)` |
| A city that events are in | `city IN (…)` |
| free, under $20, up to $20 | `price = 0`, `price < 20`, `price <= 20` |
| morning, afternoon, evening, after 4 pm, before noon | The Filters times, or `startTime >= "16:00"`, `startTime < "12:00"` |
| 5 year olds, age 5, adults | `age = 5`, `minAge >= 18` |
| verified | `verified = true` |
| An activity or a category that events have | `activity IN (…)`, `category IN (…)` |
| A tag in use, such as "Family Day Out tag" or "not tagged 18+" | `tag = "Family Day Out"`, `NOT tag IN ("18+")`, as the Tags filter writes them |
| cheapest first, best rated, soonest first, latest first | `ORDER BY …` from the sort choices |

Words such as "write", "a", "query", "find", "events" and "happening" are passed over. Any other word is listed under the suggestion as not used, so the editor sees what was left out. With no term, nothing is suggested.

A tag is confirmed against the tags in use before a `tag` condition is written (`L2-405` criteria 6 and 7). The tags are those of the loaded events, which carry them in `facts.tags`, so nothing is requested. A tag and the words are compared with their spaces closed up, by the number of letters to add, drop, change or swap. The allowance grows with the tag's length:

| Tag's letters | Beside "tag", "tags" or "tagged" | With no such word |
|---|---|---|
| Fewer than 3 | 0 | 0 |
| 3 to 4 | 1 | 0 |
| 5 | 1 | 1 |
| 6 to 9 | 2 | 1 |
| 10 to 11 | 2 | 2 |
| 12 or more | 3 | 2 |

One word with no "tag" beside it must be the tag itself or its plural. The query holds the tag as stored, and a different spelling is named under it: "“famly day out” is read as the tag “Family Day Out”."

The word "tag" is settled first, before any other word is read. `writeQuery` looks for the closest tag in the words before it ("Family Day Out tag"), then in the words after it ("tagged as Rainy day"). When neither is close enough, up to 3 of those words are set aside as not used, up to the nearest joining word such as "with" or "the". They make no `category`, `activity` or `city` condition, so a tag that no event has is never swapped for a category that shares a word with it. With no "tag" word, a tag of several words still wins over a shorter name at the same place, and a name of the same length keeps its own field.

A region is never a fixed list in the browser. `AdminCatalogue.List` adds `areas` to `GET /api/admin/events`: each area of the catalogue with its name, the other names in `also` and the places of the area that rows of this list are in, as `NearestCity` names them. "GTA" is another name of Greater Toronto in `catalog.json`. An area with no such city is left out, so a region with no events makes no condition.

`AskInWords` checks the query with the Events scope's `validate` before it is shown. Copy writes the exact text with `navigator.clipboard.writeText` and announces "Query copied." in a status region. A refusal names the fallback. Use query switches the search to Query with the text and applies it, as Apply does. The on-device Prompt API of `L2-252` stays in the shared picker; Events no longer offers it, so nothing on Events depends on Chrome.

**Implementation references** — [events.ts](../../../../frontend/projects/admin/src/app/events.ts) · [virtual-rows.ts](../../../../frontend/projects/admin/src/app/virtual-rows.ts) · [events-return.ts](../../../../frontend/projects/admin/src/app/events-return.ts) · [events.html](../../../../frontend/projects/admin/src/app/events.html) · [events.scss](../../../../frontend/projects/admin/src/app/events.scss) · [catalogue.ts](../../../../frontend/projects/admin/src/app/catalogue.ts) · [models.ts](../../../../frontend/projects/admin/src/app/models.ts) · [AdminEventsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminEventsController.cs) · [AdminCatalogue.cs](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs) · [plain-query.ts](../../../../frontend/projects/admin/src/app/plain-query.ts) · [ask-in-words.ts](../../../../frontend/projects/admin/src/app/ask-in-words.ts)

**Acceptance tests** — [admin-events.spec.ts](../../../../frontend/e2e/specs/admin-events.spec.ts) · [admin-events-return.spec.ts](../../../../frontend/e2e/specs/admin-events-return.spec.ts) · [admin-events-scroll.spec.ts](../../../../frontend/e2e/specs/admin-events-scroll.spec.ts) · [admin-events-design.spec.ts](../../../../frontend/e2e/specs/admin-events-design.spec.ts) · [admin-events-ask.spec.ts](../../../../frontend/e2e/specs/admin-events-ask.spec.ts)

**Mocks** — [Events](../../../mocks/pages/admin-events/default.html) · [Needs images](../../../mocks/pages/admin-events/needs.html) · [Drafts](../../../mocks/pages/admin-events/drafts.html) · [No results](../../../mocks/pages/admin-events/no-results.html) · [Scrolled](../../../mocks/pages/admin-events/scrolled.html) · [Ask](../../../mocks/pages/admin-events/ask.html) · [Suggested query](../../../mocks/pages/admin-events/ask-suggested.html) · [Copied](../../../mocks/pages/admin-events/ask-copied.html) · [Nothing to suggest](../../../mocks/pages/admin-events/ask-nothing.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-115`](../../../specs/L2.md#l2-115-admin-event-list) | `L1-025` | `/events` shall list the original concert, upcoming listings and the selected pick. Each row shall show its title, date, venue, cover state, image count, missing descriptions, publication state and any Home marker at every width from 320 px. Search, query, activities, filters and order shall combine with all four tabs and survive reload. Opening an event shall open its gallery. |
| [`L2-402`](../../../specs/L2.md#l2-402-return-to-the-events-list-as-it-was-left) | `L1-025` | "< Events" on an event's pages and the browser's Back shall return to the Events list with the same search, filters, tab, tags, order and scroll, with the opened event in view. An event opened another way shall return to the plain list. |
| [`L2-403`](../../../specs/L2.md#l2-403-scroll-through-every-admin-event) | `L1-025` | Admin Events shall list every match in one virtually scrolled list with no "Show more events" button, the count "{shown} of {all}" above it, at most 60 rows in the page, positions for assistive technology and every row reachable by keyboard. |
| [`L2-405`](../../../specs/L2.md#l2-405-write-an-events-query-from-plain-words) | `L1-025` | Ask on Events shall turn plain words into a valid Events query in the browser, with relative days as dates, a region as the cities that events are in and a tag in use as a `tag` condition, past a small spelling mistake, and offer Copy and Use query. Words that make no valid query shall suggest nothing. A query already filled in is where Ask starts, until Start fresh. |
| [`L2-085`](../../../specs/L2.md#l2-085-reflow) | `L1-019` | The event list shall reflow at 320 px without horizontal scrolling. |

## Diagrams


#### Start from the query already filled in

Ask builds on what the editor has, so a query is never lost by pressing Ask (criteria 8 to 11, [issue 787](https://github.com/QuinntyneBrown/oggio/issues/787)). `EventSearchTools` passes the Query field's text to `AskInWords` as `start` when the validator accepts it. A query with a mistake stays in Query and Ask starts empty. Ask shows the start above the words, with **Start fresh**.

On **Write query**, `refine` (`plain-query.ts`) joins the start and the written query. It compiles both to their top-level terms, drops the start's terms on any field the words name, adds the new terms with `AND`, keeps the start's `FROM`, and keeps the start's `ORDER BY` unless the words give one. A top-level `OR` is bracketed first. The validator checks the result as before.

**Start fresh** sets the start aside inside `AskInWords` only: Query keeps its text until **Use query** replaces it. The words live in `EventSearch.asked`, bound to `AskInWords.words` as a model, so they outlast a switch to Query or Filters, which removes `AskInWords` from the page.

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

### Behaviour — Return to the list

"< Events" and the browser's Back both reach the list as it was left. A direct link has no place to return to.

![Behaviour — Return to the list](diagrams/sequence-return-to-the-list.png)

### Behaviour — Write a query from plain words

The list brings the areas with the events. The words become a query in the browser, which the validator checks before it is shown.

![Behaviour — Write a query from plain words](diagrams/sequence-write-a-query.png)
