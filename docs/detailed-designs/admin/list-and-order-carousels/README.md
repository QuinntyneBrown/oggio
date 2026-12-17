# List and order carousels

## Overview

The Carousels page of Oggio Admin lists every carousel in the order families see them under today's picks. An editor or an owner publishes a draft, pauses a live carousel, moves a carousel up or down and deletes one from this page.

A carousel has one of three statuses. A draft is saved and not shown to families. A live carousel is offered to every household that it qualifies for. A paused carousel keeps its definition and is not offered.

A change takes effect on each household's next request for Today. Oggio Admin has no second publishing step and shows nothing about which households see a carousel.

## Description

The [shared picker and sample check](../choose-events/README.md) define how searches and selections reach the preview. Publication stays a separate action.

The admin router gains the route `carousels`, titled "Carousels · Oggio Admin", inside the guarded shell. `Shell` lists "Carousels" between "Events" and "Home page" in the sidebar and in the bottom navigation, which then holds four tabs (L2-114).

`Carousels` is the page component. `CarouselBook` is its state class, modelled on the existing `EventList`: a `resource` over `AdminApi.carousels()`, a `filter` signal and computed rows. The filter values are All, Live, Drafts and Suggested, each with its count. The Suggested filter belongs to the AI design (L2-147).

Each row is an `<li>` in an `<ol>`. It shows the position, the title, the kind, how the carousel is filled, the size and the status. Below LG the kind, fill and status move into one summary line under the title, so every field stays visible from 320 px. `rowIssue(row)` returns at most one flag: "Needs 3 events", "Starts {date}", "Ended {date}" or "{n} to review".

The row menu uses the existing `<details>` actions pattern of the Events page. Its options are Edit, Move up, Move down, Publish or Pause, and Delete. The first row omits Move up and the last row omits Move down. A drag handle offers the same reorder to pointer users; the menu options remain the keyboard path.

`AdminCarouselsController` is a new controller with the attributes `[ApiController, Authorize, AdminWrites, Route("api/admin/carousels")]`. `AdminWrites` applies the origin check of the existing admin controllers. Every response sets `Cache-Control: no-store`.

| Action | Route | Result |
|---|---|---|
| List | `GET` | `CarouselList`: rows in order, counts and `version` |
| Publish | `POST {id}/publish` | 200 list, or 409 when 20 are live |
| Pause | `POST {id}/pause` | 200 list |
| Resume | `POST {id}/resume` | 200 list. Undo of Pause |
| Reorder | `PUT order` | Body: ordered IDs and `version`. 200 list |
| Delete | `DELETE {id}` | 200 list. Keeps the carousel for one minute |
| Restore | `POST {id}/restore` | 200 list, or 410 after one minute |

`AdminCarousels` is the service behind the controller, modelled on `AdminCatalogue`. It loads the `AdminDocument` row with the ID `carousels`, deserialises a `CarouselBook` and saves it back with a new `Version`. The `Version` column is the EF Core concurrency token, so two replicas cannot both apply a write. A write whose `version` differs from the stored one returns 409 with the current list (L2-150 criterion 5). The page then shows the server state and a message with Retry.

Publish checks the limit of 20 live carousels and answers 409 with the detail "20 carousels are live. Pause one first." Delete moves the carousel to `Deleted` with the actor and an expiry one minute ahead. Restore succeeds only for the deleting admin inside that minute.

Each write appends one `CarouselChange` row (L2-150 criterion 4). The history list on the editor page reads those rows.

`PublishCarousel` and `DeleteCarousel` are dialogs built on the shared `Dialog` component. The publish dialog names the carousel, its position and how it is filled. The delete dialog states what goes: "Out in the sunshine and its 5 chosen events come off Today. The events themselves stay."

`Feedback` shows the result messages: "{title} is live. Families see it when at least 3 events qualify for their household.", "{title} is paused." with Undo, "Carousel deleted." with Undo and the reorder announcement "Out in the sunshine, now 4 of 9". After a move, focus stays on the moved row's menu button.

