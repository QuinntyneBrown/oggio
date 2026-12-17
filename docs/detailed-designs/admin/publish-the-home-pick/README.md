# Publish the home pick

## Overview

Welcome shows the same event to every visitor. Editors and owners choose that event in Oggio Admin. The choice stays live until someone changes it.

The **home pick** is the event on Welcome. A **preview** shows a candidate inside Admin and changes nothing for visitors. An **eligible** event is published and has a cover with alt text. The **original concert** is Charlie Brown Christmas, which is bundled with both apps.

## Description

The [shared picker and sample check](../choose-events/README.md) define how searches and selections reach the preview. Publication stays a separate action.

`HomePage` (`home-page.ts`, `home-page.html`) shows the live event, a search box and the list of events. The heading says "Live now" or "Preview · not live yet". The preview uses the fields that Welcome shows: title, day, date, time, venue, price and cover. A switch changes the crop between desktop (21:9) and phone (4:3).

An ineligible event is disabled in the list and states its reason:

| Condition, in order | Reason |
|---|---|
| No cover | `Needs a cover image` |
| Draft | `Draft — publish it first` |
| Cover without alt text | `Cover needs alt text` |

"Fix in Events" opens its gallery. Choosing another event changes only the preview. "Discard" returns to the live event without a request. After Discard or a successful publication, keyboard focus moves to the live choice, or to the page title if a search hides it.

`Publish` (`publish.ts`) is the one confirmation for both entry points: "Put it live" on Home page and "Put on the home page" in the Events menu. It shows the new photo, names the new event and names the event it replaces. Cancel, Close and Escape change nothing. A failure keeps the dialog open with the reason and the previous pick stays on Welcome.

`AdminCatalogue.Publish` checks eligibility again and stores the event identifier with a saved copy of its details. Source refreshes, the event's end, sign-out and restarts leave the selection in place. A save that conflicts with another editor's change returns 409.

`HomePickController` serves visitors without a session:

| Request | Result |
|---|---|
| `GET /api/home-pick` | Title, date, time, venue, price, image path and alt text of the selected event |
| `GET /api/home-pick`, no selection | 204 |
| `GET /api/home-pick/photo/{id}` | The live cover |
| `GET /api/home-pick/photo/{id}`, any other photo | 404 |

The response carries no uploader, admin account, image identifier list or event identifier. Publishing another event closes public access to the previous cover.

`homePick` (`home-pick.ts`) starts with the bundled concert and replaces it when the response arrives. A 204 or a failure keeps the concert. The request omits cookies.

**Implementation references** — [home-page.ts](../../../../frontend/projects/admin/src/app/home-page.ts) · [home-page.html](../../../../frontend/projects/admin/src/app/home-page.html) · [publish.ts](../../../../frontend/projects/admin/src/app/publish.ts) · [models.ts](../../../../frontend/projects/admin/src/app/models.ts) · [home-pick.ts](../../../../frontend/projects/api/src/lib/home-pick.ts) · [AdminCatalogue.cs](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs) · [HomePickController.cs](../../../../backend/src/Oggio.Api/Controllers/HomePickController.cs)

**Acceptance tests** — [admin-events.spec.ts](../../../../frontend/e2e/specs/admin-events.spec.ts) covers eligibility, previews and the confirmation. [live/admin.spec.ts](../../../../frontend/e2e/live/admin.spec.ts) compares the preview with Welcome through the API and SQLite. [AdminApiTests.cs](../../../../backend/tests/Oggio.Tests/AdminApiTests.cs) covers the public fields and private photos.

**Mocks** — [Live event](../../../mocks/pages/admin-home-page/default.html) · [Preview](../../../mocks/pages/admin-home-page/dino.html) · [Phone preview](../../../mocks/pages/admin-home-page/dino-phone.html) · [Confirm](../../../mocks/dialogs/admin-set-home/default.html) · [Failure](../../../mocks/dialogs/admin-set-home/failed.html) · [Welcome](../../../mocks/pages/welcome/default.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-117`](../../../specs/L2.md#l2-117-publishing-the-home-page-pick) | `L1-025` | Only a published event with a described cover shall go live. The preview shall match Welcome. Discard, cancellation and failure shall keep the previous pick. Public reads shall expose only the selected listing and cover. |
| [`L2-001`](../../../specs/L2.md#l2-001-first-visit-welcome) | `L1-001` | Welcome shall show the selected event and fall back to the original concert. |

1. `/home-page` shows the live event, the event picker (L2-248) and ready count. Preview desktop and phone crops with the same date, time, location and price as Welcome. "Open oggio.ca" opens the family site.
2. Only published events with a described cover may be chosen. Explain ineligibility and link to the event. Changing the preview does not publish it. Discard restores the live pick.
3. Both Events and Home page confirm the replacement photo, title and displaced event before "Put it live". Cancelling changes nothing. Failure offers retry and keeps the previous pick on Welcome. Success identifies the live pick.
4. Persist one selection independent of source refreshes, event expiry, sign-out and restart. Public reads expose only the selected listing and cover. Private images, Google identities and editorial metadata remain restricted. Without a selection, retain the original concert (L2-001).
5. The preview is a card on a tinted panel: the whole width for desktop, and 260 px for a phone. From 992 px the events stand beside it, 5 columns to 7.
6. One search field filters the events and holds "Open picker".
7. "Discard" and "Put it live" are in a bar along the bottom edge while another event is previewed.

## Diagrams

### System context

One decision in Admin changes what every visitor sees.

![System context — Publish the home pick](diagrams/c4-context.png)

### Containers

The two web apps meet only through the API.

![Containers — Publish the home pick](diagrams/c4-container.png)

### Components

Both entry points share `Publish`. The public controller reads the same catalogue.

![Components — Publish the home pick](diagrams/c4-component.png)

### Class structure

`HomePick` lists every field that leaves the private catalogue.

![Class structure — Publish the home pick](diagrams/class-structure.png)

### Behaviour — Preview and publish

Nothing changes for visitors until the API accepts the confirmation.

![Behaviour — Preview and publish](diagrams/sequence-preview-and-publish.png)

### Behaviour — Show the pick on Welcome

Welcome always has an event to show.

![Behaviour — Show the pick on Welcome](diagrams/sequence-show-the-pick-on-welcome.png)
