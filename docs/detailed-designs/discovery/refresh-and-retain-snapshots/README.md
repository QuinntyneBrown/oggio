# Refresh and retain snapshots

## Overview

A snapshot holds one source’s last successful check and the facts needed for recommendations. Background refresh keeps publisher response times out of visitor requests.

## Description

Azure schedules the job at 10, 12, 16 and 21 UTC. `Verification.Due` applies two hours to empty or near-term feeds and 24 hours to distant ones. A snapshot never expires: `Verification.Merge` lists every event that has not ended, however long ago its source was read ([L2-370](../../../specs/L2.md#l2-370-events-stay-listed-until-they-end)).

**Keeping events listed.** A failed refresh leaves the last good snapshot in place, and its events stay on Today, in Ahead, in carousels and in Oggio Admin until they end. `Verification.Merge` still leaves out an event with uncertain hours, a passed audience limit, closed registration or no page evidence where its source needs it (`DetailChecks.Evidence`). The age of the source read, of a page check and of a schedule check decides nothing. `RefreshHandler` still refuses a publisher file generated 48 hours ago or more, because an old file cannot verify anything for today; the last good read stays and keeps its events listed. `FamilyAvailability` and `FamilyBackup` ask that a schedule check exists, not that it is recent. `FilmCatalogue` shows its films whenever it was last read. The age is shown instead: Find events says "Last checked", Admin Events says "Checked {date}" from `IListings.Upcoming`, and Sources still reports a source not read for 48 hours as stale. `DetailChecks.Fresh` remains for one purpose, deciding when the job fetches a page again.

The entry point creates a scope per source. `FeedStore.Put` replaces one row with the source, validators, check instant and listing facts. Raw bodies and descriptions stay transient. A source exception sets exit code 1 while the loop processes the remaining sources.

**Acceptance tests** — [KeepListedTests.cs](../../../../backend/tests/Oggio.Tests/KeepListedTests.cs) · [DiscoveryScheduleTests.cs](../../../../backend/tests/Oggio.Tests/DiscoveryScheduleTests.cs) · [admin-events-checked.spec.ts](../../../../frontend/e2e/specs/admin-events-checked.spec.ts)

**Implementation references** — [platform.bicep](../../../../infra/platform.bicep) · [Program.cs](../../../../backend/src/Oggio.Discovery/Program.cs) · [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs) · [FeedStore.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs) · [Verification.cs](../../../../backend/src/Oggio.Domain/Verification.cs) · [PoliteFetcher.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/PoliteFetcher.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-058`](../../../specs/L2.md#l2-058-scheduling) | `L1-012` | Given a snapshot that is empty or holds a listing starting within 48 hours, when the job runs less than 2 hours after the last check, then it reports "Not due". |
| [`L2-370`](../../../specs/L2.md#l2-370-events-stay-listed-until-they-end) | `L1-012` | Given a source last read 3 days ago that holds an event tomorrow, when events are listed anywhere, then the event is offered exactly as it was while the source was read daily. |
| [`L2-059`](../../../specs/L2.md#l2-059-minimal-storage-and-isolation) | `L1-012` | Given any fetch, when the snapshot is stored, then it holds only the source URL, check time, ETag, Last-Modified and the listing facts. Descriptions and raw payloads are absent. |

<details>
<summary>L2-058: Scheduling · Implemented</summary>

1. Given a snapshot that is empty or holds a listing starting within 48 hours, when the job runs less than 2 hours after the last check, then it reports "Not due".
2. Given a snapshot with only distant listings, when the job runs less than 24 hours after the last check, then it reports "Not due".
3. No surface hides an event because of how long ago its source was checked or generated (L2-370). Removed and unapproved sources are excluded everywhere.
4. Given Azure, when deployed, then the job runs at 10, 12, 16 and 21 UTC with a 480 s replica timeout.

</details>

<details>
<summary>L2-059: Minimal storage and isolation · Implemented in the spec baseline</summary>

1. Given any fetch, when the snapshot is stored, then it holds only the source URL, check time, ETag, Last-Modified and the listing facts. Descriptions and raw payloads are absent.
2. Given one source throws, when the job runs, then the other sources are still processed and the process exits with code 1.

</details>

## Diagrams

### System context

The operator schedules independent checks for each public source.

![System context — Refresh and retain snapshots](diagrams/c4-context.png)

### Containers

The feature spans the hosting platform, the discovery job and relational storage. Feed rows retain public observations.

![Containers — Refresh and retain snapshots](diagrams/c4-container.png)

### Components

`RefreshHandler` tests whether a source is due before asking `PoliteFetcher` to contact the host.

![Components — Refresh and retain snapshots](diagrams/c4-component.png)

### Class structure

The snapshot timestamp drives refresh eligibility. Nothing expires at read time.

![Class structure — Refresh and retain snapshots](diagrams/class-structure.png)

### Behaviour — Schedule a recheck

The due decision precedes any publisher access.

![Behaviour — Schedule a recheck — Refresh and retain snapshots](diagrams/sequence-schedule-a-recheck.png)

### Behaviour — Store one snapshot

A failed refresh preserves the previous source row and permits the next iteration.

![Behaviour — Store one snapshot — Refresh and retain snapshots](diagrams/sequence-store-one-snapshot.png)
