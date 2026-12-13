# Verify listings by recheck

## Overview

Verification is a second observation of the same event facts. A newly found event can appear in Ahead before it qualifies for Today.

## Description

`RefreshHandler` reuses prior listings on HTTP 304. For a changed feed it parses new records. `Verification.Check` compares canonical title, start, venue and end against the previous snapshot.

A match receives the current check instant. A first sighting or changed end clears verification. `FeedStore.Put` persists the complete replacement so the next run compares consecutive observations.

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Discovery/Program.cs) · [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs) · [FeedStore.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs) · [PoliteFetcher.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/PoliteFetcher.cs) · [Verification.cs](../../../../backend/src/Oggio.Domain/Verification.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-051`](../../../specs/L2.md#l2-051-verification-by-recheck) | `L1-011` | Given a first sighting of a listing, when stored, then it is unverified, eligible for Ahead and ineligible for Today. |

<details>
<summary>L2-051: Verification by recheck · Implemented in the spec baseline</summary>

1. Given a first sighting of a listing, when stored, then it is unverified, eligible for Ahead and ineligible for Today.
2. Given a later fetch, or an HTTP 304, with the same title, start, venue and end, when stored, then `VerifiedAt` is set to the fetch time.
3. Given a later fetch where the end changed, when stored, then the listing is unverified again.

</details>

## Diagrams

### System context

A scheduled check supplies the evidence required before an outing appears on Today.

![System context — Verify listings by recheck](diagrams/c4-context.png)

### Containers

The feature spans the discovery job and relational storage. Feed rows retain public observations.

![Containers — Verify listings by recheck](diagrams/c4-container.png)

### Components

`RefreshHandler` combines a prior snapshot with the conditional fetch result before calling `Verification.Check`.

![Components — Verify listings by recheck](diagrams/c4-component.png)

### Class structure

The check compares consecutive snapshots and updates the verification timestamp.

![Class structure — Verify listings by recheck](diagrams/class-structure.png)

### Behaviour — Compare two observations

A 304 reuses the facts but still advances the evidence timestamp.

![Behaviour — Compare two observations — Verify listings by recheck](diagrams/sequence-compare-two-observations.png)