`GET api/admin/carousels` reads one row and has a p95 budget of 300 ms with 30 carousels (L2-151 criterion 5).

**Proposed design elements** — `Carousels`, `CarouselBook`, `PublishCarousel`, `DeleteCarousel`, `AdminCarouselsController`, `AdminCarousels`, `CarouselChange`.

| Mock | States |
|---|---|
| Carousels | [default](../../../mocks/pages/admin-carousels/default.html) · [ai-unavailable](../../../mocks/pages/admin-carousels/ai-unavailable.html) · [drafts](../../../mocks/pages/admin-carousels/drafts.html) · [empty](../../../mocks/pages/admin-carousels/empty.html) · [error](../../../mocks/pages/admin-carousels/error.html) · [live](../../../mocks/pages/admin-carousels/live.html) · [loading](../../../mocks/pages/admin-carousels/loading.html) · [menu-sunshine](../../../mocks/pages/admin-carousels/menu-sunshine.html) · [suggested](../../../mocks/pages/admin-carousels/suggested.html) · [suggesting](../../../mocks/pages/admin-carousels/suggesting.html) |
| Publish | [default](../../../mocks/dialogs/admin-publish-carousel/default.html) · [busy](../../../mocks/dialogs/admin-publish-carousel/busy.html) · [failed](../../../mocks/dialogs/admin-publish-carousel/failed.html) |
| Delete | [default](../../../mocks/dialogs/admin-delete-carousel/default.html) · [busy](../../../mocks/dialogs/admin-delete-carousel/busy.html) · [failed](../../../mocks/dialogs/admin-delete-carousel/failed.html) |
| Feedback | [danger](../../../mocks/notifications/admin-carousel-notice/danger.html) · [deleted](../../../mocks/notifications/admin-carousel-notice/deleted.html) · [dismissed](../../../mocks/notifications/admin-carousel-notice/dismissed.html) · [info](../../../mocks/notifications/admin-carousel-notice/info.html) · [moved](../../../mocks/notifications/admin-carousel-notice/moved.html) · [paused](../../../mocks/notifications/admin-carousel-notice/paused.html) · [saved](../../../mocks/notifications/admin-carousel-notice/saved.html) · [success](../../../mocks/notifications/admin-carousel-notice/success.html) · [warning](../../../mocks/notifications/admin-carousel-notice/warning.html) |

