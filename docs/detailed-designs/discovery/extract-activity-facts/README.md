# Extract activity facts

## Overview

An adapter translates a publisher’s format into candidate event facts. The source format selects one parser for each new response.

## Description

`CalendarAdapter` reads explicit timed instances and interprets floating times in the source zone. `FeedAdapter` reads RSS or Atom. Its Ottawa path extracts an all-ages storytime and reserves the rest of the day for an unknown finish.

`SchemaAdapter` traverses JSON-LD event objects for scheduled events, prices and ages. `TorontoAdapter` checks response completeness before mapping all-ages swim and skate sessions to facility identifiers. `Facts.Make` applies shared validity checks.

**Implementation references** — [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs) · [IEventAdapter.cs](../../../../backend/src/Oggio.Application/Discovery/IEventAdapter.cs) · [Facts.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/Facts.cs) · [Program.cs](../../../../backend/src/Oggio.Discovery/Program.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-056`](../../../specs/L2.md#l2-056-adapters) | `L1-012` | Given iCalendar, when parsed, then CANCELLED, all-day and incomplete events are skipped, floating times use the source zone, and RRULEs are not expanded. |

<details>
<summary>L2-056: Adapters · Implemented in the spec baseline</summary>

1. Given iCalendar, when parsed, then CANCELLED, all-day and incomplete events are skipped, floating times use the source zone, and RRULEs are not expanded.
2. Given an Ottawa RSS item, when parsed, then only all-ages storytimes are kept. The end is the next local midnight, flagged `UnknownEnd`.
3. Given JSON-LD, when parsed, then only `@type` ending in "Event" with no `eventStatus` or `EventScheduled` is kept, with `offers.price` and `typicalAgeRange` read.
4. Given a Toronto drop-in response, when parsed, then only "Leisure Swim" and "Leisure Skate" with Age Min 0 and Age Max "None", a mapped numeric location ID, a single date and a matching weekday are kept.
5. Given a Toronto response where `success` is false or `total` differs from the record count, when parsed, then the whole response is rejected.

</details>

## Diagrams

### System context

Oggio interprets different publisher formats through a shared listing contract.

![System context — Extract activity facts](diagrams/c4-context.png)

### Containers

The Discovery job boundary contains `RefreshHandler`, `IEventAdapter`, `Facts` and `Program`.

![Containers — Extract activity facts](diagrams/c4-container.png)

### Components

`RefreshHandler` selects the parser by format. `Facts` validates each normalized occurrence.

![Components — Extract activity facts](diagrams/c4-component.png)

### Class structure

Each parser implements the same adapter interface and delegates fact checks to a common builder.

![Class structure — Extract activity facts](diagrams/class-structure.png)

### Behaviour — Parse a calendar

Only usable event occurrences reach the shared fact builder.

![Behaviour — Parse a calendar — Extract activity facts](diagrams/sequence-parse-a-calendar.png)

### Behaviour — Reject a partial Toronto feed

A truncated response leaves the previous snapshot intact.

![Behaviour — Reject a partial Toronto feed — Extract activity facts](diagrams/sequence-reject-a-partial-toronto-feed.png)
