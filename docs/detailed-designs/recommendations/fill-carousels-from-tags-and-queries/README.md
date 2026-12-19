# Fill carousels from tags and queries

**Status:** Implemented. Raised in [#793](https://github.com/QuinntyneBrown/oggio/issues/793).

## Overview

Today shows carousels that the team defines in Oggio Admin. Each carousel has one kind, and the kind decides how it is filled for each household: hand-picked, automatic, personal or from collections. This feature adds two kinds, "From tags" and "From a query", and lets these two hold films and restaurants beside events.

**tag** — label in staff's own words on an event, a restaurant or a film (L2-391). Families never see one.
**carousel from tags** — carousel filled with what carries one or all of up to ten chosen tags
**carousel from a query** — carousel filled with what a query in the event picker's language finds, such as `city IN ("Toronto", "Mississauga") AND startTime >= 17:00 AND tag IN ("Date Night", "Live music")`
**in turn** — the order of a mixed carousel: an event, then a film, then a restaurant, passing over a kind that has run out
**sample household** — fictional Toronto household of L2-249 that Oggio Admin uses to show what a family would see

Only these two kinds can hold a film or a restaurant. Every other kind holds events alone, and its response does not change. The editor is designed in [Create and edit a carousel](../../admin/create-and-edit-a-carousel/README.md), how Today fills the other kinds in [Fill today's carousels](../fill-todays-carousels/README.md), and the query language in [Choose collection events](../../collections/choose-collection-events/README.md).

## Description

### The two kinds

`CarouselDraft` gains four optional members: `Tags`, the chosen tags in order; `Match`, `any` or `all`; `Query`, the text of the query; and `Shows`, a subset of `events`, `films` and `restaurants`. Both kinds reuse `Limit`, from 6 to 30, which counts all three kinds together. `Normalized` tidies each tag as a stored tag is tidied (`TagRules.Clean`), trims the query and fills the defaults: `any`, all three kinds for tags, only events for a query, and 20.

`CarouselDraft.Validate` gains a case for each kind:

| Kind | Check | Message |
|---|---|---|
| `tags` | 1 to 10 tags, each a valid tag, none twice whatever its case | "Choose 1 to 10 tags." |
| `tags` | `Match` is `any` or `all` | "Choose how to match the tags." |
| `query` | Not empty after trimming | "Enter a query." |
| `query` | `CollectionRule.Parse` reads it | The parser's words with the column, such as "Unknown field. Try title. (column 1)" |
| both | `Shows` has 1 to 3 known kinds, none twice | "Choose at least one of events, films and restaurants." |
| both | `Limit` is 6 to 30 | "Show from 6 to 30." |

The check "Use only the fields for the chosen kind." refuses a tag or match on any kind but `tags`, a query on any kind but `query`, and `Shows` on the other four kinds (L2-150). `AdminCarousels.Save` also asks `ItemTagStore.Carried` about each tag that this save adds, and refuses with "Choose tags that are in use." if some item does not carry it. A tag chosen earlier stays although nothing carries it any more (L2-412 criterion 6). `Changes` names "Tags", "Match", "Query" and "Show" in the history.

`CarouselDraft.SourceRule` turns the tags into a query, so both kinds are read the same way: `tag = "Date Night" OR tag = "Live music"` for `any`, and the same joined by `AND` for `all`. Each tag is written as a JSON string, so a quote in a tag cannot change the query.

### Choosing events, films and restaurants

`CarouselSources` reads what a carousel chooses. It parses the rule once and returns `Found`: event IDs, films and restaurants, each in its own order.

- **Events** come from `CollectionEvents.Open.Chosen`: every published event that has not ended, matched by `CollectionRule` with the facts a collection's rule reads, in the rule's order. Unlike a collection, an event needs no picture (L2-414 criterion 1).
- **Films** come from the film feed (`IListings.Films`). A film shows when it has a Canadian rating and opened no more than 20 days ago or has yet to open, soonest first and then by title. A feed that is missing, switched off or stamped ahead of the clock gives none (L2-414 criterion 2). The caller passes a test for each film, so Today can apply the household and the preview the sample household.
- **Restaurants** are the published rows of `db.Restaurants`, by name, turned into cards by `PublicRestaurants.ByIds` (L2-414 criterion 3).

A film or a restaurant is matched by building a `CollectionCandidate` with the facts it has. `CollectionCandidate` gains `Categories`, which a rule reads in place of `Category` when an item has several, and `Lacks`, the fields it has no fact for. `CollectionRule.Read` answers null for a lacked field, so a test on it matches only a test for null, and `NOT` turns that around as it does for an event without a price.

| Field | Film | Restaurant |
|---|---|---|
| `title`, `text` | Title | Name |
| `category` | Each genre | Cuisine |
| `date` | Opening day | — |
| `city` | — | Area |
| `tag` | Its tags | Its tags |
| any other | — | — |

`CollectionRule.Matches` tests one item without ordering, for films and restaurants, whose order is their own.

### In turn

`CarouselTurns` is a pure function in Oggio.Domain. `Order` gives the kinds in the combined order, and `Share` says how many of each kind the first `limit` of that order hold. Because each kind keeps its own order, the first items of the combined order are always the first few of each list, so the API sends three lists and no order, and the browser rebuilds it with the same rule (L2-414 criterion 4).

### Filling the carousel on Today

`TodayCarouselsController.Qualifying` asks `CarouselSources.Read` for each live carousel of the two kinds. A film passes when the household wants films, has not hidden it and, with the visibility rules on, has a rating its children's ages allow (`FilmSettings.Allows`). The events are narrowed to those the household could see: with the rules on, the events eligible today that are not its picks (`sourceIds`), and with them off, every published event. With the rules on, `CarouselTurns.Share` keeps the first "Show up to".

The row is left out when it holds nothing, whatever the rules, and with the rules on when it holds fewer than 3 items in all. `Row.First` keeps the first 10 for Today and every item, at most 200 with the rules on, for the carousel's page. `TodayCarousel` and `CarouselPageView` gain `Films` (`CarouselFilm`, the fields of `GET /api/films`) and `Restaurants` (`RestaurantCard`), both left out when empty. `count` counts all three kinds, and `total` still counts events only (L2-414 criteria 5 to 7).

### The editor and the preview

`kinds` in `carousels-api.ts` gains `tags: 'From tags'` and `query: 'From a query'`. `TagSource` lists the chosen tags as chips with "Remove {tag}", offers the tags in use from `TagCatalogue` under "Add a tag", shows "Match" with two or more tags, and draws "Show" and "Show up to". `QuerySource` holds the query field of L2-250 with the collection word list and the same two controls. `validateCarousel` gives the summary of L2-144 criterion 7 the messages above.

`POST api/admin/carousels/preview` accepts the two kinds. `CarouselPreview.Sourced` keeps the events of the catalogue that pass the sample household's check when the rules are on, and every film the sample household's ages allow. It answers with `Items`, every card in turn with its kind, title, line and picture, and with `Coverage`, such as "4 events, 1 film and 2 restaurants carry these tags." or "6 events and 2 restaurants match." With no tag it reads "Choose a tag to see the carousel.", and with a query it cannot read "Fix the query to see the carousel." (L2-412 criterion 8, L2-413 criterion 9).

### The row in Carousels

`CarouselRow` gains `Tags`, for the tags kind only. The row reads "From tags" with "Tags: {tag}, {tag}" and "+{n}", or "From a query" with "Query". `AdminCarousels.List` sets the row's `Issue` to "Needs a tag" while no chosen tag is carried by any item (L2-412 criteria 7 and 9, L2-413 criterion 10).

### The family cards

`og-event-carousel` takes the optional `films` and `restaurants` and draws the three kinds of card in turn. `og-carousel-film` shows the poster, "Film", "Opens {Fri, Dec 25}" or "In theatres", the title, and the rating and runtime, and opens `/today/films/{id}`. `og-carousel-place` shows the cover, "Place to eat", "Open now" or "Closed now", the name, and the cuisine and price range, and opens `/r/{slug}`. Neither has Share or Not interested. The carousel's own page counts "{n} to browse" when it holds a film or a restaurant (L2-414 criteria 8 to 11).

| Endpoint | Change |
|---|---|
| `POST api/admin/carousels`, `PUT api/admin/carousels/{id}` | Accept the kinds `tags` and `query` with `Tags`, `Match`, `Query`, `Shows` and `Limit` |
| `POST api/admin/carousels/preview` | Fills them for the sample household, with `Items` and counts |
| `GET api/admin/carousels` | Each row of the tags kind carries `Tags`, and "Needs a tag" |
| `GET api/today/carousels`, `GET api/today/carousels/{slug}` | Fill them; `films` and `restaurants` beside `events` |

| Outcome | Result |
|---|---|
| A valid carousel of either kind | 200 or 201, as for every kind |
| A field's check fails | 400 with the field's message |
| A new tag nothing carries | 400 "Choose tags that are in use." |
| A field of another kind | 400 "Use only the fields for the chosen kind." |

**Security and privacy** — Only signed-in staff reach the Admin endpoints. The family answer carries no tag, match, query, kind, restaurant status or film rating source, and a stored query is only parsed, never run as code (L2-412 criterion 10, L2-413 criterion 11).

**Design elements** — the kinds `tags` and `query`, `CarouselDraft.Tags`, `Match`, `Query`, `Shows` and `SourceRule`, `CarouselSources`, `CarouselTurns`, `CollectionCandidate.Categories` and `Lacks`, `CollectionRule.Matches`, `FilmSettings.Allows`, `CarouselFilm`, `PreviewItem`, `TagSource`, `QuerySource`, `og-carousel-film` and `og-carousel-place`.

| Mock | States |
|---|---|
| Carousel editor | [from tags](../../../mocks/pages/admin-carousel/tags.html) · [a tag not in use](../../../mocks/pages/admin-carousel/tags-unused.html) · [nothing chosen](../../../mocks/pages/admin-carousel/tags-invalid.html) · [from a query](../../../mocks/pages/admin-carousel/query.html) · [a query mistake](../../../mocks/pages/admin-carousel/query-error.html) · [the six kinds](../../../mocks/pages/admin-carousel/new.html) |
| Carousels | [the rows](../../../mocks/pages/admin-carousels/default.html) |
| Today | [a mixed carousel](../../../mocks/pages/today/mixed.html) · [its own page](../../../mocks/pages/today-carousel/mixed.html) |

**Design system** — [Carousel film card](../../../design-system/components/carousel-film.html) · [Carousel place card](../../../design-system/components/carousel-place.html) · [Tag source](../../../design-system/components/tag-source.html) · [Event carousel](../../../design-system/components/event-carousel.html) · [Carousel row](../../../design-system/components/carousel-row.html)

**Implementation references** — [CarouselDraft.cs](../../../../backend/src/Oggio.Api/Admin/CarouselDraft.cs) · [CarouselSources.cs](../../../../backend/src/Oggio.Api/Admin/CarouselSources.cs) · [CarouselPreview.cs](../../../../backend/src/Oggio.Api/Admin/CarouselPreview.cs) · [AdminCarousels.cs](../../../../backend/src/Oggio.Api/Admin/AdminCarousels.cs) · [TodayCarouselsController.cs](../../../../backend/src/Oggio.Api/Controllers/TodayCarouselsController.cs) · [CarouselTurns.cs](../../../../backend/src/Oggio.Domain/CarouselTurns.cs) · [CollectionRule.cs](../../../../backend/src/Oggio.Domain/CollectionRule.cs) · [CarouselSourceTests.cs](../../../../backend/tests/Oggio.Tests/CarouselSourceTests.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-412`](../../../specs/L2.md#l2-412-carousels-filled-from-tags) | `L1-027` | A carousel of the kind "From tags" shall fill itself with what carries the tags an admin chose. |
| [`L2-413`](../../../specs/L2.md#l2-413-carousels-filled-from-a-query) | `L1-027` | A carousel of the kind "From a query" shall fill itself with what a written query in the event picker's language finds. |
| [`L2-414`](../../../specs/L2.md#l2-414-events-films-and-restaurants-in-a-carousel) | `L1-027` | A carousel from tags or from a query shall hold events, films and restaurants, one of each in turn; every other kind shall hold events alone. |

## Diagrams

### System context

The team chooses tags or writes a query. Each household gets its own carousel, filled when Today is read, with films from the film feed.

![System context](diagrams/c4-context.png)

### Containers

Oggio Admin edits the definition. The API fills it for the sample household in Admin and for each household on Today.

![Containers](diagrams/c4-container.png)

### Components

The preview and Today share `CarouselSources` and `CarouselTurns`. Only the household differs.

![Components](diagrams/c4-component.png)

### Class structure

A carousel from tags or a query stores its tags or text and three small settings. Nothing filled is stored.

![Class structure](diagrams/class-structure.png)

### Behaviour — Fill a carousel on Today

The rule is read once for all three kinds. Events are narrowed to the household's, and the first of each kind are kept in turn.

![Behaviour — Fill a carousel on Today](diagrams/sequence-fill-a-carousel-on-today.png)

### Behaviour — Preview and save a carousel from tags or a query

The editor shows the cards in the order families would see them and counts each kind. A save checks every field again.

![Behaviour — Preview a carousel from tags or a query](diagrams/sequence-preview-a-carousel-from-tags.png)