**Implementation references** — [app.routes.ts](../../../../frontend/projects/admin/src/app/app.routes.ts) · [shell.html](../../../../frontend/projects/admin/src/app/shell.html) · [catalogue.ts](../../../../frontend/projects/admin/src/app/catalogue.ts) · [events.ts](../../../../frontend/projects/admin/src/app/events.ts) · [admin-api.ts](../../../../frontend/projects/admin/src/app/admin-api.ts) · [feedback.ts](../../../../frontend/projects/admin/src/app/feedback.ts) · [AdminCatalogue.cs](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs) · [AdminEventsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminEventsController.cs) · [AdminDocument.cs](../../../../backend/src/Oggio.Infrastructure/AdminDocument.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-143`](../../../specs/L2.md#l2-143-admin-carousel-list) | `L1-027` | Oggio Admin shall list carousels in the order families see them, with kind, fill, size, status, flags and filters at every width from 320 px. |
| [`L2-146`](../../../specs/L2.md#l2-146-publish-pause-reorder-and-delete-carousels) | `L1-027` | Oggio Admin shall publish, pause, reorder and delete carousels with a confirmation where the spec names one, a result message and Undo. |

<details>
<summary>L2-143: Admin carousel list · Gap in the spec baseline</summary>

1. Given a signed-in admin, when the navigation renders, then "Carousels" sits between "Events" and "Home page" and opens `/carousels` (L2-114).
2. Given `/carousels`, when it renders, then the heading shows "{n} live · {n} drafts", and the carousels are listed in the order families see them. Each row shows its position, title, kind ("Hand-picked", "Automatic", "Personal" or "From collections"), how it is filled ("5 events", "Rule: Free", "Signal: A person’s interest", "From 2 collections"), its size and its status ("Live", "Draft" or "Paused") at every width from 320 px.
3. Given a hand-picked carousel with fewer than 3 events, when listed, then "Needs 3 events" shows on its row. Every hand-picked row shows the L2-249 sample check. Given a carousel outside its dates, then "Starts {date}" or "Ended {date}" shows. Given AI top-ups wait for a decision (L2-148), then "{n} to review" shows.
4. Given the filters, when they render, then "All", "Live", "Drafts" and "Suggested" show counts, and choosing one lists only those.
5. Given a row or its "Edit" action, when activated, then `/carousels/{id}` opens (L2-144). Given "New carousel", then `/carousels/new` opens.
6. Given the list is loading, fails or is empty, when it renders, then it shows a skeleton of the rows, a retry, or "No carousels yet" with "New carousel" and "Suggest carousels".
7. Given an editor or an owner, when they use Carousels, then both can do everything on it. Roles differ only on Admins (L2-118).

</details>

<details>
<summary>L2-146: Publish, pause, reorder and delete carousels · Gap in the spec baseline</summary>

1. Given a draft, when "Publish" is activated, then a confirmation names the carousel, its position and how it is filled, with "Put it live" and "Families see it when at least 3 events qualify for their household." Cancelling changes nothing. On success the status is "Live" and "{title} is live. Families see it when at least 3 events qualify for their household." shows.
2. Given 20 carousels are live, when another is published, then it is refused with "20 carousels are live. Pause one first."
3. Given a live carousel, when "Pause" is activated, then it leaves Today on each household's next request without a confirmation, its status is "Paused", and "{title} is paused." offers "Undo".
4. Given a live carousel is edited and saved, when the save succeeds, then families see the change on their next request, with no second step.
5. Given the list, when "Move up" or "Move down" is used from a row's actions, or a row is dragged by its handle, then the order changes, the new position is announced ("Out in the sunshine, now 4 of 9"), focus stays on the moved row, and the order is saved at once. The first row has no "Move up" and the last no "Move down".
6. Given "Delete", when activated, then a confirmation says what goes: "Out in the sunshine and its 5 chosen events come off Today. The events themselves stay." On success "Carousel deleted." offers "Undo" to the deleting admin for one minute. A late Undo says it can no longer be restored.
7. Given a publish, pause, reorder or delete fails, when the response arrives, then the list shows the state the server holds and a message offers Retry.
8. Given any of these changes, when another admin has the list open, then their next action shows the current state rather than applying to a stale one (L2-144 criterion 9).

</details>

## Diagrams

### System context

The team orders the carousels. Families see the order on their next visit.

![System context — List and order carousels](diagrams/c4-context.png)

### Containers

Writes exist only on the admin host. The public host reads the same row.

![Containers — List and order carousels](diagrams/c4-container.png)

### Components

The page holds no order of its own. Every action returns the list the server holds.

![Components — List and order carousels](diagrams/c4-component.png)

### Class structure

The stored book holds the ordered carousels. A row is its projection for the list.

![Class structure — List and order carousels](diagrams/class-structure.png)

### Behaviour — Publish a draft

Publish confirms, checks the limit of 20 and records the change.

![Behaviour — Publish a draft — List and order carousels](diagrams/sequence-publish-a-draft.png)

### Behaviour — Move a carousel

A move saves at once and announces the new position. A stale list is refused and replaced.

![Behaviour — Move a carousel — List and order carousels](diagrams/sequence-move-a-carousel.png)

### Behaviour — Delete and undo

Delete keeps the carousel for one minute so the deleting admin can restore it.

![Behaviour — Delete and undo — List and order carousels](diagrams/sequence-delete-and-undo.png)
