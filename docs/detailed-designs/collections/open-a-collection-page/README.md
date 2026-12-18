# Open a collection page

**Status:** Partial. The page, its states, sharing, the public answer, link previews, redirects, the sitemap, the hero’s crops and the signup box are built. A card gets a 640 px copy of its event’s photo, and the share sheet loads its picture when it opens. Largest Contentful Paint on a simulated phone is still over L2-099. Considered complete on 17 December 2026, when [#555](https://github.com/QuinntyneBrown/oggio/issues/555) was closed.

## Overview

Every published collection has a public page at `https://oggio.ca/c/{slug}`. Anyone can open it from a shared link, a search result or an email, with no account and no household. It shows the hero, the team's introduction and the sections the team arranged, and it offers Share and, while email updates are on, a signup box. This feature covers the page, its states, old links, the team's preview, sharing, link previews, the sitemap and the page's speed.

**collection page** — public page of one published collection, the same for everyone who opens it
**collection view** — answer of the public API that holds everything the page draws, filled from public event facts only
**link preview** — card that a messaging app or social site draws from a page's `og:` and `twitter:` tags
**old slug** — slug a collection had before, which answers with a redirect to the current one

The signup box is designed in [Subscribe to collection updates](../subscribe-to-collection-updates/README.md). The sections are arranged as [Manage collections](../manage-collections/README.md) describes, and their events are worked out as [Choose collection events](../choose-collection-events/README.md) describes.

## Description

### Two answers for one address

A request for `/c/{slug}` reaches the API before the Angular app's fallback, as `/e/{slug}` does for an event's page. `CollectionsController` answers it with the app's `index.html`, so link previews and search engines read the collection's own tags without running any script. The family app then reads `GET /api/collections/{slug}` and draws the page.

A collection's tags go into the same document an event's page gets. `AppShell` reads `index.html` from the web root once, swaps the site's link-preview tags in its head for the page's own and leaves everything else as the build wrote it (L2-299). `EventDocument` and `CollectionsController` share it, so both pages write their tags the same way. Every value is attribute-encoded, because the team's text is shown as text and never as HTML (L2-341 criterion 3). For a published collection the head holds (L2-334 criterion 4):

- `<title>{name} · Oggio</title>` and a description that is the tagline
- `og:title`, `og:description`, `og:url`, `og:type` `website`, `og:image` and `og:image:alt`
- `twitter:card` `summary_large_image`
- a canonical link to `https://oggio.ca/c/{slug}` under the current slug

`og:image` is the absolute `https://oggio.ca/images/collections/{photo}/{focus}/og.jpg`, the 1200 × 630 crop that [Manage collections](../manage-collections/README.md) serves, and `og:image:alt` is the hero's alt text.

| Request | Answer |
|---|---|
| A published collection | 200, the shell with its tags, an `ETag` and `Cache-Control: public, max-age=60` |
| An old slug | 301 to `/c/{current}` with the query string kept, and `Cache-Control: public, max-age=60` |
| A draft, a collection before its time, an unpublished or deleted collection, or an unknown slug | 404, the shell with `<meta name="robots" content="noindex">`, as an unknown event's page has, and `Cache-Control: no-cache`, so a collection published a moment later shows at once |

A 301 is cached for 60 seconds only, so a collection that returns to a slug it had before never leaves a browser in a loop (L2-333 criterion 3). The admin host serves only Oggio Admin, so neither `/c/{slug}` nor `/api/collections` answers there.

### The public API

`GET /api/collections/{slug}` answers with a `CollectionView`. It is the same for everyone, carries an `ETag` and `Cache-Control: public, max-age=60`, which replaces the API's usual `no-store`, and holds nothing about a household (L2-342 criterion 1). `If-None-Match` with the current tag answers 304. An old slug answers 301 to `/api/collections/{current}` and anything else 404, as the shell does.

`CollectionPages` builds the view from the live version, never the draft. It reads the events from `CollectionEvents`, whichever way they are chosen, and those of each carousel's query. It keeps each view in memory for 60 seconds, under the collections document's `Version`, which every request checks. A publish, unpublish or delete changes the `Version`, so it shows within 1 minute, the longest a public answer is cached. A change in the catalogue shows within 2 minutes, inside the 5 that L2-342 criterion 3 allows.

`CollectionView` holds:

- `Name`, `Tagline`, `Intro` as paragraphs, `Slug`, `Count` and `UpdatedOn`, the date of the last publish in Toronto time
- `Hero`: the addresses of the 640, 1280 and 2400 px widths, the alt text and the focus
- `Sections`, in the team's order, each one of four kinds:
  - **carousel**: title, count and cards
  - **text**: heading and paragraphs
  - **featured**: one card and "Why we picked it"
  - **signup**: heading, text, the collection's name and how often it sends
- `Share`: the 1200 × 630 crop, the tagline and the count for the share sheet

`Count` is the number of the collection's own events that qualify now (L2-332 criterion 9). A card holds the event's picture and its alt text, title, start, venue, price and ages, the address of its page and the organiser's listing when there is one. Prices read "Free", "$10" or "Check price", and ages "All ages", "Ages 6+" or "Ages 4–10".

The view uses public event facts only: no drive time, no household check and no personalisation (L2-332 criterion 10). A section with nothing to show is left out: an empty carousel, a featured event that has ended, a carousel of a collection that is not published, or a signup while email updates are off or cannot go out (L2-329 criterion 9).

Each card and "See the event" link to the event's own page, `https://oggio.ca/e/{slug}`, which `EventAddress.Slug` builds from the title, venue and ID (L2-293). A card is one link, and the organiser's listing has its own link beside it, as on every card (L2-300, L2-332 criterion 7).

### The page in the family app

The route `c/:slug` loads `CollectionRoute`. Its guard, `knowHousehold`, calls `FAMILY.restore()`, which only reads `GET /api/household`, and always lets the page open, so it needs no account, no household and no cookie (L2-332 criterion 1). The route sets the document title to "{name} · Oggio" once the view arrives. When the view's slug differs from the address, the route replaces the address with the current slug and keeps the query string.

The header depends only on the household (L2-332 criterion 2). A browser without a finished household gets the wordmark, which opens oggio.ca, and "Get your picks", which opens Welcome. A household that has finished setup (L2-011) gets "Today" to go back and the wordmark. Nothing else on the page differs.

The page itself is `og-collection-page` in `@oggio/components`, so the family app and the team's preview draw the same thing from the same view.

- **Hero** (`og-collection-hero`): the picture spans the width, cropped on the focus, with "Collection · {n} events", the name as the page's only `h1` and the tagline on a dark band. The band keeps the text at 4.5:1 or more whatever the picture (L2-332 criterion 3, L2-343 criterion 5): 75% ink under cream text in both themes. The picture uses `srcset` with the three widths and `fetchpriority="high"`.
- **Introduction**: the paragraphs, then "Share" and "Get updates". "Get updates" shows only while the view has a signup section. It scrolls the signup box into view, without animation when the device asks for reduced motion, and moves focus to its email field (L2-332 criterion 4, L2-343 criterion 7).
- **Carousel** (`og-collection-carousel`): its title, its count and cards with the picture, "{Sat 13 Jun} · {11:30 AM}", the title and "{venue} · {price} · {ages}". Each card is one link named "{title}, {Saturday 13 June}, {11:30 AM}, {venue}, {price}, {ages}". The carousel scrolls with its own buttons (L2-332 criterion 5, L2-343 criterion 5).
- **Featured event** (`og-featured-pick`): the picture, "Our pick", the title, "Why we picked it", "{Sat 13 Jun} · {3:30 PM}", the venue and "See the event" (L2-332 criterion 6).
- **Text**: the heading and its paragraphs, as text.
- **Footer**: `oggio.ca/c/{slug}` and "Chosen by the Oggio team. Updated {13 June}." (L2-332 criterion 8).

Pictures below the hero load as they come into view, and every picture has its width and height, so nothing moves as they arrive (L2-342 criterion 4).

### States

| State | What shows |
|---|---|
| Loading inside the app | Placeholders of the hero and two carousels (L2-333 criterion 4) |
| Failed | "Couldn’t load this collection" with "Try again" (L2-333 criterion 4) |
| 404 | "This collection isn’t available" and "It may not be published yet, or it’s been retired. Have a look at what’s on near you instead." with "See what’s on", which opens Explore, or "Back to today" for a household that has finished setup (L2-333 criteria 1 and 2) |
| Nothing to show | The hero and introduction, then "Nothing’s coming up in {name} right now." and "New dates are added as they’re announced." The signup box stays while email updates are on (L2-333 criterion 5) |

### The team's preview

"Preview" in the collection editor opens `/collections/{id}/preview` in Oggio Admin, on the admin host with the admin's session. `CollectionDraft` reads `GET api/admin/collections/{id}/page`, which `CollectionPages.Preview` builds from the saved draft as families would see it. The answer has the shape of the public one, so `collectionContent` in `@oggio/api` puts both into the page's words. A carousel of a scheduled collection shows the events that collection will open with, as in the editor. It draws `og-collection-page` under the banner "Preview · not published · only Oggio admins can see this" with "Back to the editor" (L2-333 criterion 6). The route stands outside Admin's shell, so none of its navigation shows. `site` on `og-collection-page` sends the page's links to `https://oggio.ca`. Its pictures come from the admin API, as everywhere in Oggio Admin, because the admin host serves no `/images/`.

The answer keeps the API's `Cache-Control: no-store`, and the admin host already adds `X-Robots-Tag: noindex` to every answer. The admin API answers only on the admin host, so a preview is never served on the public host (L2-333 criterion 7).

### Sharing

"Share" opens `og-share-sheet`, the `ShareSheet` component the event page uses (L2-297), with the heading "Share this collection" (L2-334 criteria 1 to 3). The page passes its address as `url`, the name as `title`, "{tagline} · {n} events" as `line`, "{name} — {tagline}" as `text` and the 1200 × 630 crop as `photo`. It passes no `emailHref`, so "Email" is always a `mailto:` link. The rest is the sheet's own:

- **Copy** puts the full `https` address on the clipboard. The button reads "Copied" and the sheet closes, and the page shows the "Link copied" toast once, as the event page does. When the clipboard is blocked, the sheet stays open, the link is selected and "Press Ctrl+C or ⌘C to copy" shows under it.
- **WhatsApp** opens `https://wa.me/?text=` in a new tab, and **Email** opens `mailto:` with the name as its subject. Both carry the text and the address.
- **More** calls `navigator.share` and shows only on a device that has it. Oggio sends nothing.

### The sitemap

`GET /sitemap.xml` is the sitemap `EventLinksController` already serves for event pages (L2-299). `EventDocument.Sitemap` gains every published collection, with `lastmod` the date of its last publish, ahead of the events so that the limit of 50,000 addresses never drops one. A collection that is not available is absent (L2-334 criterion 5). The sitemap keeps its `Cache-Control: public, max-age=3600`, so a collection joins it within an hour of being published.

### Speed

| Requirement | How it is met | Checked by |
|---|---|---|
| Server-side p95 of at most 300 ms over 200 calls (L2-342 criterion 2) | The cached view; one read of the collections document | A test in the API timing suite, seeded with 50 feeds of 500 listings and a collection of 12 sections and 200 events |
| LCP at most 2.5 s, CLS at most 0.1, TBT at most 200 ms (L2-342 criterion 4) | The route is loaded lazily; the hero is sized for the screen; pictures below it load lazily with fixed sizes | The mobile web vitals run, with the collection page added |
| The editor's preview follows a change within 100 ms (L2-342 criterion 5) | The preview is computed in the browser from the editor's signals | An Admin end-to-end check with 12 sections and 200 events |

| Endpoint | Purpose |
|---|---|
| `GET /c/{slug}` | The app's shell with the collection's tags, a redirect or a 404 |
| `GET /api/collections/{slug}` | The collection view, cacheable for 60 seconds |
| `GET api/admin/collections/{id}/page` | The saved draft as a view, for the team's preview |
| `GET /sitemap.xml` | Every published collection, then every upcoming event |

**Design elements** — `AppShell`, `CollectionsController`, `CollectionPages`, `CollectionView`, `CollectionRoute`, `knowHousehold`, `CollectionDraft`, `collectionContent` and, in `@oggio/components`, `og-collection-page`, `og-collection-hero`, `og-collection-carousel` and `og-featured-pick`. `og-share-sheet`, `EventDocument`, `EventLinksController` and `EventAddress` already exist for the event page.

| Mock | States |
|---|---|
| Collection | [a visitor](../../../mocks/pages/collection/default.html) · [a family](../../../mocks/pages/collection/member.html) · [emails off](../../../mocks/pages/collection/emails-off.html) · [not available](../../../mocks/pages/collection/unavailable.html) · [not available to a family](../../../mocks/pages/collection/unavailable-member.html) · [preview](../../../mocks/pages/collection/preview.html) · [loading](../../../mocks/pages/collection/loading.html) · [nothing coming up](../../../mocks/pages/collection/empty.html) · [failed](../../../mocks/pages/collection/error.html) |
| Collections | [default](../../../mocks/pages/collections-page/default.html) · [member](../../../mocks/pages/collections-page/member.html) · [loading](../../../mocks/pages/collections-page/loading.html) · [empty](../../../mocks/pages/collections-page/empty.html) · [error](../../../mocks/pages/collections-page/error.html) |
| Share this collection | [default](../../../mocks/dialogs/collection-share/default.html) · [copied](../../../mocks/dialogs/collection-share/copied.html) · [clipboard blocked](../../../mocks/dialogs/collection-share/blocked.html) |

**Design system** — [Collection page](../../../design-system/components/collection-page.html) · [Collection hero](../../../design-system/components/collection-hero.html) · [Collection carousel](../../../design-system/components/collection-carousel.html) · [Featured pick](../../../design-system/components/featured-pick.html) · [Share sheet](../../../design-system/components/share-sheet.html)

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [AdminHost.cs](../../../../backend/src/Oggio.Api/AdminHost.cs) · [EventDocument.cs](../../../../backend/src/Oggio.Api/EventDocument.cs) · [EventLinksController.cs](../../../../backend/src/Oggio.Api/Controllers/EventLinksController.cs) · [EventAddress.cs](../../../../backend/src/Oggio.Domain/EventAddress.cs) · [share-sheet.ts](../../../../frontend/projects/components/src/lib/share-sheet/share-sheet.ts) · [event.html](../../../../frontend/projects/oggio/src/app/event/event.html) · [index.html](../../../../frontend/projects/oggio/src/index.html) · [app.routes.ts](../../../../frontend/projects/oggio/src/app/app.routes.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [Measure API response times](../../performance/measure-api-response-times/README.md) · [Measure mobile web vitals](../../performance/measure-mobile-web-vitals/README.md)

### The landing page (L2-384)

A public page at `/collections` lists the published collections. It reads the same revision-checked store as the collection page, so a publish shows within a minute, and it sends only each collection's name, tagline, hero, counts and link: a draft or scheduled collection is never sent, not hidden. The featured collection leads and the rest follow by when they were last updated, until Admin can choose the order. The [mocks](../../../mocks/pages/collections-page/default.html) cover default, signed-in, loading, empty and error. `GET /api/collections` is built: a `ListCollections` query reads the published collections from the store, and the controller adds the count of restaurants that are still published. The answer is public and kept for a minute. The page, followers and the featured choice are not built yet.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-332`](../../../specs/L2.md#l2-332-the-collection-page) | `L1-037` | A published collection shall have a public page at `oggio.ca/c/{slug}`, built from public event facts only and the same for everyone. |
| [`L2-333`](../../../specs/L2.md#l2-333-page-states-and-old-links) | `L1-037` | An unavailable collection shall answer 404 and an old slug 301, and the page shall have loading, empty, failed and admin preview states. |
| [`L2-334`](../../../specs/L2.md#l2-334-share-and-link-previews) | `L1-037` | The page shall be shared by link, WhatsApp, email or the device's share sheet, and its HTML shall carry link preview tags and appear in the sitemap. |
| [`L2-342`](../../../specs/L2.md#l2-342-collection-performance-and-caching) | `L1-037`, `L1-022` | The public collection endpoint shall be cacheable, answer within 300 ms at the 95th percentile and show changes within the stated times. |
| [`L2-384`](../../../specs/L2.md#l2-384-collections-landing-page) | `L1-037` | oggio.ca/collections shall list every published collection, the featured one leading, with its events, places to eat and followers, and never a draft or scheduled one. |

<details>
<summary>L2-332: The collection page · Implemented</summary>

Mocks: [a visitor](../../../mocks/pages/collection/default.html), [a family that uses Oggio](../../../mocks/pages/collection/member.html), [email updates off](../../../mocks/pages/collection/emails-off.html).

**Acceptance Criteria:**
1. Given `https://oggio.ca/c/{slug}` of a published collection, when anyone opens it, then the page shows, with no account, no household and no cookie needed.
2. Given a browser without a finished household, when the page renders, then the header shows the wordmark, which opens oggio.ca, and "Get your picks", which opens Welcome. Given a household that has finished setup (L2-011), then it shows "Today" to go back and the wordmark. Nothing else on the page differs.
3. Given the hero, when it renders, then it spans the width with "Collection · {n} events", the name as the page's only `h1`, and the tagline on a dark band. The image uses the hero's alt text and focus.
4. Given the introduction, when it renders, then "Share" and "Get updates" follow it. "Get updates" shows only while the page has a signup box (L2-335). It scrolls the box into view and moves focus to its email field.
5. Given the sections, when they render, then they follow the team's order (L2-329). A carousel shows its title, its count and cards with the picture, "{Sat 13 Jun} · {11:30 AM}", the title and "{venue} · {price} · {ages}".
6. Given a featured event, when it renders, then it shows the picture, "Our pick", the title, "Why we picked it", "{Sat 13 Jun} · {3:30 PM}", the venue and "See the event".
7. Given a card, when it renders, then it is one link to that event's page (L2-293) in the same tab, and the organiser's listing has its own link beside it when there is one, as on every card (L2-300). "See the event" opens the same page.
8. Given the footer, when it renders, then it shows `oggio.ca/c/{slug}` and "Chosen by the Oggio team. Updated {13 June}." The date is the last publish, in Toronto time.
9. Given "{n} events", when it is counted, then it is the number of the collection's own events that qualify now (L2-328 criterion 5). Prices read "Free", "$10" or "Check price", and ages "All ages", "Ages 6+" or "Ages 4–10".
10. Given the page, when it is built, then it uses public event facts only: no drive time, no household check and no personalisation. It is the same for everyone who opens it.

</details>

<details>
<summary>L2-333: Page states and old links · Implemented</summary>

Mocks: [not available](../../../mocks/pages/collection/unavailable.html), [not available to a family](../../../mocks/pages/collection/unavailable-member.html), [the admin’s preview](../../../mocks/pages/collection/preview.html), [loading](../../../mocks/pages/collection/loading.html), [nothing coming up](../../../mocks/pages/collection/empty.html), [failed](../../../mocks/pages/collection/error.html).

**Acceptance Criteria:**
1. Given a draft, a collection before its scheduled time, an unpublished or deleted collection, or an unknown slug, when its address is opened, then the answer is 404 and the page reads "This collection isn’t available" and "It may not be published yet, or it’s been retired. Have a look at what’s on near you instead."
2. Given that page, when it renders, then a browser without a finished household gets "See what’s on", which opens Explore (L1-032). A household that has finished setup gets "Back to today".
3. Given a slug the collection had before, when it is opened, then the answer is 301 to the current address, with its query string kept.
4. Given the page is opened from inside the app, when the collection has not arrived yet, then placeholders of the hero and two carousels show. Given it fails, then "Couldn’t load this collection" shows with "Try again".
5. Given a published collection whose sections all have nothing to show, when it renders, then the hero and introduction show, followed by "Nothing’s coming up in {name} right now." and "New dates are added as they’re announced." The signup box stays while email updates are on.
6. Given "Preview" in the editor, when it is activated, then the page opens on the admin host with the admin's session. It shows the saved draft as families would see it, under the banner "Preview · not published · only Oggio admins can see this" with "Back to the editor". It opens in a new tab, from any collection that is not published. A draft may still lack its hero or a section's words: the hero's place stays empty, and the section is called "Untitled carousel" or "Untitled text". Its links lead to `oggio.ca`, and "Share" reads "The link works once it’s published".
7. Given a preview, when it is served, then it answers `Cache-Control: no-store` and `X-Robots-Tag: noindex`, and is never served on the public host.

</details>

<details>
<summary>L2-334: Share and link previews · Planned</summary>

Mocks: [Share this collection](../../../mocks/dialogs/collection-share/default.html), [copied](../../../mocks/dialogs/collection-share/copied.html), [clipboard blocked](../../../mocks/dialogs/collection-share/blocked.html).

**Acceptance Criteria:**
1. Given "Share" is activated, when the sheet opens, then it is the event page's share sheet (L2-297) named "Share this collection". Its preview card shows the hero at 1.91:1, "oggio.ca", the name and "{tagline} · {n} events". "Link" holds the collection's address without `https://`, beside "Copy", with "Anyone with the link can see this page. They don’t need an account." below it.
2. Given "Copy" is activated, when the browser allows it, then the full `https` address is on the clipboard, the button reads "Copied", the sheet closes and a "Link copied" toast is announced once. Given the clipboard is blocked, then the sheet stays open, the link is selected and "Press Ctrl+C or ⌘C to copy" shows under it.
3. Given the sheet, when it renders, then "WhatsApp" opens `https://wa.me/?text=` with "{name} — {tagline}" and the address, in a new tab, and "Email" is a `mailto:` link with the name as its subject and the same text and address as its body. Given a device with its own share menu, "More" opens it with the name, text and address; without one, "More" is left out. Oggio sends nothing.
4. Given the HTML the server sends for a published collection, when it is read, then it holds `<title>{name} · Oggio</title>`, a description that is the tagline, `og:title`, `og:description`, `og:image` (the 1200 × 630 crop, an absolute `https` address on oggio.ca), `og:image:alt`, `og:url`, `og:type` `website`, `twitter:card` `summary_large_image` and a canonical link to the current slug.
5. Given `sitemap.xml`, when it is built, then it lists every published collection with the date it was last published. A collection that is not available is absent and answers with `noindex`.

</details>

<details>
<summary>L2-342: Collection performance and caching · Planned</summary>

**Acceptance Criteria:**
1. Given `GET /api/collections/{slug}`, when it answers, then it returns the published collection with its sections filled from public event facts. The answer is the same for everyone, carries an `ETag` and `Cache-Control: public, max-age=60` and holds nothing about a household.
2. Given 50 feeds with 500 listings each, a warm database and a collection with 12 sections and 200 events, when the endpoint is called 200 times, then the server-side p95 is at most 300 ms.
3. Given a rule, when the catalogue or the collection changes, then its matches are worked out again on the server, and a page shows the change within 5 minutes. A publish, unpublish or delete shows within 1 minute.
4. Given the page on a mid-range phone on 4G, when it loads cold, then L2-099 holds: Largest Contentful Paint of at most 2.5 s, CLS of at most 0.1 and Total Blocking Time of at most 200 ms. The hero is sized for the screen and pictures below it load as they come into view.
5. Given the editor with 12 sections and 200 events, when a field changes, then the page preview follows within 100 ms on a reference laptop.

</details>

## Diagrams

### System context

Families, visitors, link previews and search engines read the same public page. Only the team sees a draft.

![System context](diagrams/c4-context.png)

### Containers

The API answers the page's address itself, so tags are in the HTML before any script runs.

![Containers](diagrams/c4-container.png)

### Components

`og-collection-page` draws both the public page and the team's preview from one view. The share sheet and the shell's tag swap are the event page's own.

![Components](diagrams/c4-component.png)

### Class structure

A view holds public facts only and is cached by slug and document version.

![Class structure](diagrams/class-structure.png)

### Behaviour — Open a collection page

The shell carries the tags, then the app reads the view and draws the page for the visitor's household or none.

![Behaviour — Open a collection page](diagrams/sequence-open-a-collection-page.png)

### Behaviour — Follow an old link

An old slug redirects to the current one with its query string kept.

![Behaviour — Follow an old link](diagrams/sequence-follow-an-old-link.png)

### Behaviour — Preview a draft

The preview runs on the admin host with the admin's session and is never cached.

![Behaviour — Preview a draft](diagrams/sequence-preview-a-draft.png)

### Behaviour — Share a collection

Sharing uses the event page's sheet and happens on the device. Oggio sends nothing.

![Behaviour — Share a collection](diagrams/sequence-share-a-collection.png)
