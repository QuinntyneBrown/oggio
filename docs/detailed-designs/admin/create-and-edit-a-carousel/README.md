# Create and edit a carousel

## Overview

The carousel editor is the Oggio Admin page where an editor or an owner creates a carousel and changes it. The admin chooses the kind once, at creation: Hand-picked, Automatic or Personal. The kind cannot change after the first save.

Every carousel has a title, an optional note, a size and optional dates. A hand-picked carousel also has an ordered list of up to 30 events, chosen in the Add events sheet. An automatic carousel has one rule. A personal carousel has one signal and a title template with placeholders.

A preview headed "As families see it" shows the carousel at its chosen size with real cards. The page protects work in three ways: validation before any save, a confirmation before leaving with unsaved changes, and a refusal to overwrite a newer copy saved by another admin.

## Description

The [shared picker and sample check](../choose-events/README.md) define how searches and selections reach the preview. Publication stays a separate action.

The admin router gains `carousels/new` and `carousels/:id`, both loading `CarouselEditor`. A `canDeactivate` guard, `keepChanges`, opens the discard confirmation when the form is dirty (L2-144 criterion 8).

`CarouselEditor` holds a `CarouselDraft` in signals and compares it with the loaded copy to derive `dirty`. It composes five parts.

| Part | Role |
|---|---|
| `KindPicker` | A radio card for each kind with a one-line explanation. Shown on `/carousels/new` only. A saved carousel names its kind and what it means under the heading |
| Common fields | Title with a 40-character counter, Note with an 80-character counter, Size, Show from and Show until |
| `RulePicker` or `SignalPicker` | A select with the plain-language meaning under it. The signal picker lists the allowed placeholders |
| `EventPicks` | The ordered events of a hand-picked carousel with Move up, Move down and Remove |
| `CarouselPreview` | The `EventCarousel` in its static form, with a line that says what it covers |

`validateCarousel(draft)` returns one message per field. The rules are: the trimmed title holds 1 to 40 characters; the note holds at most 80; Show until is not before Show from; a personal title contains every placeholder its signal requires; no unknown placeholder appears. On a failed check nothing is sent, each field shows its message, an error summary links to the first field and receives focus (L2-088).

`EventPicker` is a sheet built on `Dialog`; below MD it renders as a bottom sheet (L2-082). It lists upcoming published events, soonest first, from `GET api/admin/carousels/events?q=`. A search field filters by event, venue and organiser. An event already in the carousel shows "Added" and a disabled checkbox. The action reads "Use these events". Ticking past the limit of 30 is refused with "A carousel holds up to 30 events." A successful add closes the sheet, appends the events in the order ticked, marks the form dirty and moves focus to the first added event. Escape or Cancel adds nothing and returns focus to "Add events" (L2-087).

`CarouselPreview` posts the unsaved draft to `POST api/admin/carousels/preview` with a debounce of 400 ms. A hand-picked preview shows every chosen event. An automatic preview shows the events that match over the next 7 days and their number. A personal preview uses `CarouselPreviewFamily.Sample` and carries the label "Sample family". When nothing matches, the preview says so.

`AdminCarouselsController` adds four actions.

| Action | Route | Result |
|---|---|---|
| Read | `GET {id}` | `CarouselDetail` with events, waiting top-ups, history and `version`; 404 when gone |
| Create | `POST` | 201 with the new ID and slug |
| Update | `PUT {id}` | 200 detail, 400 on invalid input, 409 on a stale `version` |
| Pickable events | `GET events?q=` | Upcoming published events with photo, title, day, venue and score |

`CarouselValidator` repeats every client rule on the server and adds three: kind, rule and signal come from the fixed enumerations; every event ID exists and is published; the request body binds with unknown members disallowed, so an unexpected field returns 400 ProblemDetails (L2-102).

`Slugs.Make(title, taken)` creates the slug on the first save: lower case, `a-z`, `0-9` and `-` only, with a numeric suffix when taken. A later title change keeps the slug (L2-150 criterion 3).

Each stored carousel carries an integer `Version`. `PUT` sends the version the editor loaded. A mismatch returns 409 with the name of the last actor and the time. The editor then shows "Tom Okafor changed this carousel 2 minutes ago." with Reload and keeps the second admin's values on screen until that admin chooses (L2-144 criterion 9).

A save of a live carousel changes what families receive on their next request (L2-146 criterion 4). Each create and update appends a `CarouselChange` with a field-level summary, for example "Title, 2 events added". History reads it as a sentence: "Priya Shah changed the title and added 2 events". The History section lists the changes newest first. Removing an admin (L2-118) leaves both the carousels and the names in the history.

Titles, notes and reasons render through Angular interpolation as text on every screen (L2-093).

