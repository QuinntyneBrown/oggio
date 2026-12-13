# Open an original listing

## Overview

A listing is the publisher’s page for an activity. The visitor follows it to check the latest details with the organizer.

## Description

`Facts.Make` validates HTTP or HTTPS destinations before ranking. `EventCard` binds the URL to a native anchor with `target="_blank"` and `rel="noopener noreferrer"`. The design adds the title to the accessible name and uses the specified link text.

A sample card omits external navigation. Loading a real card causes no prefetch. Only explicit activation opens the publisher.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [sample](../../../mocks/pages/today/sample.html) · [edge](../../../mocks/pages/today/edge.html) |

**Implementation references** — [event-card.ts](../../../../frontend/projects/components/src/lib/event-card/event-card.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-039`](../../../specs/L2.md#l2-039-listing-link) | `L1-008` | Given any pick, when "See the listing ↗" renders, then it is an `<a>` to the listing's http(s) URL with `target="_blank"` and `rel="noopener noreferrer"`, and its accessible name includes the pick title. |

<details>
<summary>L2-039: Listing link · Implemented in the spec baseline</summary>

1. Given any pick, when "See the listing ↗" renders, then it is an `<a>` to the listing's http(s) URL with `target="_blank"` and `rel="noopener noreferrer"`, and its accessible name includes the pick title.

</details>

## Diagrams

### System context

The visitor decides when to leave Oggio for a publisher’s page.

![System context — Open an original listing](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and browser services.

![Containers — Open an original listing](diagrams/c4-container.png)

### Components

`EventCard` hands the validated destination to the browser on activation.

![Components — Open an original listing](diagrams/c4-component.png)

### Class structure

A native link isolates the destination from the originating tab.

![Class structure — Open an original listing](diagrams/class-structure.png)

### Behaviour — Follow the listing

The browser isolates the new tab and omits the referring page.

![Behaviour — Follow the listing — Open an original listing](diagrams/sequence-follow-the-listing.png)
