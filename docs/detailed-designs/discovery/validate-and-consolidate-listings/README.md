# Validate and consolidate listings

## Overview

Several calendars can publish the same event. Oggio keeps a single occurrence and counts independent publishers that agree on the finish.

## Description

`Facts.Make` resolves relative URLs, validates coordinates and rejects missing facts, unsafe links or an invalid duration. `Verification.Key` ignores case and collapses whitespace in both title and venue so duplicate sessions count once.

`FeedStore.Read` calls `Verification.Merge` over decoded snapshots. The grouping key combines normalized title, start and venue. The most recently verified item supplies display facts. Only distinct hosts with its end time contribute to confidence.

**Implementation references** — [IEventAdapter.cs](../../../../backend/src/Oggio.Application/Discovery/IEventAdapter.cs) · [Facts.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/Facts.cs) · [FeedStore.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs) · [Verification.cs](../../../../backend/src/Oggio.Domain/Verification.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-057`](../../../specs/L2.md#l2-057-fact-validation-and-de-duplication) | `L1-012` | Given a listing with no name, venue, start or end, with end ≤ start, or lasting more than 1 day, when built, then it is dropped. |

<details>
<summary>L2-057: Fact validation and de-duplication · Implemented in the spec baseline</summary>

1. Given a listing with no name, venue, start or end, with end ≤ start, or lasting more than 1 day, when built, then it is dropped.
2. Given a URL with userinfo or a non-http(s) scheme, when built, then it is dropped. Relative URLs are resolved against the source.
3. Given the same title, start and venue (case and spacing ignored) from two feeds, when merged, then one listing remains, `Sources` counts distinct hosts with the same end, and the most recently verified copy is kept.

</details>

## Diagrams

### System context

Oggio combines independent observations of one event before presenting it to families.

![System context — Validate and consolidate listings](diagrams/c4-context.png)

### Containers

The feature spans the discovery job, the HTTP API and relational storage. Feed rows retain public observations.

![Containers — Validate and consolidate listings](diagrams/c4-container.png)

### Components

`Facts` checks individual records during ingestion. `Verification` merges observations when `FeedStore` reads them.

![Components — Validate and consolidate listings](diagrams/c4-component.png)

### Class structure

Matching occurrences retain one set of facts and a count of agreeing hosts.

![Class structure — Validate and consolidate listings](diagrams/class-structure.png)

### Behaviour — Validate a record

Invalid records drop out before the next snapshot is assembled.

![Behaviour — Validate a record — Validate and consolidate listings](diagrams/sequence-validate-a-record.png)

### Behaviour — Merge observations

Two feeds from one host contribute a single vote.

![Behaviour — Merge observations — Validate and consolidate listings](diagrams/sequence-merge-observations.png)