**Proposed design elements** — `CarouselEditor`, `CarouselDraft`, `KindPicker`, `EventPicks`, `EventPicker`, `CarouselPreview`, `validateCarousel`, `keepChanges`, `CarouselValidator`, `Slugs`.

| Mock | States |
|---|---|
| Carousel editor | [default](../../../mocks/pages/admin-carousel/default.html) · [automatic](../../../mocks/pages/admin-carousel/automatic.html) · [error](../../../mocks/pages/admin-carousel/error.html) · [faith](../../../mocks/pages/admin-carousel/faith.html) · [invalid](../../../mocks/pages/admin-carousel/invalid.html) · [loading](../../../mocks/pages/admin-carousel/loading.html) · [missing](../../../mocks/pages/admin-carousel/missing.html) · [new](../../../mocks/pages/admin-carousel/new.html) · [personal](../../../mocks/pages/admin-carousel/personal.html) · [stale](../../../mocks/pages/admin-carousel/stale.html) · [suggested](../../../mocks/pages/admin-carousel/suggested.html) · [thin](../../../mocks/pages/admin-carousel/thin.html) · [unsaved](../../../mocks/pages/admin-carousel/unsaved.html) |
| Add events | [default](../../../mocks/dialogs/admin-carousel-events/default.html) · [ai-failed](../../../mocks/dialogs/admin-carousel-events/ai-failed.html) · [busy](../../../mocks/dialogs/admin-carousel-events/busy.html) · [failed](../../../mocks/dialogs/admin-carousel-events/failed.html) · [no-results](../../../mocks/dialogs/admin-carousel-events/no-results.html) · [selected](../../../mocks/dialogs/admin-carousel-events/selected.html) · [suggesting](../../../mocks/dialogs/admin-carousel-events/suggesting.html) |

