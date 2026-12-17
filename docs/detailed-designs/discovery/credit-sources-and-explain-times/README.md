# Credit sources and explain times

## Overview

Attribution identifies the provider of a listing and its location data. A missing end time changes both the visible caption and the time reserved for an outing.

## Description

`FeedAdapter` extracts event times from the event itself. For supported Ottawa entries without an end, it sets `UnknownEnd` and reserves through local midnight. `Ranking.ForDay` formats the start with the unlisted-end suffix. On Explore, [AreaEvents.cs](../../../../backend/src/Oggio.Application/Areas/AreaEvents.cs) adds what to check when sources disagree about the start or a holiday may close the library.

`EventCard` links the Ottawa licence and OpenStreetMap credit for library events. Toronto facility links receive the Toronto licence. The [source inventory](../../../sources.md) records enabled calendars, exclusions and licence coverage alongside registry changes.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [edge](../../../mocks/pages/today/edge.html) |

**Implementation references** — [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts) · [event-card.ts](../../../../frontend/projects/components/src/lib/event-card/event-card.ts) · [Program.cs](../../../../backend/src/Oggio.Discovery/Program.cs) · [Registry.cs](../../../../backend/src/Oggio.Discovery/Registry.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-061`](../../../specs/L2.md#l2-061-attribution-on-cards) | `L1-013` | Given an Ottawa library pick, when shown, then the card links to the Open Government Licence – City of Ottawa and credits © OpenStreetMap contributors. |
| [`L2-062`](../../../specs/L2.md#l2-062-honest-times) | `L1-013` | Given a listing without a published end, when shown, then the time reads "{start} · end unlisted" and the rest of that local day is blocked for planning. |
| [`L2-063`](../../../specs/L2.md#l2-063-source-documentation) | `L1-013` | Given any enabled registry entry, when `docs/sources.md` is reviewed, then it names the source, its licence, its coverage and its exclusions. |

<details>
<summary>L2-061: Attribution on cards · Implemented in the spec baseline</summary>

1. Given an Ottawa library pick, when shown, then the card links to the Open Government Licence – City of Ottawa and credits © OpenStreetMap contributors.
2. Given a toronto.ca pick, when shown, then the card links to the Open Government Licence – Toronto.

</details>

<details>
<summary>L2-062: Honest times · Implemented in the spec baseline</summary>

1. Given a listing without a published end, when shown, then the time reads "{start} · end unlisted" and the rest of that local day is blocked for planning.
2. Given an RSS item with only a publication date, when parsed, then no listing is created from it.
3. Given an event with a date and no start time, when shown, then the time reads "Date only · check start time" and a search for a time of day leaves it out.
4. Given an event on Explore whose sources disagree about when it starts, when shown, then the time ends with "check start time". Given one at a library that a holiday may close, then it ends with "check opening hours". Today and Ahead leave that library event out.

</details>

<details>
<summary>L2-063: Source documentation · Implemented in the spec baseline</summary>

1. Given any enabled registry entry, when `docs/sources.md` is reviewed, then it names the source, its licence, its coverage and its exclusions.

</details>

## Diagrams

### System context

Families see both the source of event information and any uncertainty about its timing.

![System context — Credit sources and explain times](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, browser services and the discovery job.

![Containers — Credit sources and explain times](diagrams/c4-container.png)

### Components

`EventCard` chooses credits from the source destination. The registry supplies the inventory for licence review.

![Components — Credit sources and explain times](diagrams/c4-component.png)

### Class structure

The card uses a validated destination to select the applicable credit.

![Class structure — Credit sources and explain times](diagrams/class-structure.png)

### Behaviour — Display an attributed listing

The end-time suffix and licence follow the selected listing through the card.

![Behaviour — Display an attributed listing — Credit sources and explain times](diagrams/sequence-display-an-attributed-listing.png)

### Behaviour — Review source coverage

A registry review pairs every enabled host with its published coverage and exclusions.

![Behaviour — Review source coverage — Credit sources and explain times](diagrams/sequence-review-source-coverage.png)
