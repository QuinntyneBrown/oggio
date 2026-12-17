# Open a collection page

**Status:** Planned in [#555](https://github.com/QuinntyneBrown/oggio/issues/555). The specification, mocks and design system pages exist. No code exists yet.

## Overview

Every published collection has a public page at `https://oggio.ca/c/{slug}`. Anyone can open it from a shared link, a search result or an email, with no account and no household. It shows the hero, the team's introduction and the sections the team arranged, and it offers Share and, while email updates are on, a signup box. This feature covers the page, its states, old links, the team's preview, sharing, link previews, the sitemap and the page's speed.

**collection page** — public page of one published collection, the same for everyone who opens it
**collection view** — answer of the public API that holds everything the page draws, filled from public event facts only
**link preview** — card that a messaging app or social site draws from a page's `og:` and `twitter:` tags
**old slug** — slug a collection had before, which answers with a redirect to the current one

The signup box is designed in [Subscribe to collection updates](../subscribe-to-collection-updates/README.md). The sections are arranged as [Manage collections](../manage-collections/README.md) describes, and their events are worked out as [Choose collection events](../choose-collection-events/README.md) describes.

## Description

### Two answers for one address

A request for `/c/{slug}` reaches the API before the Angular app's fallback. `CollectionShell` answers it with the app's `index.html`, so link previews and search engines read the collection's own tags without running any script. The family app then reads `GET /api/collections/{slug}` and draws the page.

`CollectionShell` reads `index.html` from the web root once at start-up and finds the site's link-preview tags in its head. For each request it writes the collection's own tags in their place. Every value is attribute-encoded, because the team's text is shown as text and never as HTML (L2-341 criterion 3). For a published collection the head holds (L2-334 criterion 4):

- `<title>{name} · Oggio</title>` and a description that is the tagline
- `og:title`, `og:description`, `og:url`, `og:type` `website`, `og:image` and `og:image:alt`
- `twitter:card` `summary_large_image`
- a canonical link to `https://oggio.ca/c/{slug}` under the current slug

`og:image` is the absolute `https://oggio.ca/images/collections/{photo}/{focus}/og.jpg`, the 1200 × 630 crop that [Manage collections](../manage-collections/README.md) serves, and `og:image:alt` is the hero's alt text.

| Request | Answer |
|---|---|
| A published collection | 200, the shell with its tags, an `ETag` and `Cache-Control: public, max-age=60` |
| An old slug | 301 to `/c/{current}` with the query string kept, and `Cache-Control: public, max-age=60` |
| A draft, a collection before its time, an unpublished or deleted collection, or an unknown slug | 404, the shell with its usual tags, `X-Robots-Tag: noindex` and `Cache-Control: no-cache` |

A 301 is cached for 60 seconds only, so a collection that returns to a slug it had before never leaves a browser in a loop (L2-333 criterion 3). The admin host serves only Oggio Admin, so neither `/c/{slug}` nor `/api/collections` answers there.

### The public API

`GET /api/collections/{slug}` answers with a `CollectionView`. It is the same for everyone, carries an `ETag` and `Cache-Control: public, max-age=60`, which replaces the API's usual `no-store`, and holds nothing about a household (L2-342 criterion 1). `If-None-Match` with the current tag answers 304. An old slug answers 301 to `/api/collections/{current}` and anything else 404, as the shell does.

`CollectionPages` builds the view from the live version, never the draft. It reads the collection's events from `CollectionEvents`, so the page, Today's carousels and the update emails share one evaluation. It keeps each view in memory, keyed by the slug and the collections document's `Version`, for as long as the events it was built from. A publish, unpublish or delete changes the `Version`, so it shows within 1 minute, the longest a public answer is cached. A change in the catalogue shows within the 60 seconds of `CollectionEvents` and that minute of caching, inside the 5 minutes that L2-342 criterion 3 allows.

`CollectionView` holds:

- `Name`, `Tagline`, `Intro` as paragraphs, `Slug`, `Count` and `UpdatedOn`, the date of the last publish in Toronto time
- `Hero`: the addresses of the 640, 1280 and 2400 px widths, the alt text and the focus
- `Sections`, in the team's order, each one of four kinds:
  - **carousel**: title, count and cards
  - **text**: heading and paragraphs
  - **featured**: one card and "Why we picked it"
  - **signup**: heading, text, the collection's name and how often it sends
- `Share`: the 1200 × 630 crop, the tagline and the count for the share sheet

`Count` is the number of the collection's own events that qualify now (L2-332 criterion 9). A card holds the event's picture and its alt text, title, start, venue, price and ages, and the address of its page. Prices read "Free", "$10" or "Check price", and ages "All ages", "Ages 6+" or "Ages 4–10".

The view uses public event facts only: no drive time, no household check and no personalisation (L2-332 criterion 10). A section with nothing to show is left out: an empty carousel, a featured event that has ended, a carousel of a collection that is not published, or a signup while email updates are off or cannot go out (L2-329 criterion 9).

Each card and "See the event" link to the event's own page, `https://oggio.ca/e/{event slug}`, the address issue 536 proposes (L2-332 criterion 7). The collection page should not ship before that page exists, because every card leads there.

### The page in the family app

The route `c/:slug` loads `CollectionRoute`. Its guard, `knowHousehold`, calls `FAMILY.restore()`, which only reads `GET /api/household`, and always lets the page open, so it needs no account, no household and no cookie (L2-332 criterion 1). The route sets the document title to "{name} · Oggio" once the view arrives. When the view's slug differs from the address, the route replaces the address with the current slug and keeps the query string.

The header depends only on the household (L2-332 criterion 2). A browser without a finished household gets the wordmark, which opens oggio.ca, and "Get your picks", which opens Welcome. A household that has finished setup (L2-011) gets "Today" to go back and the wordmark. Nothing else on the page differs.

The page itself is `og-collection-page` in `@oggio/components`, so the family app and the team's preview draw the same thing from the same view.

- **Hero** (`og-collection-hero`): the picture spans the width, cropped on the focus, with "Collection · {n} events", the name as the page's only `h1` and the tagline on a dark band. The band keeps the text at 4.5:1 or more whatever the picture (L2-332 criterion 3, L2-343 criterion 5). The picture uses `srcset` with the three widths and `fetchpriority="high"`.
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

"Preview" in the collection editor opens `/collections/{id}/preview` in Oggio Admin, on the admin host with the admin's session. `CollectionPreview` reads `GET api/admin/collections/{id}/page`, which `CollectionPages` builds from the saved draft as families would see it. It draws `og-collection-page` under the banner "Preview · not published · only Oggio admins can see this" with "Back to the editor" (L2-333 criterion 6). Its pictures come from the admin API, as everywhere in Oggio Admin, because the admin host serves no `/images/`.

The answer keeps the API's `Cache-Control: no-store`, and the admin host already adds `X-Robots-Tag: noindex` to every answer. The admin API answers only on the admin host, so a preview is never served on the public host (L2-333 criterion 7).

### Sharing

"Share" opens `og-share-sheet`, "Share this collection", as on the event page of issue 536 (L2-334 criteria 1 to 3). It holds a preview card (the 1200 × 630 crop at 1.91:1, "oggio.ca", the name and "{tagline} · {n} events"), "Link" with the address and "Copy", then "WhatsApp", "Email" and "More".

- **Copy** writes the address to the clipboard. The button reads "Copied", the sheet closes after half a second and "Link copied" is announced. When the clipboard refuses, the field's text is selected so it can be copied by hand.
- **WhatsApp** opens `https://wa.me/?text=` and **Email** opens `mailto:?subject=`, each with "{name} — {tagline}" and the address.
- **More** calls `navigator.share` where it exists and copies the link otherwise. Oggio sends nothing.

### The sitemap

`GET /sitemap.xml` lists the address of every published collection with `lastmod`, the date of its last publish. A collection that is not available is absent (L2-334 criterion 5). The answer carries `Cache-Control: public, max-age=300`. Other public pages may join the sitemap later.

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
| `GET /sitemap.xml` | Every published collection |

**Proposed design elements** — `CollectionShell`, `CollectionsController`, `CollectionPages`, `CollectionView`, `SitemapController`, `CollectionRoute`, `knowHousehold`, `CollectionClient`, `CollectionPreview` and, in `@oggio/components`, `og-collection-page`, `og-collection-hero`, `og-collection-carousel`, `og-featured-pick` and `og-share-sheet`.

| Mock | States |
|---|---|
| Collection | [a visitor](../../../mocks/pages/collection/default.html) · [a family](../../../mocks/pages/collection/member.html) · [emails off](../../../mocks/pages/collection/emails-off.html) · [not available](../../../mocks/pages/collection/unavailable.html) · [not available to a family](../../../mocks/pages/collection/unavailable-member.html) · [preview](../../../mocks/pages/collection/preview.html) · [loading](../../../mocks/pages/collection/loading.html) · [nothing coming up](../../../mocks/pages/collection/empty.html) · [failed](../../../mocks/pages/collection/error.html) |
| Share this collection | [default](../../../mocks/dialogs/collection-share/default.html) · [copied](../../../mocks/dialogs/collection-share/copied.html) |

**Design system** — [Collection page](../../../design-system/components/collection-page.html) · [Collection hero](../../../design-system/components/collection-hero.html) · [Collection carousel](../../../design-system/components/collection-carousel.html) · [Featured pick](../../../design-system/components/featured-pick.html) · [Share sheet](../../../design-system/components/share-sheet.html)

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [AdminHost.cs](../../../../backend/src/Oggio.Api/AdminHost.cs) · [index.html](../../../../frontend/projects/oggio/src/index.html) · [app.routes.ts](../../../../frontend/projects/oggio/src/app/app.routes.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [Measure API response times](../../performance/measure-api-response-times/README.md) · [Measure mobile web vitals](../../performance/measure-mobile-web-vitals/README.md)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-332`](../../../specs/L2.md#l2-332-the-collection-page) | `L1-037` | A published collection shall have a public page at `oggio.ca/c/{slug}`, built from public event facts only and the same for everyone. |
| [`L2-333`](../../../specs/L2.md#l2-333-page-states-and-old-links) | `L1-037` | An unavailable collection shall answer 404 and an old slug 301, and the page shall have loading, empty, failed and admin preview states. |
| [`L2-334`](../../../specs/L2.md#l2-334-share-and-link-previews) | `L1-037` | The page shall be shared by link, WhatsApp, email or the device's share sheet, and its HTML shall carry link preview tags and appear in the sitemap. |
| [`L2-342`](../../../specs/L2.md#l2-342-collection-performance-and-caching) | `L1-037`, `L1-022` | The public collection endpoint shall be cacheable, answer within 300 ms at the 95th percentile and show changes within the stated times. |

<details>
<summary>L2-332: The collection page · Planned</summary>

Mocks: [a visitor](../../../mocks/pages/collection/default.html), [a family that uses Oggio](../../../mocks/pages/collection/member.html), [email updates off](../../../mocks/pages/collection/emails-off.html).

**Acceptance Criteria:**
1. Given `https://oggio.ca/c/{slug}` of a published collection, when anyone opens it, then the page shows, with no account, no household and no cookie needed.
2. Given a browser without a finished household, when the page renders, then the header shows the wordmark, which opens oggio.ca, and "Get your picks", which opens Welcome. Given a household that has finished setup (L2-011), then it shows "Today" to go back and the wordmark. Nothing else on the page differs.
3. Given the hero, when it renders, then it spans the width with "Collection · {n} events", the name as the page's only `h1`, and the tagline on a dark band. The image uses the hero's alt text and focus.
4. Given the introduction, when it renders, then "Share" and "Get updates" follow it. "Get updates" shows only while the page has a signup box (L2-335). It scrolls the box into view and moves focus to its email field.
5. Given the sections, when they render, then they follow the team's order (L2-329). A carousel shows its title, its count and cards with the picture, "{Sat 13 Jun} · {11:30 AM}", the title and "{venue} · {price} · {ages}".
6. Given a featured event, when it renders, then it shows the picture, "Our pick", the title, "Why we picked it", "{Sat 13 Jun} · {3:30 PM}", the venue and "See the event".
7. Given a card or "See the event", when it is activated, then it opens that event's page on oggio.ca, from issue 536.
8. Given the footer, when it renders, then it shows `oggio.ca/c/{slug}` and "Chosen by the Oggio team. Updated {13 June}." The date is the last publish, in Toronto time.
9. Given "{n} events", when it is counted, then it is the number of the collection's own events that qualify now (L2-328 criterion 5). Prices read "Free", "$10" or "Check price", and ages "All ages", "Ages 6+" or "Ages 4–10".
10. Given the page, when it is built, then it uses public event facts only: no drive time, no household check and no personalisation. It is the same for everyone who opens it.

</details>

<details>
<summary>L2-333: Page states and old links · Planned</summary>

Mocks: [not available](../../../mocks/pages/collection/unavailable.html), [not available to a family](../../../mocks/pages/collection/unavailable-member.html), [the admin’s preview](../../../mocks/pages/collection/preview.html), [loading](../../../mocks/pages/collection/loading.html), [nothing coming up](../../../mocks/pages/collection/empty.html), [failed](../../../mocks/pages/collection/error.html).

**Acceptance Criteria:**
1. Given a draft, a collection before its scheduled time, an unpublished or deleted collection, or an unknown slug, when its address is opened, then the answer is 404 and the page reads "This collection isn’t available" and "It may not be published yet, or it’s been retired. Have a look at what’s on near you instead."
2. Given that page, when it renders, then a browser without a finished household gets "See what’s on", which opens Explore (L1-032). A household that has finished setup gets "Back to today".
3. Given a slug the collection had before, when it is opened, then the answer is 301 to the current address, with its query string kept.
4. Given the page is opened from inside the app, when the collection has not arrived yet, then placeholders of the hero and two carousels show. Given it fails, then "Couldn’t load this collection" shows with "Try again".
5. Given a published collection whose sections all have nothing to show, when it renders, then the hero and introduction show, followed by "Nothing’s coming up in {name} right now." and "New dates are added as they’re announced." The signup box stays while email updates are on.
6. Given "Preview" in the editor, when it is activated, then the page opens on the admin host with the admin's session. It shows the saved draft as families would see it, under the banner "Preview · not published · only Oggio admins can see this" with "Back to the editor".
7. Given a preview, when it is served, then it answers `Cache-Control: no-store` and `X-Robots-Tag: noindex`, and is never served on the public host.

</details>

<details>
<summary>L2-334: Share and link previews · Planned</summary>

Mocks: [Share this collection](../../../mocks/dialogs/collection-share/default.html), [copied](../../../mocks/dialogs/collection-share/copied.html).

**Acceptance Criteria:**
1. Given "Share", when it is activated, then "Share this collection" opens. It holds a preview card (the hero at 1.91:1, "oggio.ca", the name, "{tagline} · {n} events"), "Link" with the address and "Copy", and "WhatsApp", "Email" and "More", as on the event page of issue 536.
2. Given "Copy", when it is activated, then the address is copied, the button reads "Copied", the sheet closes after half a second, and "Link copied" is announced. Given the clipboard refuses, then the field's text is selected so it can be copied by hand.
3. Given "WhatsApp" or "Email", when it is activated, then it opens `https://wa.me/?text=` or `mailto:?subject=` with "{name} — {tagline}" and the address. Given "More", then the device's share sheet opens where there is one, and otherwise the link is copied. Oggio sends nothing.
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

`og-collection-page` draws both the public page and the team's preview from one view.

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

Sharing happens on the device. Oggio sends nothing.

![Behaviour — Share a collection](diagrams/sequence-share-a-collection.png)
