# Refresh and retain snapshots

## Overview

A snapshot holds one calendar’s last successful check and the facts needed for recommendations. Background refresh keeps publisher response times out of visitor requests.

## Description

Azure schedules the job at 10, 12, 16 and 21 UTC. `Verification.Due` applies two hours to empty or near-term feeds and 24 hours to distant ones. `Verification.Merge` excludes snapshots older than 48 hours at read time.

The entry point creates a scope per source. `FeedStore.Put` replaces one row with the source, validators, check instant and listing facts. Raw bodies and descriptions stay transient. A source exception sets exit code 1 while the loop processes the remaining sources.

**Implementation references** — [platform.bicep](../../../../infra/platform.bicep) · [Program.cs](../../../../backend/src/Oggio.Discovery/Program.cs) · [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs) · [FeedStore.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs) · [Verification.cs](../../../../backend/src/Oggio.Domain/Verification.cs) · [PoliteFetcher.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/PoliteFetcher.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-058`](../../../specs/L2.md#l2-058-scheduling-and-staleness) | `L1-012` | Given a snapshot that is empty or holds a listing starting within 48 hours, when the job runs less than 2 hours after the last check, then it reports "Not due". |
| [`L2-059`](../../../specs/L2.md#l2-059-minimal-storage-and-isolation) | `L1-012` | Given any fetch, when the snapshot is stored, then it holds only the source URL, check time, ETag, Last-Modified and the listing facts. Descriptions and raw payloads are absent. |

<details>
<summary>L2-058: Scheduling and staleness · Implemented in the spec baseline</summary>

1. Given a snapshot that is empty or holds a listing starting within 48 hours, when the job runs less than 2 hours after the last check, then it reports "Not due".
2. Given a snapshot with only distant listings, when the job runs less than 24 hours after the last check, then it reports "Not due".
3. Given a snapshot older than 48 hours, when listings are merged for ranking, then its listings are excluded.
4. Given Azure, when deployed, then the job runs at 10, 12, 16 and 21 UTC with a 480 s replica timeout.

</details>

<details>
<summary>L2-059: Minimal storage and isolation · Implemented in the spec baseline</summary>

1. Given any fetch, when the snapshot is stored, then it holds only the source URL, check time, ETag, Last-Modified and the listing facts. Descriptions and raw payloads are absent.
2. Given one source throws, when the job runs, then the other sources are still processed and the process exits with code 1.

</details>

## Diagrams

### System context

The operator schedules independent checks for each public calendar.

![System context — Refresh and retain snapshots](diagrams/c4-context.png)

### Containers

The feature spans the hosting platform, the discovery job and relational storage. Feed rows retain public observations.

![Containers — Refresh and retain snapshots](diagrams/c4-container.png)

### Components

`RefreshHandler` tests whether a source is due before asking `PoliteFetcher` to contact the host.

![Components — Refresh and retain snapshots](diagrams/c4-component.png)

### Class structure

The snapshot timestamp drives refresh eligibility and the separate read-time expiry check.

![Class structure — Refresh and retain snapshots](diagrams/class-structure.png)

### Behaviour — Schedule a recheck

The due decision precedes any publisher access.

![Behaviour — Schedule a recheck — Refresh and retain snapshots](diagrams/sequence-schedule-a-recheck.png)

### Behaviour — Store one snapshot

A failed refresh preserves the previous source row and permits the next iteration.

![Behaviour — Store one snapshot — Refresh and retain snapshots](diagrams/sequence-store-one-snapshot.png)
