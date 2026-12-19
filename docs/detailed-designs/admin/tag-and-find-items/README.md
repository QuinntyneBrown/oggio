# Tag and find items

**Status:** Built in [#724](https://github.com/QuinntyneBrown/oggio/issues/724). Managing tags and their colours are built in [#756](https://github.com/QuinntyneBrown/oggio/issues/756).

## Overview

Staff can label an event, a restaurant or a film with words of their own, such as "Date Night" or "18+", and find things by those labels. Tags are kept beside the items in one table, so no event, restaurant or film record changes and a refresh never removes them. Only the Admin API reads or writes them.

**tag** — free text of 1 to 60 characters on one line, the same tag whatever its letter case
**item** — one event, restaurant or film, named by its kind and its ID
**key** — a tag in lower case, which decides whether two tags are the same
**label** — a tag as it was first typed, which is what staff see
**style** — a tag's colour and what it means, kept by key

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

`TagStyles` has one row per key with the colour, what the tag means, who changed it and when. A key with no row is Sand with no meaning. Its rows are not tied to items: a style outlives the last item that carries the tag, so a tag used again comes back in its colour, and only deleting the tag forgets it. Every change to a style bumps the same `item-tags` revision.

`Listing.Tags` already exists and holds the labels a publisher gives an event while it is read. It is unrelated, is never stored and is not renamed.

### Admin API

| Endpoint | Purpose |
|---|---|
| `GET /api/admin/tags` | Every tag in use with its count of events, restaurants and films |
| `PUT /api/admin/tags/{kind}/{id}` | Replaces the tags of one item |
| `GET /api/admin/tags/items?tag=&match=&without=` | Events, restaurants and films that carry the tags |
| `POST /api/admin/tags/rename` | Renames a tag on every item, and merges it into a tag already in use (L2-399) |
| `POST /api/admin/tags/delete` | Takes a tag off every item and forgets its style (L2-399) |
| `PUT /api/admin/tags/styles` | Sets a tag's colour and what it means (L2-400) |

`GET /api/admin/tags` gives each tag in use with `colour`, `meaning`, `addedBy` and `addedAt`, from the first row that carries it. `rename` takes `{ "from": "Date night", "to": "Date Night" }`; `delete` takes `{ "tag": "Expensive" }`; `styles` takes `{ "tag": "Date Night", "colour": "rose", "meaning": "…" }`. A tag travels in the body, not the path, because it may hold `/`, `+` or `?`. Each answers with every tag in use, so the page redraws from one reply.

| Outcome of a change to a tag | Result |
|---|---|
| Done | 200 with every tag in use |
| A new name breaks a rule, an unknown colour, or a meaning over 200 characters | 400 with the message |
| No item carries the tag | 404, "Nobody uses “{tag}” any more." |

A rename is one save, so one transaction, in `ItemTagStore.Rename`: rows of items that already carry the new key are deleted, the rest move to the new key and to the label of that key when one is in use, and the style of the old key moves to the new one when the new one has none. A rename that changes only letter case keeps the key and rewrites every label. A merge is a rename to a tag in use. A delete removes every row of the key and its style. A moved row keeps who first added it and when, so "Made by" does not change. The editor is recorded in the `item-tags` revision and in `UpdatedBy` of the style. No transaction is opened by hand: SQL Server retries on failure, which refuses one.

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

### Tag from a row

Each row of the Events list has a line under the event with its first tags (`og-tag-list`) and a button "Add tags" or "Edit tags", named "… for {title}" and kept outside the row's link (L2-406). `Events.tagging` holds the one event whose field is open. Choosing the button opens `ItemTags` in that row with the tags the list already holds, so nothing is read, and puts the focus in its box; "Done" closes it and puts the focus back on the button.

When `ItemTags` emits `saved`, `Events.retag` writes the stored tags into that event's facts in `EventList.source` with `resource.update`. The list is not read again, so the search, tab, filters, query, sort, shown rows and scroll position stay, and the row, the counts of the Tags filter and any `tag` query see the new tags at once. A failed save is handled by `ItemTags` as everywhere else. The blank rows of `og-load-state` carry a line for tags, so the list does not jump when it loads.

Tagging several chosen events in one step is left out: the field in each row covers tagging one event after another in a single pass.

**Mocks** — [Field open in a row](../../../mocks/pages/admin-events/row-tags.html) · [Failed save](../../../mocks/pages/admin-events/row-tags-failed.html)

### Colours

The six colours are tokens of the design system, `--color-tag-{sand,sun,leaf,sky,rose,ink}-bg` and `-fg`, checked at 4.5:1 in both themes. `og-tag-list`, `og-tag-input` and `og-tag-filter` draw a tag through one `og-tag` chip that reads its colour and meaning from the `TAG_STYLES` injection token of `@oggio/components`. By default it holds nothing, so every tag is Sand. Admin provides it from `TagCatalogue`, which reads `GET /api/admin/tags` once and again after every change, so no component asks for a style per tag and no call site changes. A meaning becomes the chip's `title`.

### Filters

`og-tag-filter` holds must-have tags, leave-out tags and "All of them" or "Any of them". `TagFilter.matches(tags)` is the one function the lists call.

- **Events** writes the filter into the query as `tag` conditions, so Filters and Query stay the same search.
- **Restaurants** and **Film feed** filter their rows on the device and keep `tags`, `notTags` and `match` in the address, as Restaurants keeps area and cuisine.

### The Tags page

`/tags` reads every tagged item once from `GET /api/admin/tags/items`. The page applies the tags, the match, the kinds and the text on the device, so a change to an item's tags shows in the results and the counts at once. The endpoint still takes `tag`, `match` and `without` for other callers. "Edit as query" turns the choice into `tag` conditions and runs the picker language over rows of all three kinds, where a restaurant's or a film's unknown facts are null. Each result links to the event's details, the restaurant's form or Film feed.

### Manage tags

"Manage tags" is a tab of `/tags`, kept in the address as `tab=manage`. `ManageTags` lists `TagCatalogue`'s tags and sorts and narrows them on the device. Its three dialogs use `og-dialog`: `TagEditDialog` saves a new name through `rename` first and then the style through `styles`, and says before saving when the new name is a tag in use; `TagMergeDialog` calls `rename` with the chosen tag; `TagDeleteDialog` calls `delete`. After each, `TagCatalogue` reloads and the toast says what changed. Choosing a tag's chip opens "Find by tag" with that tag.

There is no "New tag" and no unused count: a tag exists while an item carries it, and an editor makes one in the Tags field.

**Mocks** — [Manage tags](../../../mocks/pages/admin-tags/manage.html) · [Edit](../../../mocks/pages/admin-tags/edit-tag.html) · [Rename that merges](../../../mocks/pages/admin-tags/edit-tag-merge.html) · [Invalid name](../../../mocks/pages/admin-tags/edit-tag-invalid.html) · [Failed save](../../../mocks/pages/admin-tags/edit-tag-failed.html) · [Merge](../../../mocks/pages/admin-tags/merge-tag.html) · [Delete](../../../mocks/pages/admin-tags/delete-tag.html) · [No match](../../../mocks/pages/admin-tags/manage-no-match.html)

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
| [`L2-398`](../../../specs/L2.md#l2-398-manage-tags) | `L1-040` | One tab shall list every tag with how many events, restaurants and films carry it and who first added it. |
| [`L2-399`](../../../specs/L2.md#l2-399-rename-merge-and-delete-a-tag-everywhere) | `L1-040` | Staff shall rename, merge and delete a tag on every item at once. |
| [`L2-400`](../../../specs/L2.md#l2-400-tag-colours-and-what-a-tag-means) | `L1-040` | A tag shall have a colour and a meaning, shown wherever Admin shows it. |
| [`L2-406`](../../../specs/L2.md#l2-406-tag-events-from-the-events-list) | `L1-040` | Staff shall add and remove an event's tags from its row of the Events list, keeping the list as it was. |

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

### Behaviour — Rename a tag everywhere

A rename moves every row in one transaction, merges into a tag in use and keeps the style.

![Behaviour — Rename a tag everywhere](diagrams/sequence-rename-tag.png)

### Behaviour — Tag an event from its row

An editor tags one event after another from the Events list. The saved tags go into the list the page already holds, so nothing is read again and the list keeps its place.

![Behaviour — Tag an event from its row](diagrams/sequence-tag-from-a-row.png)