**Implementation references** — [app.routes.ts](../../../../frontend/projects/admin/src/app/app.routes.ts) · [admin-api.ts](../../../../frontend/projects/admin/src/app/admin-api.ts) · [images.ts](../../../../frontend/projects/admin/src/app/images.ts) · [load-state.ts](../../../../frontend/projects/admin/src/app/load-state.ts) · [AdminCatalogue.cs](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs) · [AdminEventsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminEventsController.cs) · [AdminHost.cs](../../../../backend/src/Oggio.Api/AdminHost.cs) · [AdminDocument.cs](../../../../backend/src/Oggio.Infrastructure/AdminDocument.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-144`](../../../specs/L2.md#l2-144-create-and-edit-a-carousel) | `L1-027` | Oggio Admin shall create and edit a carousel of one kind with validation, a preview, a guard on unsaved changes and a refusal to overwrite a newer copy. |
| [`L2-145`](../../../specs/L2.md#l2-145-choose-events-for-a-hand-picked-carousel) | `L1-027` | Oggio Admin shall let an admin choose up to 30 published upcoming events for a hand-picked carousel in a searchable sheet. |
| [`L2-150`](../../../specs/L2.md#l2-150-carousel-security-audit-and-concurrency) | `L1-027` | The carousel endpoints shall require an admin session, validate every write again, keep an append-only history, refuse stale versions and limit request rates. |

<details>
<summary>L2-144: Create and edit a carousel · Gap in the spec baseline</summary>

1. Given `/carousels/new`, when it renders, then the admin chooses one kind from "Hand-picked", "Automatic", "Personal" and, while Collections is on, "From collections" (L2-331), each with a one-line explanation. After the first save the kind cannot be changed.
2. Given the form, when it renders, then it holds: Title (required, 1 to 40 characters after trimming); Note (optional, up to 80 characters); Size ("Standard" or "Wide"); "Show from" and "Show until" (optional dates, until not before from); and the part for its kind.
3. Given an automatic carousel, when edited, then one rule is chosen from the list of L2-141 and its plain-language meaning shows under the choice.
4. Given a personal carousel, when edited, then one signal is chosen from the list of L2-142, the placeholders it allows are listed, the title must contain every placeholder the signal requires (`{saved}` for "Something you saved"; for "A night out" the note must contain `{when}`), and an unknown placeholder is an error.
5. Given a hand-picked carousel, when edited, then its events are listed in order with photo, title, day, venue and Oggio score, each with "Move up", "Move down" and "Remove", and "Add events" opens L2-145. It holds at most 30 events. Past events drop off the list by themselves.
6. Given any carousel, when the form renders, then "As families see it" shows the carousel at its chosen size with real cards and says what it covers. A hand-picked preview shows every chosen event alongside the separate L2-249 check. An automatic preview shows the events that match over the next 7 days and their number. A personal preview is labelled "Sample family" and uses a fixed made-up household (L2-142) that has a made-up saved event and a made-up sitter date, so those two signals can be previewed without any real record; when nothing matches it, the preview says so.
7. Given a missing title, a title that is too long, dates out of order or a missing placeholder, when "Save draft", "Save changes" or "Publish" is activated, then nothing is saved, each field shows its error, a summary links to the first, and focus moves to the summary (L2-088).
8. Given unsaved changes, when the admin tries to leave the page, then a confirmation asks whether to discard them. A failed save keeps every value and offers Retry.
9. Given two admins edit the same carousel, when the second saves an out-of-date copy, then nothing is overwritten: "Tom Okafor changed this carousel 2 minutes ago." shows with "Reload" and the second admin's values stay on screen until they choose.
10. Given a hand-picked carousel with fewer than 3 events, when it is shown, then "Families see a carousel from 3 events. Add {n} more." appears and Publish stays available, because events may be added for other days.
11. Given the page is loading, fails to load or the carousel no longer exists, when it renders, then it shows a skeleton of the same layout, a retry, or a link back to Carousels.
12. Given LG and wider, when the page renders, then the preview sits beside the form. Below LG it follows the form, and the actions are full width below SM.

</details>

<details>
<summary>L2-145: Choose events for a hand-picked carousel · Gap in the spec baseline</summary>

1. Given "Add events", when it opens, then the shared L2-248 sheet lists upcoming published events with photo, title, day, venue and score, soonest first, with a search over event, venue and organiser. Below MD it is a bottom sheet (L2-082).
2. Given the list, when it renders, then events already in the carousel are marked "Added" and cannot be chosen again, and drafts are absent.
3. Given events are ticked, when the action renders, then it reads "Use these events" with a selection count and is disabled at none. Ticking past the limit of 30 is refused with "A carousel holds up to 30 events."
4. Given the action is activated, when it succeeds, then the sheet closes, the events join the end of the list in the order ticked, focus goes to the first added event, and the change is unsaved until the admin saves the carousel.
5. Given a search with no match, when it renders, then "No events match “{term}”" shows with "Clear search".
6. Given the list fails to load, when it renders, then the sheet stays open with a retry, and the events ticked so far stay ticked.
7. Given Escape or Cancel, when used, then nothing is added and focus returns to "Add events" (L2-087).

</details>

<details>
<summary>L2-150: Carousel security, audit and concurrency · Gap in the spec baseline</summary>

1. Given the carousel endpoints on the admin host, when called, then they require an admin session, check request origin on writes, and return `Cache-Control: no-store` (L2-119). The public host exposes no write endpoint for carousels.
2. Given a create or update, when received, then the server validates it again: kind, rule and signal come from the fixed lists, lengths and dates follow L2-144, every event ID exists and is published, and unknown fields are refused with 400 ProblemDetails (L2-102).
3. Given a title, note or reason, when shown on any screen, then it is rendered as text (L2-093). A slug is made by the server from the title, is unique, uses only `a-z`, `0-9` and `-`, and does not change when the title does.
4. Given any change to a carousel, when it is made, then an append-only record keeps the carousel, what changed, the admin or "AI top-up", and the time. The carousel's page lists them newest first under "History".
5. Given a write, when it carries a version older than the stored one, then it is refused with 409 and nothing changes (L2-144 criterion 9).
6. Given "Suggest carousels" or a suggestion request in "Add events", when one admin makes more than 5 a minute, then the extra calls are refused with the rate-limit response of L2-092.
7. Given an admin is removed (L2-118), when their carousels are listed, then the carousels stay and the history keeps their name.
8. Given the family endpoints, when called more than 120 times a minute for one household, then L2-092 applies.

</details>

## Diagrams

### System context

An admin defines a carousel. Families receive it once it is live.

![System context — Create and edit a carousel](diagrams/c4-context.png)

### Containers

The editor reads and writes through the admin endpoints. The preview is a separate request.

![Containers — Create and edit a carousel](diagrams/c4-container.png)

### Components

The editor validates before it sends. The server validates again and owns slugs, versions and history.

![Components — Create and edit a carousel](diagrams/c4-component.png)

### Class structure

The draft is the request body. The detail adds what only the server knows.

![Class structure — Create and edit a carousel](diagrams/class-structure.png)

### Behaviour — Save a carousel

Client validation stops an invalid draft. The server validates again, then saves one new version.

![Behaviour — Save a carousel — Create and edit a carousel](diagrams/sequence-save-a-carousel.png)

### Behaviour — Add events to a hand-picked carousel

The sheet marks events already chosen and enforces the limit of 30 before it returns.

![Behaviour — Add events to a hand-picked carousel — Create and edit a carousel](diagrams/sequence-add-events.png)

### Behaviour — Leave with unsaved changes

The guard asks before a dirty draft is discarded.

![Behaviour — Leave with unsaved changes — Create and edit a carousel](diagrams/sequence-leave-with-unsaved-changes.png)
