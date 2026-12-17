# Order outings by price and occasion

## Overview

Find outings lists every outing that fits the household in the next 7 or 30 days. The "Sort by" control decides the order of that list. Four orders exist today: Variety, One per day, Soonest and Closest.

This feature adds four orders. Two order by the published price, in either direction. Two order by occasion, in either direction. An occasion order places rare, bigger events such as a festival concert ahead of everyday drop-ins such as a leisure swim.

An **occasion score** is a whole number computed for each outing from its own listing facts by fixed rules. A **session** is one dated occurrence of an outing. An **activity** is the name shared by repeated sessions, as "Variety" already groups them.

Ordering runs on the device in the search worker. It uses the listings already loaded. It makes no network request and sends no search text or score anywhere.

## Description

`SearchFilters.sort` (`intent.ts`) carries the chosen order as a string. The feature adds four values: `price-high`, `price-low`, `memorable` and `casual`. The existing values `variety`, `daily`, `time` and `near` keep their behaviour.

`sortOrders` (`intent.ts`, proposed) is the single list of orders. Each entry holds the value, the label and a `household` flag. `Discover` renders the "Sort by" options and the collapsed summary line from this list. "Closest" is the one entry with `household` set, because only Ahead knows where home is. [Explore](../../explore/find-events/README.md) leaves it out.

| Value | Label |
|---|---|
| `price-high` | Highest price |
| `price-low` | Lowest price |
| `memorable` | Memorable |
| `casual` | Casual |

`occasionScore` (`occasion.ts`, proposed) is a pure function. It takes the folded title and category, the outing's topics, its price and the session count of its activity. It returns the score defined in `L2-111`: rarity (0 to 3), plus 3 for an occasion word, plus 2 for a Shows, Music or Community topic, plus 1 for a price above $0, minus 3 for a routine word. Word lists are folded once at module load. Matching uses whole words on text passed through `fold`, so accents and capitals do not matter and "classical" does not match "class".

`EventIndex` (`event-index.ts`) computes the score once per outing in its constructor. It first counts sessions per activity across every loaded outing with the existing `activity` key. It then stores `occasion` on each indexed record. A filter therefore never changes an outing's rarity.

`EventIndex.search` filters as before, then orders the hits with one comparator chosen from the sort value:

| Sort | Primary key | Tie-break |
|---|---|---|
| `price-high` | Paid price descending, then unknown price, then free | Earlier start |
| `price-low` | Price ascending, unknown price last | Earlier start |
| `memorable` | Occasion score descending | Earlier start |
| `casual` | Occasion score ascending | Earlier start |

A free outing has price 0. An outing with no published price sorts after every paid outing with a published price in both orders and never among the free ones: before them in `price-high`, after them in `price-low`. Public feeds often publish only whether an outing is free, so an unknown price is usually a paid one. Hits arrive in start order from the API, and `Array.prototype.sort` is stable, so equal keys keep a deterministic order.

Daily selection from the query ("one each day") and on-device AI priorities already apply only when the sort is `variety`. The new orders inherit that rule without a change to `Discover.result` or `CalendarToolbox`.

`Discover` (`discover.ts`, `discover.html`) changes in two places. The select iterates `sortOrders`. `activeFilters` adds the label of any order other than `variety`. `reset` already returns the sort to `variety` through `emptyFilters`.

The sort costs one pass to score at index time and one `O(n log n)` sort per search. Both run in the worker, or in the same code on the main thread when a worker is unavailable.

**Implementation references** — [intent.ts](../../../../frontend/projects/forecast/src/lib/search/intent.ts) · [event-index.ts](../../../../frontend/projects/forecast/src/lib/search/event-index.ts) · [discover.ts](../../../../frontend/projects/forecast/src/lib/discover/discover.ts) · [discover.html](../../../../frontend/projects/forecast/src/lib/discover/discover.html) · [search-engine.ts](../../../../frontend/projects/forecast/src/lib/search/search-engine.ts)

### Delivery slices

1. Price orders in `EventIndex.search`, with unit tests.
2. `occasionScore` and the occasion orders in `EventIndex`, with unit tests.
3. `sortOrders`, the select options and the summary line in `Discover`, with component and browser tests.
4. User documentation and test plan.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-110`](../../../specs/L2.md#l2-110-order-outings-by-price) | `L1-009` | The "Sort by" control in Find outings shall offer "Highest price" and "Lowest price". Outings with no published price shall follow every paid outing with a published price and never be listed among the free outings. Equal prices shall list the earlier start first. |
| [`L2-111`](../../../specs/L2.md#l2-111-order-outings-from-memorable-to-casual) | `L1-009` | The "Sort by" control shall offer "Memorable" and "Casual". Each outing shall receive an occasion score from its own listing facts by fixed rules on the device. Equal scores shall list the earlier start first. |

## Diagrams

### System context

The household member orders outings inside Oggio. No external system takes part in ordering.

![System context — Order outings by price and occasion](diagrams/c4-context.png)

### Containers

The web app loads listings from the API once per period. The search worker inside the browser holds the index and orders the results.

![Containers — Order outings by price and occasion](diagrams/c4-container.png)

### Components

`Discover` owns the filters. `SearchEngine` passes each request to `EventIndex`, which reads the stored occasion score.

![Components — Order outings by price and occasion](diagrams/c4-component.png)

### Class structure

`SearchFilters.sort` selects the comparator. Each indexed record carries the `occasion` value computed at index time.

![Class structure — Order outings by price and occasion](diagrams/class-structure.png)

### Behaviour — Choose a sort order

The index scores every outing once. A change of order re-runs the local search and makes no API call.

![Behaviour — Choose a sort order — Order outings by price and occasion](diagrams/sequence-choose-a-sort-order.png)
