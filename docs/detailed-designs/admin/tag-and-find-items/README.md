# Tag and find items

**Status:** Planned in [#724](https://github.com/QuinntyneBrown/oggio/issues/724).

## Overview

Staff can label an event, a restaurant or a film with words of their own, such as "Date Night" or "18+", and find things by those labels. Tags are kept beside the items in one table, so no event, restaurant or film record changes and a refresh never removes them. Only the Admin API reads or writes them.

**tag** — free text of 1 to 60 characters on one line, the same tag whatever its letter case
**item** — one event, restaurant or film, named by its kind and its ID
**key** — a tag in lower case, which decides whether two tags are the same
**label** — a tag as it was first typed, which is what staff see

The command line is covered by [Manage tags from og](../../cli/manage-tags/README.md). The query language itself is described in [Choose events](../choose-events/README.md) and [Choose collection events](../../collections/choose-collection-events/README.md).

## Description

### Storage

`ItemTags` has one row per kind, item ID and key, with the label, who added it and when. The kind is `event`, `restaurant` or `film`. The item ID is the event's ID, the restaurant's ID or the film's number, each as text.

- **An event** keeps its ID when its source is read again or it is imported again, because the ID comes from its title, start and venue. Its tags are found again without any merge step.
- **A film** keeps its number when the film feed is refreshed, although the feed's document is replaced.
- **A restaurant** keeps its ID through every edit and rename.

`TagRules.Clean` trims a tag, joins runs of spaces and refuses an empty one, one over 60 characters and one with a comma, a line break or a control character. `TagRules.Key` lowers it without regard to culture. A new tag takes the label of a row with the same key when one exists, so the first spelling is the one shown.

Every save bumps one `AdminDocument` row, `item-tags`, in the same transaction. `ItemTagsCache` on each replica compares that revision at most every 30 seconds and reloads the table only when it differs, as event details do. Rule evaluation reads tags from this cache.

Tags are erased with their item. Removing a restaurant or an event deletes its rows, and the job that erases the details of ended events erases their tags too.

`Listing.Tags` already exists and holds the labels a publisher gives an event while it is read. It is unrelated, is never stored and is not renamed.

### Admin API

| Endpoint | Purpose |
|---|---|
| `GET /api/admin/tags` | Every tag in use with its count of events, restaurants and films |
| `PUT /api/admin/tags/{kind}/{id}` | Replaces the tags of one item |
| `GET /api/admin/tags/items?tag=&match=&without=` | Events, restaurants and films that carry the tags |

`PUT` takes `{ "tags": ["Date Night", "18+"] }`. Every tag is checked before any is written. The item must exist: an event in the catalogue Admin lists, a restaurant row or a film of the stored film feed.

| Outcome | Result |
|---|---|
| Saved | 200 with the tags as stored |
| A tag is empty, too long or holds a comma or a line break | 400 with the message for it |
| Unknown kind or item | 404 |
| No Admin write header | 403 |

The lists Admin already reads gain the tags: `SearchFacts.Tags` for each event of `GET /api/admin/events` and of the carousel picker, `RestaurantRowView.Tags`, and a `tags` map by film number beside the releases of `GET /api/admin/films`. The film itself is not changed, because `/api/films` serialises it for families.

### Never public

No public type gains a member. `Listing`, `RestaurantDetails`, `Film`, `CollectionCandidate` as serialised, the event page, the cards and the transfer file of events are left as they are, and tags reach the browser only through types that `/api/admin` returns. The Admin host rule already keeps `/api/admin` off `oggio.ca`. One test reads every public endpoint for a tagged event, restaurant and film and asserts the tag text is absent.

### The picker language

`tag` is a text field whose fact is the list of an event's labels, exactly as `activity` is. No grammar changes:

| Query | Matches |
|---|---|
| `tag = "Date Night"` | An event that carries it |
| `tag = "A" AND tag = "B"` | One that carries both |
| `tag IN ("A", "B")` | One that carries either |
| `NOT tag IN ("A", "B")` | One that carries neither |
| `tag ~ "night"` | One with a tag that contains the text |
| `tag = null` | One with no tags |

The browser reads it in `event-query.ts` from `EventFacts.tags`, and the server in `CollectionRule` from `CollectionCandidate.Tags`. An event with no tags has an empty list, so `tag != "X"` and `NOT tag = "X"` both include it, and `tag = null` is the one test that finds it. `collection-rules.json` gains tagged events, rules and their answers, and both test suites read it.

`CollectionEvents.Candidate` fills `Tags` from `ItemTagsCache`. A collection chosen by a tag is public, and its tag is not: the page is built from the chosen events only.

Drive time from a place is not new. `driveMinutes <= 15 FROM "M5H 2N2"` works in the event picker of a carousel and of the home page, where one sample household stands for all, and stays refused in a collection's rule, the Admin Events list and the Tags page.

### The Tags field

`og-tag-input` is a new component of `@oggio/components`: chips with a remove button each, a text box and a listbox of suggestions. It takes the item's tags, the tags in use with their counts and whether it is read-only, and emits the new list. `og-tag-list` shows a row's first tags and "+n".

Admin wraps it in `ItemTags`, which saves each change with `PUT` and puts the stored list back when a save fails. It is used on the event's details page, the restaurant form, each film of Film feed and each result of Tags. Add event and Add restaurant show the field once the item exists, because a tag needs an ID.

### Filters

`og-tag-filter` holds must-have tags, leave-out tags and "All of them" or "Any of them". `TagFilter.matches(tags)` is the one function the lists call.

- **Events** writes the filter into the query as `tag` conditions, so Filters and Query stay the same search.
- **Restaurants** and **Film feed** filter their rows on the device and keep `tags`, `notTags` and `match` in the address, as Restaurants keeps area and cuisine.

### The Tags page

`/tags` reads every tagged item once from `GET /api/admin/tags/items`. The page applies the tags, the match, the kinds and the text on the device, so a change to an item's tags shows in the results and the counts at once. The endpoint still takes `tag`, `match` and `without` for other callers. "Edit as query" turns the choice into `tag` conditions and runs the picker language over rows of all three kinds, where a restaurant's or a film's unknown facts are null. Each result links to the event's details, the restaurant's form or Film feed.

**Mocks** — [Tags](../../../mocks/pages/admin-tags/default.html) · [Any of them](../../../mocks/pages/admin-tags/any.html) · [Leave out](../../../mocks/pages/admin-tags/leave-out.html) · [Nothing matches](../../../mocks/pages/admin-tags/no-results.html) · [Query](../../../mocks/pages/admin-tags/query.html) · [Query error](../../../mocks/pages/admin-tags/query-invalid.html) · [Edit tags](../../../mocks/pages/admin-tags/editing.html) · [Create a tag](../../../mocks/pages/admin-tags/creating.html) · [Tag too long](../../../mocks/pages/admin-tags/tag-invalid.html) · [Read-only](../../../mocks/pages/admin-tags/read-only.html) · [Event details](../../../mocks/pages/admin-event-details/default.html) · [Restaurant form](../../../mocks/pages/admin-add-restaurant/edit.html) · [Events filter](../../../mocks/pages/admin-events/tags.html) · [Restaurants filter](../../../mocks/pages/admin-restaurants/tags.html) · [Film feed](../../../mocks/pages/admin-film-feed/tags.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-391`](../../../specs/L2.md#l2-391-a-tag-and-what-carries-it) | `L1-040` | A tag shall be free text of at most 60 characters, the same in any letter case, kept beside its item, kept through refreshes and never public. |
| [`L2-392`](../../../specs/L2.md#l2-392-tags-through-the-admin-api) | `L1-040` | The Admin API shall list tags in use, replace the tags of one item and find items by tags across the three kinds. |
| [`L2-393`](../../../specs/L2.md#l2-393-tag-an-item-in-oggio-admin) | `L1-040` | Staff shall add and remove tags on an event, a restaurant and a film, with suggestions from tags in use. |
| [`L2-394`](../../../specs/L2.md#l2-394-filter-admin-lists-by-tags) | `L1-040` | Each Admin list shall be filtered by tags, with all of them or any of them, kept in the address. |
| [`L2-395`](../../../specs/L2.md#l2-395-find-by-tag-across-events-restaurants-and-films) | `L1-040` | One page shall find every event, restaurant and film that carries a set of tags. |
| [`L2-396`](../../../specs/L2.md#l2-396-tags-in-the-picker-language) | `L1-040` | The picker language shall read `tag` the same way in the browser and on the server, including a collection's rule. |

## Diagrams

### Components

Tags are written through the Admin API only. Rules and lists read them from a cache each replica refreshes.

![Components](diagrams/c4-component.png)

### Class structure

One row per item and tag. `TagRules` decides what a tag may hold and when two are the same.

![Class structure](diagrams/class-structure.png)

### Behaviour — Save an item's tags

Every tag is checked before any is stored, and the first spelling of a tag is kept.

![Behaviour — Save an item's tags](diagrams/sequence-save-tags.png)

### Behaviour — Find by tags

The server lists every tagged item. The page chooses among them by tags, kind and text.

![Behaviour — Find by tags](diagrams/sequence-find-by-tags.png)

### Behaviour — A collection's rule reads a tag

The rule sees an event's tags. The public page does not.

![Behaviour — A collection's rule reads a tag](diagrams/sequence-rule-reads-tag.png)
