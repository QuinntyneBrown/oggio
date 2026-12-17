# Fill carousels from collections

**Status:** Implemented. Considered complete on 17 December 2026, when [#555](https://github.com/QuinntyneBrown/oggio/issues/555) was closed.

## Overview

Today shows carousels that the team defines in Oggio Admin. Each carousel has one kind, and the kind decides how it is filled for each household: hand-picked, automatic or personal. This feature adds a fourth kind, "From collections", so a carousel on Today can take its events from one or more published collections.

**carousel from collections** — carousel whose events come from up to five published collections, combined in the order the team chooses
**combine** — rule that merges the chosen collections' lists into one: one event from each in turn, or all of one list after another
**sample household** — fictional Toronto household of L2-249 that Oggio Admin uses to show what a family would see

Only Today uses this kind. The Welcome page reads no carousel definitions, so no collection fills a carousel there (L2-331 criterion 10). The carousel editor is designed in [Create and edit a carousel](../../admin/create-and-edit-a-carousel/README.md), and how Today fills the other kinds in [Fill today's carousels](../../recommendations/fill-todays-carousels/README.md). The events of each collection are worked out as [Choose collection events](../choose-collection-events/README.md) describes.

## Description

### The new kind

`CarouselDraft` gains three members that only the new kind uses: `Collections`, the chosen collection IDs in order; `Combine`, `mix` or `sequence`; and `Limit`, the number of events to keep. The kind is stored as `collections`. `CarouselDraft.Validate` gains a case for it: 1 to 5 distinct IDs, a known `Combine`, and a `Limit` from 6 to 30. The existing check "Use only the fields for the chosen kind." refuses the three members on any other kind. `[JsonUnmappedMemberHandling(Disallow)]` still refuses unknown fields, and the members are optional, so a request from an older Admin is unchanged. They are stored only for this kind, so a server from before it still reads every other carousel.

`AdminCarousels` checks the IDs against the collections document, which it reads through `ICollectionStore`. A collection added in this save shall be published or scheduled, otherwise the save is refused with "Choose 1 to 5 published or scheduled collections." A collection that was chosen and later unpublished stays in the list and contributes nothing until it is published again. A deleted collection is dropped from the list when the carousel is next read, and the next save stores the list without it. At least one shall be left to save.

As for every kind, the kind cannot change after the first save (L2-331 criterion 1).

### The editor

`/carousels/new` offers four kinds. The fourth reads "From collections" with "Fills itself from one or more collections". It shows only while the session says that Collections is on. `kinds` in `carousels-api.ts` gains `collections: 'From collections'`.

The part of the form for this kind is `CollectionSource`, an Angular component drawn as the [Collection source](../../../design-system/components/source-panel.html) page shows. It reads `GET api/admin/collections`, the list of [Manage collections](../manage-collections/README.md), once. The editor draws Combine and Show up to with the shared radio group and slider, and `CarouselOrder` draws the order.

- **Source** says "Choose 1 to 5 published or scheduled collections. Chosen ones come first, in order." It lists the chosen collections first, in order, then the rest as the Collections list orders them. Each row has a checkbox named "Use {name}", the hero, the name, which opens `/collections/{id}`, and its line: "{n} events · updates itself", "{n} events · hand-picked", "{n} events · live from {Mon 15 Jun, 07:00}" or "{n} events · draft — publish it to use here" (L2-331 criterion 2).
- A draft's checkbox is disabled and described by its line. Once five are chosen, the other checkboxes are disabled. With two or more chosen, each chosen row has "Move up" and "Move down" (L2-331 criterion 3).
- **Combine** is a radio group: "Mix them" ("One from each in turn"), the default, and "One after another" ("All of the first, then the next"). **Show up to** is a slider from 6 to 30, 20 by default. The hint reads "Repeats are skipped, and events that aren’t eligible never show." (L2-331 criterion 4).

### The preview

"As families see it" posts the draft to `POST api/admin/carousels/preview`, as the other kinds do. `CarouselPreview.Combined` fills this kind. It takes each chosen collection's events, narrows each list to the events that are on today and qualify for the sample household of `SampleCheck`, combines them and keeps the first `Limit`. A scheduled collection takes part in the preview from its scheduled time only, as it would on Today.

The answer carries the events in order and, in `From`, the name of the collection each came from by event ID, which only Admin sees. "Order" numbers the events with "From {collection}" under each, and reads "{n} of {max} · from collections" and "The order comes from the collections and updates as their events change." The line under the preview names the household, counts the events that qualify and names the first event left out with its reason. An event on another day is not named, because it is not left out (L2-331 criterion 8, L2-249).

### Filling the carousel on Today

`TodayCarouselsController.Fill` gains a case for the kind. `CollectionPages.Events` returns the events of each chosen collection that is published, in order. It keeps a list for a minute and starts again when any collection is saved, as the collection page does. For each chosen ID in order, the controller takes that list and keeps only the events in `onToday`. `onToday` already holds only published events that are eligible for the household today and are not one of its picks (L2-140 criterion 1, L2-141 criterion 3). `CollectionMix.Combine` merges the lists and keeps the first `Limit` (L2-331 criterion 5).

`CollectionMix` sits in Oggio.Domain beside `CarouselRules`. It is a pure function, so the same household, catalogue, definitions and clock give the same carousel (L2-140 criterion 5).

| Combine | Result |
|---|---|
| `mix` | One event from each list in turn, in the chosen order. A list that runs out is passed over. |
| `sequence` | Every event of the first list, then of the next. |

Both skip an event that is already in the result, and in `mix` that does not use up the list's turn. Each event comes with the position of the list that gave it. Narrowing each list first means "Mix them" takes one qualifying event from each collection in turn.

The rest of the read is unchanged. A carousel with fewer than 3 events is left out, Today returns its first 10 with See all, and its own page lists every event (L2-140 criteria 2, 3 and 7). The answer carries no collection name or kind (L2-140 criterion 8). `Ranking.Eligible` already applies the household's personalisation and Not interested, so they apply here as to any carousel (L2-331 criterion 6).

A collection takes part only while it is published. When a scheduled collection goes live, its events join from the next read. An unpublished or deleted collection stops contributing. With none left, the carousel has no events and is left out of Today (L2-331 criterion 7).

### The row in Carousels

`CarouselRow` gains `Collections`, the number chosen. The row's kind reads "From collections" and how it is filled reads "From {n} collections" or "From 1 collection" (L2-331 criterion 9). `AdminCarousels.List` sets the row's `Issue` to "Needs a collection" while no chosen collection is published or scheduled (L2-331 criterion 7).

| Endpoint | Change |
|---|---|
| `POST api/admin/carousels`, `PUT api/admin/carousels/{id}` | Accept the kind `collections` with `Collections`, `Combine` and `Limit` |
| `POST api/admin/carousels/preview` | Fills a carousel from collections for the sample household |
| `GET api/admin/carousels` | Each row carries `Collections` and "Needs a collection" |
| `GET api/today/carousels`, `GET api/today/carousels/{slug}` | Fill carousels from collections; the answer's shape is unchanged |

| Outcome | Result |
|---|---|
| A valid carousel from collections | 200 or 201, as for every kind |
| More than 5, none, a repeat, a draft added, or a `Limit` out of range | 400 with the field's message |
| A field of another kind | 400 "Use only the fields for the chosen kind." |

**Design elements** — the kind `collections`, `CarouselDraft.Collections`, `Combine` and `Limit`, `CollectionSource`, `CarouselOrder`, `CollectionMix`, `CollectionPages.Events`, `CarouselPreview.From` and `CarouselRow.Collections`.

| Mock | States |
|---|---|
| Carousel editor | [from collections](../../../mocks/pages/admin-carousel/collections.html) · [the four kinds](../../../mocks/pages/admin-carousel/new.html) |
| Carousels | [the row](../../../mocks/pages/admin-carousels/drafts.html) · [all](../../../mocks/pages/admin-carousels/default.html) |

**Design system** — [Collection source](../../../design-system/components/source-panel.html) · [Carousel row](../../../design-system/components/carousel-row.html) · [Carousel preview](../../../design-system/components/carousel-preview.html) · [Slider](../../../design-system/components/slider.html) · [Radio group](../../../design-system/components/radio-group.html)

**Implementation references** — [CarouselDraft.cs](../../../../backend/src/Oggio.Api/Admin/CarouselDraft.cs) · [AdminCarousels.cs](../../../../backend/src/Oggio.Api/Admin/AdminCarousels.cs) · [CarouselPreview.cs](../../../../backend/src/Oggio.Api/Admin/CarouselPreview.cs) · [SampleCheck.cs](../../../../backend/src/Oggio.Api/Admin/SampleCheck.cs) · [TodayCarouselsController.cs](../../../../backend/src/Oggio.Api/Controllers/TodayCarouselsController.cs) · [CollectionMix.cs](../../../../backend/src/Oggio.Domain/CollectionMix.cs) · [CollectionPages.cs](../../../../backend/src/Oggio.Application/Collections/CollectionPages.cs) · [collection-source.ts](../../../../frontend/projects/admin/src/app/collection-source.ts) · [carousels-api.ts](../../../../frontend/projects/admin/src/app/carousels-api.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-331`](../../../specs/L2.md#l2-331-carousels-filled-from-collections) | `L1-037`, `L1-027` | A "From collections" carousel shall fill itself from 1 to 5 published collections, combined as chosen and checked for each household like any carousel. |

<details>
<summary>L2-331: Carousels filled from collections · Implemented</summary>

Mocks: [From collections](../../../mocks/pages/admin-carousel/collections.html), [the four kinds](../../../mocks/pages/admin-carousel/new.html), [the row in Carousels](../../../mocks/pages/admin-carousels/drafts.html).

This kind is also named in [L1-027](../../../specs/L1.md#l1-027-today-carousels), [L2-141](../../../specs/L2.md#l2-141-how-each-kind-of-carousel-is-filled), [L2-143](../../../specs/L2.md#l2-143-admin-carousel-list) and [L2-144](../../../specs/L2.md#l2-144-create-and-edit-a-carousel).

**Acceptance Criteria:**
1. Given `/carousels/new`, when it renders, then the kinds are "Hand-picked", "Automatic", "Personal" and "From collections" ("Fills itself from one or more collections"). After the first save the kind cannot be changed.
2. Given a "From collections" carousel, when it is edited, then "Source" lists the chosen collections first, in order, then the rest. Each shows its hero, its name, which opens it in the collection editor, and "{n} events · updates itself", "{n} events · hand-picked", "{n} events · live from {Mon 15 Jun, 07:00}" or "{n} events · draft — publish it to use here".
3. Given the source, when collections are chosen, then 1 to 5 can be chosen. A draft cannot be chosen. With two or more chosen, each chosen row has "Move up" and "Move down".
4. Given "Combine", when it renders, then it offers "Mix them" ("One from each in turn") and "One after another" ("All of the first, then the next"). "Show up to" is a slider from 6 to 30 events, 20 by default. Under them: "Repeats are skipped, and events that aren’t eligible never show."
5. Given a household, when the carousel is filled, then each collection's events are taken in its own order and combined as chosen. A repeat is skipped. An event that fails L2-140 criterion 1 for the household is dropped, as is one not on today (L2-141 criterion 3). The first "Show up to" are kept.
6. Given the filled carousel, when Today returns it, then the first 10 show with See all, and with fewer than 3 it is left out (L2-140 criteria 2 and 3). It carries no collection name or kind (L2-140 criterion 8). Personalisation and Not interested apply as to any carousel (L2-309, L2-311).
7. Given a scheduled collection, when its time arrives, then its events join the carousel. Given a chosen collection is unpublished or deleted, then it stops contributing. Given none is left, then the carousel is left out of Today. Its row in Carousels reads "Needs a collection" while no chosen collection is published or scheduled.
8. Given the editor, when "As families see it" renders, then it uses the sample household of L2-249 and says how many events qualify today and why the first other event on today is left out. "Order" lists the events in the order families would see them, numbered, with the collection each came from, "{n} of {max} · from collections" and "The order comes from the collections and updates as their events change."
9. Given Carousels, when such a row is listed, then its kind reads "From collections" and how it is filled reads "From {n} collections" ("From 1 collection").
10. Given the Welcome page, when it renders, then no collection fills a carousel there, although the design draws one.

</details>

## Diagrams

### System context

The team chooses the collections. Each household gets its own carousel from them, filled when Today is read.

![System context](diagrams/c4-context.png)

### Containers

Oggio Admin edits the definition. The API fills it for the sample household in Admin and for each household on Today.

![Containers](diagrams/c4-container.png)

### Components

The preview and Today share `CollectionPages.Events` and `CollectionMix`. Only the household differs.

![Components](diagrams/c4-component.png)

### Class structure

A carousel from collections stores IDs and two numbers. Nothing filled is stored.

![Class structure](diagrams/class-structure.png)

### Behaviour — Fill a carousel on Today

Each list is narrowed to the household's qualifying events before the lists are combined.

![Behaviour — Fill a carousel on Today](diagrams/sequence-fill-a-carousel-on-today.png)

### Behaviour — Preview a carousel from collections

The editor shows the order the sample household would see, with the collection each event came from.

![Behaviour — Preview a carousel from collections](diagrams/sequence-preview-a-carousel-from-collections.png)
