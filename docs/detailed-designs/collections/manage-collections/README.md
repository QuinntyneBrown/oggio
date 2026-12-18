# Manage collections

**Status:** Implemented, behind `Collections:Enabled`. The Collections list, the editor’s details, hero, sections and history are built. Considered complete on 17 December 2026, when [#555](https://github.com/QuinntyneBrown/oggio/issues/555) was closed.

## Overview

A collection gathers events under a theme that the Oggio team chooses, such as free things to do this summer. Each collection has a public page, can fill carousels on Today and can send email updates. This feature covers the Oggio Admin side of a collection's page: the Collections list, creating a collection, its details and address, its hero image, its page sections, the page preview, the history and the protections that every collection write receives.

**collection** — themed set of events with its own page, sections and email list
**slug** — part of a collection's address after `oggio.ca/c/`
**draft** — saved working copy of a collection that families do not see
**live version** — copy of a collection that families see, set by the last publish
**section** — block of the page under the hero: a carousel, text, a featured event or an email signup
**hero** — wide picture at the top of the page, with its alt text and the edge kept in view

Which events belong is designed in [Choose collection events](../choose-collection-events/README.md). Saving, publishing, scheduling and deleting are designed in [Publish a collection](../publish-a-collection/README.md). The family page is designed in [Open a collection page](../open-a-collection-page/README.md), carousels in [Fill carousels from collections](../fill-carousels-from-collections/README.md), and emails in [Subscribe to collection updates](../subscribe-to-collection-updates/README.md) and [Send collection updates](../send-collection-updates/README.md).

## Description

### Navigation

The admin shell gains Collections after Carousels, at `/collections`. Collections stays current on a collection's own page. From 768 px the sidebar lists Events, Sources, Carousels, Collections, Home page and Admins. Below 768 px the bottom bar holds Events, Carousels, Collections, Home page and More. `MoreTab` is a `<details>` menu that holds Sources and Admins, closes with Escape and returns focus to its summary. It shows as current on their pages (L2-325 criteria 1 and 2). The five columns share the width, each at least as wide as its label and at least 44 px wide and tall (L2-343 criterion 2). This changes L2-114 criteria 1 and 2.

### Storage

`AdminCollections` follows `AdminCarousels`. It keeps every collection in one `AdminDocument` row with the ID `collections`. The row's `Version` guards each read-modify-write across API replicas. The document holds a `CollectionBook`: the `StoredCollection` records, `Slugs`, a map from every slug in use or ever published to its collection, and `Uploads`, the time each hero was uploaded here.

`StoredCollection` holds the `Id`, the `Draft`, the `Live` version or none, `GoesLiveAt`, `PublishedAt`, an integer `Version`, `UnpublishedSlug` and the `History`. The last line of the history says who edited it and when. `UnpublishedSlug` is the draft's address while no publish has used it: the public page answers it with 404, because a browser would remember a redirect from it and loop once it is published. Another draft address replaces it and lets it go. `CollectionDraft` holds `Name`, `Tagline`, `Intro`, `Slug`, `Hero`, `Events`, `Sections` and `Emails`. `Events` is designed in [Choose collection events](../choose-collection-events/README.md) and `Emails` in [Send collection updates](../send-collection-updates/README.md).

`CollectionSection` has an `Id`, a `Kind` and the fields of that kind.

| Kind | Fields |
|---|---|
| `carousel` | `Title` (1 to 40 characters), `Source` (`self`, a collection ID or `query`), `Query` (while the source is `query`) and `Limit` (1 to 30, 12 by default) |
| `text` | `Heading` (1 to 60 characters) and `Text` (1 to 1,200, plain text) |
| `featured` | `EventId` and `Why` (1 to 280 characters) |
| `signup` | `Heading` (1 to 60 characters) and `Text` (1 to 200) |

Records bind with unknown members disallowed, as `CarouselDraft` does, so an unexpected field answers 400 ProblemDetails (L2-341 criterion 2).

### The list

`CollectionsPage` reads `GET api/admin/collections`. Each `CollectionRow` carries the ID, slug, name, tagline, status, the scheduled time, hero photo and focus, the number of events and how they are chosen, the number of confirmed subscribers or emails off, and who edited it last and when. Rows come most recently edited first (L2-325 criterion 5). One document read and one grouped count of `CollectionSubscriptions` produce the list.

The number of events comes from `CollectionEvents`, which the public page uses too, so the two never disagree. Until email updates exist, every row says "Emails off".

The filters and the search run in the browser. The search compares names in lower case after Unicode NFD with combining marks removed, so case and accents are ignored (L2-325 criterion 4). "Copy link" writes `https://oggio.ca/c/{slug}` with the Clipboard API and announces "Link copied · oggio.ca/c/{slug}" politely. "View page" shows only on a published row.

### Creating a collection

`NewCollectionDialog` asks for a name and shows the address as it is typed. The browser's `slugFrom` and the server's `CollectionSlugs.From` apply the same steps: lower case, accents removed through NFD, each run of other characters replaced by one `-`, no `-` at either end, at most 60 characters (L2-326 criterion 3). A name whose slug would be shorter than 3 characters is refused with "Use at least 3 letters or numbers."

`POST api/admin/collections` with the name creates a draft and answers 201 with its ID and slug. The draft has the two sections of L2-329 criterion 10 and email updates on (L2-339 criterion 1). A slug that `Slugs` already holds answers 409, and the dialog shows "oggio.ca/c/{slug} is taken. Choose another name." The button reads "Creating…" and stays disabled until the answer, so nothing is sent twice (L2-325 criterion 8).

### The editor

`CollectionEditor` opens at `/collections/:id` and reads `GET api/admin/collections/{id}`. `CollectionDetail` carries the draft, the live version's status and dates, the event and subscriber counts, the history and the `Version`. The editor holds the draft in signals and compares it with the loaded copy to derive `dirty`, as `CarouselEditor` does. Three tabs follow the tabs pattern: arrow keys move between them and Tab enters the panel (L2-343 criterion 3). The Page tab holds Details, Hero image and Page sections.

**Details** holds Name, Tagline, Introduction and Link, with the limits of L2-326 criterion 2. The Link field keeps only `a-z`, `0-9` and `-` as it is typed. On a published collection its hint says that the old link keeps working. Publishing a new slug keeps the old one in `Slugs` against the same collection, which the page answers with 301 (L2-333 criterion 3). A slug stays in `Slugs` after its collection is deleted, so no other collection gets it (L2-326 criterion 6).

**Hero image** shows the hero at 21:9 with "Replace", "Keep in view" and "Alt text" (L2-327 criterion 1). `HeroImage` holds `PhotoId`, `Alt` and `Focus` (`top`, `middle` or `bottom`). The frame sets `object-position` from the focus, as every crop does (L2-327 criterion 7). The admin host serves no `/images/` path, so admin screens load the picture from the existing `GET api/admin/photos/{id}`. That path serves a photo only while an event holds it, a collection uses it as its hero, or it is among `Uploads`.

"Replace" opens `HeroSheet`. Its library comes from `GET api/admin/collections/heroes`: the collections' heroes, the latest edit first, and the 24 newest event covers with alt text, each photo once. The sheet puts the draft's own hero first and chooses it. Only covers stored in Oggio as an `AdminPhoto` appear, because a hero is always served from Oggio's own path. Choosing one copies its alt text into "Alt text", where it can be changed, and starts from the middle (L2-327 criterion 5). The save checks a new choice again: the photo must still exist and be an upload, another collection's hero or a described cover. Anything else answers 400 with "That image is no longer here. Choose another."

An event's photo can be a hero after the event lets it go. `AdminCatalogue` removes a deleted photo once its undo time has passed, and now keeps one that a draft or live hero uses. It looks again each time the catalogue is saved.

An upload goes to `POST api/admin/collections/heroes`. `HeroUpload` accepts one landscape JPEG or PNG of at least 2400 × 1000 px, up to 8 MiB and 24 megapixels. It decodes the file, re-encodes it and drops its metadata, as `PhotoUpload.Read` does for event photos, and stores an `AdminPhoto`. A refusal names the broken rule and the actual size, and the current hero stays (L2-327 criteria 3 and 4). `BodyLimit` lets this one address, and the event photo upload, pass 16 KiB (L2-093).

An upload is stored before anyone saves a draft with it, so some are never used. Each upload removes those older than a day that no draft or live hero uses.

`CollectionsController` serves the crops of published heroes, rendered by `HeroCrop`, at `GET /images/collections/{photo}/{focus}/{size}.jpg`. The sizes are the widths 640, 1280 and 2400 at 21:9, `og` at 1200 × 630 and `email` at 1200 × 600 (L2-327 criterion 8). Every crop is a JPEG, so link previews and mail apps can read it. Each crop is rendered once, kept in memory while it is in use and answered with `Cache-Control: public, max-age=31536000, immutable`, because a photo never changes under its ID.

**Page sections** is `CollectionSections`, with `CollectionSectionFields` for the one that is open: the sections in order, each with its kind, a summary, a button that opens it in place and says whether it is open, "Move up", "Move down" and "Remove" (L2-329 criteria 1 and 2). One section is open at a time. "Add section" offers the four kinds, adds the new one last and opens it. A collection holds 1 to 12 sections and at most one signup, so the signup kind is unavailable while one exists (L2-329 criterion 3).

A carousel's "Shows" lists "This collection’s events", each other published or scheduled collection and "Events matching a query". A query is written in the language of [a rule](../choose-collection-events/README.md), passes the same checks and names its problem as `sections.{n}.query`. `CollectionQueries` asks `POST api/admin/collections/events/match` what each one finds, once while the editor is open: at once for a saved query, and after a pause of 400 ms for a typed one. A query that reached no answer offers "Try again". A carousel that shows something else keeps its query only until the save. A featured event is chosen from `POST api/admin/collections/events/search`, which searches published, upcoming events with a picture. `EventFinder` is that search, shared with the Events tab. The editor shows "This event has ended. Choose another." for a featured event that no longer qualifies (L2-329 criterion 7).

After a move, focus stays on the same button of the moved row. After a removal, focus moves to the next row, or to "Add section" when none is left. Each move announces the new position politely (L2-343 criterion 4).

### Restaurants

A draft holds `RestaurantIds`, the restaurants in order, beside its events (L2-383). They are stored in the same document and version as the rest of the draft, so history, publish and schedule treat them like the events. Restaurants have no date, so they never drop out as events do: only an editor removes one. The admin API checks that each ID names a restaurant when the list is saved, except those already in the draft, so a restaurant removed later never blocks another save. The editor's detail lists each restaurant with its status, so the editor flags one that is closed, unpublished or removed. The public page, the picker and `og collections` follow.

### Page preview

From LG, `CollectionPreview` sits beside the form on every tab and stays in view while the form scrolls. Below LG it follows the form, before the history. It shows `oggio.ca/c/{slug}`, the hero with the name and tagline, and each section in miniature (L2-329 criterion 11).

It is drawn in the browser from the draft's signals, so an edit appears at once (L2-342 criterion 5). The editor already holds the collection's own events and its featured events. For a carousel of another collection, each `CollectionChoice` in `Others` carries how many events families would see and the pictures of the first five. These are the published version's events, or the draft's for a scheduled collection. Only a carousel of a query needs an answer from the server, which `CollectionQueries` holds.

### Versions, history and checks

`PUT api/admin/collections/{id}` saves the draft with the `Version` the editor loaded. So far it takes `CollectionDetails` (the name, tagline, introduction, address, hero, picked events, sections and version). The hero, the events and the sections must be sent, with `null` for no hero and an empty list for no events, so a page opened before a release cannot remove them by leaving them out. The server checks them in `AdminCollections` and leaves the rest of the draft as it is. A save that changes nothing adds nothing to the history. The server repeats every browser rule and adds its own: the slug and its uniqueness, events that can be shown, and collections that are published or scheduled (L2-341 criterion 2). The static class `CollectionSections` checks each section and names the problem by place and field, such as `sections.2.title`, so the editor opens that section and goes to the field. It keeps only the members of the section's own kind. A source or featured event that was in the draft already stays allowed after it is unpublished or ends, so it never blocks other work. A draft may lack a section's words or event, as it may lack a tagline. Publishing checks for them.

`CollectionDetail` also carries the featured events that can be shown now and the other published and scheduled collections, for "Shows" and the preview. The save can pass the usual 16 KiB of a request, so `BodyLimit` gives this one address 64 KiB (L2-093).

A `Version` older than the stored one answers 409 with the name of the last actor and the time, and nothing changes. The editor then shows "{name} changed this collection {2 minutes} ago." with "Reload", and keeps the second admin's values on screen until that admin chooses (L2-341 criterion 5).

Each change appends a `CollectionChange` with the time, the admin's name or "Schedule", and a summary that follows the name, such as "changed the tagline and link". The editor lists the changes newest first under "History". Removing an admin leaves the collections and the names in the history (L2-341 criteria 4 and 7).

`AdminCollectionsController` is declared like `AdminEventsController`: `[ApiController, Authorize, AdminWrites, Route("api/admin/collections")]`. It needs an admin session, `CrossSiteGuard` checks the origin of each write, and every `/api` answer carries `Cache-Control: no-store`. `AdminHost` answers `/api/admin` only on the admin host (L2-341 criterion 1). The team's text is rendered as text everywhere: by Angular interpolation on pages, and by `HtmlEncoder` in the page's HTML head and in emails (L2-341 criterion 3).

`DeliveryLimits` gains a window of 10 signups a minute for each client address, and the confirm paths join its existing window of 20 a minute for unsubscribe links (L2-341 criterion 6). [Subscribe to collection updates](../subscribe-to-collection-updates/README.md) describes those endpoints.

| Endpoint | Purpose |
|---|---|
| `GET api/admin/collections` | The rows of the list |
| `POST api/admin/collections` | Creates a draft from a name |
| `GET api/admin/collections/{id}` | The draft, the live status, counts, history and `Version` |
| `PUT api/admin/collections/{id}` | Saves the draft |
| `GET api/admin/collections/heroes` | The hero library |
| `POST api/admin/collections/heroes` | Checks and stores an uploaded hero |
| `POST api/admin/collections/events/search` | Published, upcoming events with a picture |
| `GET /images/collections/{photo}/{focus}/{size}.jpg` | A hero crop, on the public host |

| Outcome | Result |
|---|---|
| Created or saved | 201 or 200 with the detail and the new `Version` |
| A name that cannot be used | 400 with the reason, which the dialog shows under Name |
| A field breaks a rule, or an unknown field | 400 ProblemDetails that names the field |
| An upload that breaks a rule | 400 with the rule, which the sheet shows |
| A slug that is taken | 409 on create, 400 with `field` set to `slug` on save |
| Another admin saved first | 409 with `actor` and `at`, which the editor puts in words |
| Not signed in | 401 |
| The collection was deleted | 404, and the editor reads "This collection doesn’t exist any more" |

### Layout and accessibility

Every collection screen works at 320 px and at 200 % zoom without sideways scrolling, except inside a carousel's track, and in both themes (L2-343 criterion 1). Targets are at least 44 px and focus is always visible. Results are announced politely and errors as alerts, once each (L2-343 criteria 6 and 7). Each mock state is checked with axe in both themes (L2-343 criterion 8).

### Order of work

The work ships in thin slices behind `Collections:Enabled`, which hides Collections in Oggio Admin while it is off. The public paths need no switch: they answer 404 until a collection is published.

1. The `collections` document, the list, creating a collection and the Details group, with the navigation change.
2. The hero: upload, library, focus and the crops.
3. [Which events belong](../choose-collection-events/README.md), then the sections and the page preview.
4. [Publishing](../publish-a-collection/README.md) and the [family page](../open-a-collection-page/README.md), whose cards open the [event page](../../events/open-an-event-page/README.md).
5. [Carousels from collections](../fill-carousels-from-collections/README.md).
6. [Signup and confirmation](../subscribe-to-collection-updates/README.md), then [updates and stopping](../send-collection-updates/README.md), with the change to PRIVACY.md.

**Proposed design elements** — `AdminCollections`, `CollectionBook`, `StoredCollection`, `CollectionDraft`, `CollectionSection`, `HeroImage`, `CollectionChange`, `CollectionSlugs`, `HeroUpload`, `HeroCrop`, `AdminCollectionsController`, `CollectionsPage`, `NewCollectionDialog`, `CollectionEditor`, `CollectionHero`, `HeroSheet`, `CollectionSections`, `CollectionSectionFields`, `EventFinder`, `CollectionPreview`, `MoreTab`.

| Mock | States |
|---|---|
| Collections | [default](../../../mocks/pages/admin-collections/default.html) · [published](../../../mocks/pages/admin-collections/published.html) · [scheduled](../../../mocks/pages/admin-collections/scheduled.html) · [drafts](../../../mocks/pages/admin-collections/drafts.html) · [no-match](../../../mocks/pages/admin-collections/no-match.html) · [copied](../../../mocks/pages/admin-collections/copied.html) · [loading](../../../mocks/pages/admin-collections/loading.html) · [empty](../../../mocks/pages/admin-collections/empty.html) · [error](../../../mocks/pages/admin-collections/error.html) · [more](../../../mocks/pages/admin-collections/more.html) |
| New collection | [default](../../../mocks/dialogs/admin-new-collection/default.html) · [busy](../../../mocks/dialogs/admin-new-collection/busy.html) · [invalid](../../../mocks/dialogs/admin-new-collection/invalid.html) |
| Collection editor | [default](../../../mocks/pages/admin-collection/default.html) · [sections](../../../mocks/pages/admin-collection/sections.html) · [text-section](../../../mocks/pages/admin-collection/text-section.html) · [featured-ended](../../../mocks/pages/admin-collection/featured-ended.html) · [signup-section](../../../mocks/pages/admin-collection/signup-section.html) · [new](../../../mocks/pages/admin-collection/new.html) · [invalid](../../../mocks/pages/admin-collection/invalid.html) · [stale](../../../mocks/pages/admin-collection/stale.html) · [dinosaurs](../../../mocks/pages/admin-collection/dinosaurs.html) · [rainy](../../../mocks/pages/admin-collection/rainy.html) · [free](../../../mocks/pages/admin-collection/free.html) |
| Hero image | [default](../../../mocks/dialogs/admin-collection-hero/default.html) · [uploaded](../../../mocks/dialogs/admin-collection-hero/uploaded.html) · [busy](../../../mocks/dialogs/admin-collection-hero/busy.html) · [invalid](../../../mocks/dialogs/admin-collection-hero/invalid.html) |
| Messages | [copied](../../../mocks/notifications/admin-collection-notice/copied.html) · [saved](../../../mocks/notifications/admin-collection-notice/saved.html) · [danger](../../../mocks/notifications/admin-collection-notice/danger.html) |

**Design system** — [More tab](../../../design-system/components/more-tab.html) · [Collection row](../../../design-system/components/collection-row.html) · [Collection editor](../../../design-system/components/collection-editor.html) · [Hero picker](../../../design-system/components/hero-picker.html) · [Section list](../../../design-system/components/section-list.html) · [Page preview](../../../design-system/components/page-preview.html)

**Implementation references** — [AdminCarousels.cs](../../../../backend/src/Oggio.Api/Admin/AdminCarousels.cs) · [CarouselDraft.cs](../../../../backend/src/Oggio.Api/Admin/CarouselDraft.cs) · [AdminDocument.cs](../../../../backend/src/Oggio.Infrastructure/AdminDocument.cs) · [PhotoUpload.cs](../../../../backend/src/Oggio.Api/Admin/PhotoUpload.cs) · [AdminEventsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminEventsController.cs) · [AdminHost.cs](../../../../backend/src/Oggio.Api/AdminHost.cs) · [CreationLimiter.cs](../../../../backend/src/Oggio.Api/CreationLimiter.cs) · [shell.ts](../../../../frontend/projects/admin/src/app/shell.ts) · [carousel-editor.ts](../../../../frontend/projects/admin/src/app/carousel-editor.ts) · [carousel-editor-guard.ts](../../../../frontend/projects/admin/src/app/carousel-editor-guard.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-325`](../../../specs/L2.md#l2-325-collections-in-oggio-admin) | `L1-037`, `L1-025` | Oggio Admin shall list collections with their status, filters and search, add Collections to the navigation with a More tab on phones, and create a draft from a name. |
| [`L2-326`](../../../specs/L2.md#l2-326-details-and-address) | `L1-037` | The editor shall hold a collection's name, tagline, introduction and link, keep every published link working as a redirect and never give a used slug to another collection. |
| [`L2-327`](../../../specs/L2.md#l2-327-hero-image) | `L1-037` | Each collection shall have a checked hero image with alt text and an edge kept in view, served from Oggio's own `/images/` path in fixed sizes. |
| [`L2-329`](../../../specs/L2.md#l2-329-page-sections) | `L1-037` | A collection's page shall be built from 1 to 12 ordered sections of four kinds, with a miniature preview beside the editor that follows every edit. |
| [`L2-341`](../../../specs/L2.md#l2-341-collection-security-audit-and-concurrency) | `L1-037`, `L1-021` | Collection endpoints shall require an admin session, validate every write again, render the team's text as text, keep an append-only history, refuse stale writes and limit public request rates. |
| [`L2-343`](../../../specs/L2.md#l2-343-collection-layout-and-accessibility) | `L1-037`, `L1-020` | Collection pages and screens shall work at 320 px and 200 % zoom, by keyboard and screen reader, in both themes, with no axe findings. |
| [`L2-383`](../../../specs/L2.md#l2-383-restaurants-in-a-collection) | `L1-039`, `L1-037` | A collection shall hold up to 50 restaurants beside its events, in order, until an editor removes them, and flag one that is no longer published. |

<details>
<summary>L2-325: Collections in Oggio Admin · Implemented</summary>

Mocks: [all](../../../mocks/pages/admin-collections/default.html), [published](../../../mocks/pages/admin-collections/published.html), [scheduled](../../../mocks/pages/admin-collections/scheduled.html), [drafts](../../../mocks/pages/admin-collections/drafts.html), [no match](../../../mocks/pages/admin-collections/no-match.html), [link copied](../../../mocks/pages/admin-collections/copied.html), [loading](../../../mocks/pages/admin-collections/loading.html), [empty](../../../mocks/pages/admin-collections/empty.html), [failed](../../../mocks/pages/admin-collections/error.html), [More on a phone](../../../mocks/pages/admin-collections/more.html), [New collection](../../../mocks/dialogs/admin-new-collection/default.html), [creating](../../../mocks/dialogs/admin-new-collection/busy.html), [link taken](../../../mocks/dialogs/admin-new-collection/invalid.html).

Building this changes [L2-114](../../../specs/L2.md#l2-114-admin-navigation-and-appearance) criteria 1 and 2: Collections joins the navigation, and phones get a More tab.

**Acceptance Criteria:**
1. Given a signed-in admin, when the navigation renders, then "Collections" sits after "Carousels" and opens `/collections`, and it stays current on a collection's page. From 768 px the sidebar lists Events, Sources, Carousels, Collections, Home page and Admins.
2. Given a screen narrower than 768 px, when the bottom bar renders, then it holds Events, Carousels, Collections, Home page and "More". "More" opens a menu with Sources and Admins, closes with Escape and returns focus to itself. It shows as current on their pages.
3. Given `/collections`, when it renders, then it shows the heading "Collections", the line "Themed sets of events with their own page and email list. Use them to fill carousels on Today." and "New collection".
4. Given the filters, when they render, then "All", "Published", "Scheduled" and "Draft" show their counts, and choosing one lists only those. "Find a collection" narrows the rows by name as it is typed, ignoring case and accents. Given no row matches, then "No collections match." shows.
5. Given each row, when it renders, then it shows the hero, the name, the status ("Published", "Goes live Mon 15 Jun, 07:00" or "Draft"), the tagline, "{n} events · updates itself" or "{n} events · hand-picked", "{n} subscribers" or "Emails off", and "Edited {when} by {name}". Rows are listed most recently edited first.
6. Given "Copy link", when it is activated, then `https://oggio.ca/c/{slug}` is copied and "Link copied · oggio.ca/c/{slug}" is announced. "View page" shows only on a published row and opens the page in a new tab. "Edit", the name and the hero open `/collections/{id}`.
7. Given "New collection", when it is activated, then a dialog asks for a "Name" and says "Its page will be at oggio.ca/c/{slug}. It stays a draft until you publish." The address follows the name as it is typed. "Create and edit" creates a draft and opens its editor. "Cancel" and Escape close it and return focus to "New collection".
8. Given an empty name, when "Create and edit" is activated, then "Enter a name." shows. Given a name whose address is taken, then "oggio.ca/c/{slug} is taken. Choose another name." shows. While the server answers, the button reads "Creating…" and nothing can be sent twice.
9. Given the list is loading, fails or has no collections, when it renders, then it shows placeholder rows, "Couldn’t load collections" with "Try again", or "No collections yet" with "Make a themed set of events with its own page." and "New collection".
10. Given an editor or an owner, when they use Collections, then both can do everything on it. Roles differ only on Admins (L2-118).

</details>

<details>
<summary>L2-326: Details and address · Implemented</summary>

Mocks: [details](../../../mocks/pages/admin-collection/default.html), [a new collection](../../../mocks/pages/admin-collection/new.html), [a changed link](../../../mocks/pages/admin-collection/unsaved.html), [missing details](../../../mocks/pages/admin-collection/invalid.html).

**Acceptance Criteria:**
1. Given the editor (`/collections/{id}`), when it renders, then it shows "Collections" to go back, the name, the status, "{n} events · {n} subscribers · edited {when} by {name}" ("emails off" in place of subscribers when they are off), "Copy link", "View page" ("Preview" until it is published) and "More actions". Three tabs follow: "Page", "Events · {n}" and "Email updates".
2. Given the Page tab, when it renders, then "Details" holds Name (1 to 60 characters after trimming), Tagline ("One line under the name", up to 100), Introduction (up to 600, plain text, a blank line starts a paragraph) and Link (`oggio.ca/c/` and the slug).
3. Given a new collection, when it is created, then its slug is made from the name: lower case, accents removed, every run of other characters replaced by one `-`, no `-` at either end, at most 60 characters. Given the slug is taken, then the name is refused (L2-325 criterion 8). Given the slug would be shorter than 3 characters, then the name is refused with "Use at least 3 letters or numbers."
4. Given the Link field, when it is edited, then only `a-z`, `0-9` and `-` are kept, and the slug is 3 to 60 characters that start and end with a letter or digit. Given another collection has ever used it, then "That link is taken. Choose another." shows.
5. Given a published collection, when its Link field renders, then it says "Changing it keeps the old link working as a redirect." Once the change is published, the old address answers 301 to the new one (L2-333 criterion 3).
6. Given any slug a collection has had since it was first published, when another collection asks for it, then it is refused, even after that collection is deleted.
7. Given a name and a tagline, when "Publish" is activated, then both are required. Given either is missing, then L2-330 criterion 4 applies.

</details>

<details>
<summary>L2-327: Hero image · Implemented</summary>

Mocks: [the hero](../../../mocks/pages/admin-collection/default.html), [Hero image](../../../mocks/dialogs/admin-collection-hero/default.html), [uploaded](../../../mocks/dialogs/admin-collection-hero/uploaded.html), [uploading](../../../mocks/dialogs/admin-collection-hero/busy.html), [too small](../../../mocks/dialogs/admin-collection-hero/invalid.html), [no alt text](../../../mocks/pages/admin-collection/invalid.html).

**Acceptance Criteria:**
1. Given the Page tab, when "Hero image" renders, then it shows the hero at 21:9 with "Replace", "Keep in view" ("Top", "Middle" or "Bottom", one pressed) and "Alt text". The hint reads "Read aloud by screen readers", or "Required before publishing" while it is empty. Given no hero yet, then it shows "No hero image yet" with "Choose" in place of "Replace", and neither "Keep in view" nor "Alt text".
2. Given "Replace", when it is activated, then a "Hero image" sheet opens with "Shown wide at the top of the page and in link previews. At least 2400 × 1000 px; keep faces away from the edges.", "Upload an image" and a library. The library holds the other collections' heroes and the 24 newest described event covers, with the current hero chosen. "Use this image" and "Cancel" close it.
3. Given an upload, when a file is chosen, then it must be one landscape JPEG or PNG at least 2400 × 1000 px, up to 8 MiB and 24 megapixels. The server decodes it, re-encodes it and removes its metadata, as it does event photos (L2-116 criterion 2). "Uploading…" shows while it travels.
4. Given a file that fails, when the server answers, then the sheet says which rule it broke: "This image is 1600 × 900. Choose one at least 2400 × 1000.", "Choose an image that is wider than it is tall.", "Choose a JPEG or PNG." or "This image is over 8 MB." The current hero is kept.
5. Given an image from the library, when it is used, then its alt text is copied into "Alt text" and can be changed. An upload starts with empty alt text.
6. Given alt text, when the collection is published, then it is required: 1 to 140 characters after trimming. It is the `alt` of the hero on the page and in emails, and the `og:image:alt` of link previews (L2-334).
7. Given "Keep in view", when the hero is cropped, then that edge or the middle stays in view on every crop: the page at every width, the list, the preview, link previews and emails.
8. Given a hero, when it is served, then it comes from Oggio's own `/images/` path in fixed widths of 640, 1280 and 2400 px, plus a 1200 × 630 crop for link previews and a 1200 × 600 crop for emails.

</details>

<details>
<summary>L2-329: Page sections · Implemented</summary>

Mocks: [sections](../../../mocks/pages/admin-collection/default.html), [editing and adding sections](../../../mocks/pages/admin-collection/sections.html), [a new collection](../../../mocks/pages/admin-collection/new.html).

**Acceptance Criteria:**
1. Given the Page tab, when "Page sections" renders, then it says "In order, under the hero. Carousels can show this collection, another one, or a query." Each section shows its kind ("Carousel", "Text", "Featured event" or "Email signup"), a summary, a button that opens it, "Move up", "Move down" and "Remove". The first section starts open, and one is open at a time.
2. Given the summary, when it renders, then a carousel reads "{title} · from this collection", "· from {collection}" or "· from a query". A featured event reads its title. A text or signup section reads its heading.
3. Given "Add section", when it is activated, then it offers the four kinds. The new section is added last and opens. A collection has 1 to 12 sections and at most one "Email signup". While it has one, that kind is off and reads "This page already has one". At 12 sections, "A page can have 12 sections." takes the place of "Add section". The only section cannot be removed.
4. Given a carousel section, when it is open, then it holds Title (1 to 40 characters), "Shows" ("This collection’s events", "Collection: {name}" for each other published or scheduled collection, or "Events matching a query") and "Show up to" ("1–30 events", 12 by default). A "Query" field shows under "Shows" for the last choice. It follows L2-328 criteria 2 to 5, and reads "{7} events match today", "No events match today" or "Enter a query to see its events." under it. Publishing needs a query. A collection that is unpublished later stays chosen, as "A collection that isn’t published", until another is chosen.
5. Given a carousel section, when the page is built, then it shows the first "Show up to" events of its source, in the source's order.
6. Given a text section, when it is open, then it holds Heading (1 to 60 characters) and Text (1 to 1,200, plain text, a blank line starts a paragraph).
7. Given a featured event, when it is open, then it holds Event (a published, upcoming event with a picture, found by its title as in L2-328 criterion 6) and "Why we picked it" (1 to 280 characters). Given the event ends or is unpublished, then the section reads "This event has ended. Choose another." in the editor.
8. Given an email signup section, when it is open, then it holds Heading (1 to 60 characters) and Text (1 to 200). While email updates are off, it reads "Email updates are off — turn them on in Email updates".
9. Given a section with nothing to show, when the page is built, then it is left out: an empty carousel, a featured event that has ended, a carousel of a collection that is not published, or a signup while email updates are off.
10. Given a new collection, when it is created, then it has two sections: a carousel "Everything in this collection" of its own events, up to 30, and an email signup "Get updates" with "We’ll email you when new events are added." A draft can be saved while a section still lacks its words or its event. Publishing needs them all (L2-330 criterion 4).
11. Given LG and wider, when the editor renders, then "Page preview" sits beside the form. It stays in view while the form scrolls, on every tab. Below LG it follows the form, before History. It shows the address `oggio.ca/c/{slug}`, the hero with the name and tagline, and each section in miniature, and it follows every edit before it is saved. A carousel reads "{title} · {n}" over the pictures of its first five events, or "No events". A carousel whose query has an error, or no answer yet, shows its title alone. A featured event that has ended, and a signup while email updates are off, are left out, as on the page. A scheduled collection shows the events it will open with.

</details>

<details>
<summary>L2-341: Collection security, audit and concurrency · Implemented</summary>

Mocks: [someone else saved](../../../mocks/pages/admin-collection/stale.html), [history](../../../mocks/pages/admin-collection/default.html).

**Acceptance Criteria:**
1. Given the collection endpoints on the admin host, when they are called, then they require an admin session, check the request's origin on writes and answer `Cache-Control: no-store` (L2-119). The public host serves only a published collection, signup, confirm and unsubscribe.
2. Given a write, when it is received, then the server validates it again: lengths, the slug and its uniqueness, section kinds and limits, the rule and its fields, events that exist and are published with a picture, and collections that exist. An unknown field is refused with 400 ProblemDetails (L2-102).
3. Given text the team wrote, when it is shown on any page or in any email, then it is rendered as text, never as HTML or Markdown (L2-093).
4. Given any change to a collection, when it is made, then an append-only record keeps what changed, the admin or "Schedule", and the time. The editor lists the records newest first under "History".
5. Given a write that carries a version older than the stored one, when it is received, then it is refused with 409 and nothing changes. The editor shows "{name} changed this collection {2 minutes} ago." with "Reload", and keeps the second admin's values on screen until they choose.
6. Given signup, when one client IP sends more than 10 in a minute, then the next gets 429 (L2-092). Given confirm or unsubscribe, when one client IP sends more than 20 in a minute, then the next gets 429 with no body that says whether the token was valid.
7. Given an admin is removed (L2-118), when their collections are listed, then the collections stay and the history keeps their name.

</details>

<details>
<summary>L2-343: Collection layout and accessibility · Implemented</summary>

Mocks: [the page](../../../mocks/pages/collection/default.html), [the editor](../../../mocks/pages/admin-collection/default.html), [More on a phone](../../../mocks/pages/admin-collections/more.html).

**Acceptance Criteria:**
1. Given 320 px or 200% zoom, when any collection page or screen renders, then nothing scrolls sideways except a carousel's own track. Both themes work, except the emails, which stay light.
2. Given the Admin bottom bar, when it renders below 768 px, then each of its five tabs is at least 44 px wide and tall with a label of at least 12 px.
3. Given the editor's tabs, when they are used from the keyboard, then they follow the tabs pattern: arrow keys move between them and Tab enters the panel. A section opens with Enter or Space and says whether it is open.
4. Given "Move up", "Move down" or "Remove" on a section or event, when it is activated, then focus stays on the same button of the moved row, or moves to the next row after a removal, or to "Add section" or "Add an event" when none is left. Each move is announced.
5. Given the collection page, when it renders, then the hero's text sits on a band with a contrast of at least 4.5:1 whatever the picture. Each carousel can be scrolled with its own buttons. Each card is one link whose name gives the title, "{Saturday 13 June}, {11:30 AM}", venue, price and ages.
6. Given a copy, a save, a signup or an error, when it happens, then it is announced once: results politely, errors as alerts.
7. Given every target, when it renders, then it is at least 44 px. Focus is always visible, and "Get updates" scrolls without animation when the device asks for reduced motion.
8. Given every mock state in both themes, when axe runs, then it finds nothing.

</details>

## Diagrams

### System context

The Oggio team curates collections in Oggio Admin. Families see the result on the collection's page, on Today and in their inbox.

![System context](diagrams/c4-context.png)

### Containers

The admin app writes collections through the Oggio API, which keeps them in one versioned admin document and the heroes as photos.

![Containers](diagrams/c4-container.png)

### Components

The editor's parts call one controller. `AdminCollections` repeats every rule on the server before it writes, with `CollectionSections` for the sections.

![Components](diagrams/c4-component.png)

### Class structure

One document holds every collection, its draft, its live version, its history and the slugs it has used.

![Class structure](diagrams/class-structure.png)

### Behaviour — Create a collection

The address comes from the name, and a slug that has ever been published is never handed out again.

![Behaviour — Create a collection](diagrams/sequence-create-a-collection.png)

### Behaviour — Save a collection

The save carries the version the editor loaded. A newer stored version is refused and the admin's values stay on screen.

![Behaviour — Save a collection](diagrams/sequence-save-a-collection.png)

### Behaviour — Replace the hero

The server checks and re-encodes an upload before it becomes a photo. The draft changes only when the admin saves.

![Behaviour — Replace the hero](diagrams/sequence-replace-the-hero.png)
