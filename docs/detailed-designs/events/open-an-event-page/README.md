# Open an event page

**Status:** Planned in [#536](https://github.com/QuinntyneBrown/oggio/issues/536).

## Overview

Every event has a public page at `/e/{slug}`. Anyone with the link can open it. The page shows what Oggio holds about the event and leaves out the rest. A household also sees why the event fits it. This feature covers the address, the public facts, the page, its share sheet, the calendar file, link previews and the links to the page from every card.

**event ID** — the 64-character ID that discovery, scores and Admin already share, made from the title, start and venue
**short ID** — its first 16 characters, which is all an address carries
**slug** — plain words from the title and venue, a hyphen, then the short ID
**details** — optional facts staff add beside an event ([Edit event details](../../admin/edit-event-details/README.md))
**kept event** — the facts Oggio last held for an event that ended or left its source, kept for 30 days
**fit** — the reason and travel time one household would get for this event

Sending the link by email belongs to [Share an event](../../share/share-an-event/README.md).

## Description

### Address

`EventAddress.Slug` lower-cases the title and venue, removes accents, turns everything else into hyphens, keeps at most 80 characters and appends the short ID. `EventAddress.Id` reads the last 16 hexadecimal characters of whatever follows `/e/`. The words never find an event, so an old or shortened link still opens, and the page then replaces the address with the current slug.

An event's ID comes from its title, start and venue. When one of those changes at the source the event is a new one with a new address. The old one becomes a kept event and reads as finished until its month is up.

### Public facts

`EventPages` is a singleton beside `AreaEvents`. It keeps a dictionary from short ID to event, rebuilt only when the store hands back a different array of upcoming events. A request therefore reads memory and never the database. The same build groups sessions by title and venue for "Other dates". "You may also like" reads the same events through [its own endpoint](../../recommendations/recommend-similar-events/README.md).

`EventDetailsCache` holds every stored detail in memory and asks the database for one revision number at most every 30 seconds. `KeptEvents` does the same for events that ended or left their source.

`GET /api/events/{id}` joins the three with the live score and the cover photos from the Admin catalogue. Null and empty values are left out of the JSON, and the page shows only what arrives. That is the whole of the rule "leave out what Oggio does not hold": no component decides what is missing.

| Field | From |
|---|---|
| `title`, `start`, `end`, `timeZone`, `venue`, `price`, `url`, `category`, `minAge`, `maxAge`, `checkedAt` | The stored event |
| `slug`, `area`, `position` | Computed |
| `photos` | Admin photos with alt text, cover first |
| `score`, `tier`, `sources` | The live score, if any |
| `details` | The detail store, known keys only |
| `status` | `sold-out` or `cancelled` from the details, `sold-out` when registration closed, `past` when ended |
| `otherDates` | Its other sessions, each with its slug |

### Keeping finished events

The discovery job already replaces a source's events on every refresh. `FeedStore` compares the snapshot it is about to replace with the new one and writes each event that is no longer there to `KeptEvents`, with the time it ended or left. The web process never writes this table. A daily pass deletes rows older than 30 days and the details of events that no longer exist anywhere.

### The page

`EventPage` is a lazy route at `e/:slug` outside the household guard. It asks for the facts, then, only when the browser holds a finished household, for the fit. The public call can be cached by anyone. The fit is `private, no-store` and is never merged into the public answer on the server.

The layout comes from four new components in `@oggio/components`: `PhotoGallery`, `FactList`, `StatusBanner` and `ActionBar`. `ShareSheet` reuses the existing sheet. The side panels reuse the card and score components.

A link from a share email carries a signed `from` token. A visitor's page asks `GET /api/event-pages/{slug}/sender` who sent it and shows the first name in a banner above the photo (L2-296). A household does not see the banner, and an address without a valid token shows nothing.

"Add to calendar" is a plain link to `/api/events/{id}/calendar.ics`, so it works before the app has started and can be tested as a file. "Directions" is a link to a map with the venue's coordinates as the destination. Neither sends anything about the visitor.

### Link previews

Apps that unfurl links do not run scripts. `EventDocument` answers `GET /e/{slug}` with the app's own `index.html`, in which the title, description, canonical link and Open Graph tags are replaced with the event's. Every value is HTML-encoded. An unknown event gets the default tags, `noindex` and status 404, and the app then draws "We can’t find that event".

`GET /sitemap.xml` lists every upcoming event from the same dictionary.

### Links to the page

`EventLink` builds `/e/{slug}` from a card's title, venue and ID. Today, Ahead and the carousels already carry the ID. Explore's area file names only scored events, so it gains a short ID for every session when [#519](https://github.com/QuinntyneBrown/oggio/issues/519) rebuilds that page.

A carousel card stays one link, now to the event page. The organiser's listing moves to a small link beside the card, next to Share, so no link sits inside another.

| Endpoint | Purpose | Cache |
|---|---|---|
| `GET /api/events/{id}` | Public facts of one event | `public, max-age=60`, ETag |
| `GET /api/events/{id}/calendar.ics` | One `VEVENT` | `public, max-age=60` |
| `GET /api/events/{id}/fit` | Reason and travel time for this household | `private, no-store` |
| `GET /e/{slug}` | The app with this event's tags | `public, max-age=60` |
| `GET /sitemap.xml` | Every upcoming event's address | `public, max-age=3600` |

| Outcome | Result |
|---|---|
| Upcoming event | 200 |
| Ended or left its source within 30 days | 200 with `status: "past"` |
| Unknown, malformed or older | 404 |
| More than 120 requests a minute from one address | 429 with `Retry-After` |

### Order of work

The address and the public endpoint come first, with no page. The detail store and its Admin page follow, so that the page can be built against real optional data. The page is built bare first, which proves the omit rule, then gains its sections, actions, share sheet and states. Link previews and the household's view follow. Cards link to the page last, when it is complete.

**Mocks** — [Visitor](../../../mocks/pages/event/default.html) · [Nothing added](../../../mocks/pages/event/bare.html) · [Member](../../../mocks/pages/event/member.html) · [Shared with you](../../../mocks/pages/event/shared.html) · [Sold out](../../../mocks/pages/event/sold-out.html) · [Cancelled](../../../mocks/pages/event/cancelled.html) · [Finished](../../../mocks/pages/event/past.html) · [Not found](../../../mocks/pages/event/not-found.html) · [Share sheet](../../../mocks/dialogs/event-share/default.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-293`](../../../specs/L2.md#l2-293-event-address) | `L1-034` | Every event shall have one public address whose ID alone finds it. |
| [`L2-294`](../../../specs/L2.md#l2-294-event-page-content) | `L1-034` | The page shall show what Oggio holds and leave out everything else. |
| [`L2-295`](../../../specs/L2.md#l2-295-event-page-actions) | `L1-034` | The page shall link to the organiser, a calendar file and directions, with the main action in reach on a phone. |
| [`L2-296`](../../../specs/L2.md#l2-296-visitor-and-member-views) | `L1-034` | A visitor shall be invited to get picks, and a household shall see why the event fits. |
| [`L2-297`](../../../specs/L2.md#l2-297-share-sheet) | `L1-034` | The share sheet shall copy the link or hand it to WhatsApp, email or the device. |
| [`L2-298`](../../../specs/L2.md#l2-298-event-states) | `L1-034` | Sold out, cancelled, finished and unknown events shall each say so, and a finished event shall keep its page for 30 days. |
| [`L2-299`](../../../specs/L2.md#l2-299-link-previews-and-search) | `L1-034` | The address shall carry the event's own title, description and image without running a script. |
| [`L2-300`](../../../specs/L2.md#l2-300-links-to-the-event-page) | `L1-034` | Every card shall link to the event page, and to the listing when there is one. |
| [`L2-301`](../../../specs/L2.md#l2-301-event-page-privacy-speed-and-caching) | `L1-034` | The public answer shall hold only public facts, come from memory and be cacheable. |
| [`L2-302`](../../../specs/L2.md#l2-302-event-page-layout-and-accessibility) | `L1-034` | The page shall work from XS to XL, by keyboard and screen reader, in both themes. |

## Diagrams

### System context

Anyone with a link reads the page. The organiser's site, a map and a messaging app are reached only by following a link.

![System context](diagrams/c4-context.png)

### Containers

The API serves the facts and the document from memory. The discovery job is the only writer of kept events.

![Containers](diagrams/c4-container.png)

### Components

One public read and one private read. The page joins them in the browser.

![Components](diagrams/c4-component.png)

### Class structure

The answer is a flat record whose optional parts are simply absent.

![Class structure](diagrams/class-structure.png)

### Behaviour — Open a shared link

A messaging app reads the tags first. The person then opens the page.

![Behaviour — Open a shared link](diagrams/sequence-open-a-shared-link.png)

### Behaviour — Keep a finished event

The job notices that an event has gone and keeps its last facts for a month.

![Behaviour — Keep a finished event](diagrams/sequence-keep-a-finished-event.png)
