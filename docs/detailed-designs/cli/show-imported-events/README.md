# Show imported events in the catalogue

## Overview

Oggio families see eligible imported events through the same catalogue as calendar events. A publisher snapshot records the last successful calendar check. An imported block records facts supplied by an operator at their original observation time. Separating these observations lets the catalogue change without advancing the publisher's refresh schedule.

## Description

**Storage boundary.** The proposed migration extends [FeedRow](../../../../backend/src/Oggio.Infrastructure/FeedRow.cs) in `Feeds` on SQLite and Azure SQL. It also creates the [destination source directory](../preview-an-import/README.md#description). The table keeps one row per source key. Existing rows retain their publisher data.

| Column | Ownership and meaning |
|---|---|
| `Id` | Existing `FeedStore.Id` of the absolute calendar URL. The stored URL confirms the key on read. |
| `Data`, `CheckedAt`, `Health` | Discovery owns the publisher snapshot, last successful check and health history. A row created by import starts with the JSON literal `null` in `Data` and no publisher check or health. |
| `Imported` | Proposed nullable JSON collection of accepted blocks. Each contains its own source, observation times and listing facts. Absence means no imported changes. |
| `Revision` | Proposed concurrency token. Each existing row receives a distinct GUID during migration. Every feed mutation changes this token in the same transaction. |

[Import](../import-events/README.md) writes only accepted additions and replacements into `Imported` alongside any retained imported occurrences. It preserves `Data`, including displaced publisher facts and validators. No import calls `FeedStore.Put` or `FeedHealth.Success`. `FeedStore.Find` continues to expose publisher state to [RefreshHandler](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs). A row created by import alone therefore remains due for its first scheduled fetch.

**Address changes.** `EffectiveFeed` resolves a former URL to its current identity before comparison. It uses the current publisher snapshot when present, otherwise the previous address's publisher snapshot. An import-only row does not suppress this fallback. Imported blocks from both keys combine under the current identity. The first write after a move consolidates the imported blocks under the current key and clears the former blocks in the same transaction. A guarded update checks both revisions. A complete refresh clears imported blocks for both keys. A later read never revives superseded facts from the former address.

**Catalogue reads.** [PublicCalendarIndex](../../../../backend/src/Oggio.Infrastructure/Discovery/PublicCalendarIndex.cs) compares one revision for each source every 30 seconds while in use. It combines the row's check time and `Revision` with those of its former address. `FeedStore.ReadInventory` supplies them and loads only the sources that changed, including import-only rows and rows with stale publisher dates. Revocation removes the source on the next check. The index keeps every approved source, whatever its age. Picks apply the 48-hour limit. [Find events](../../explore/find-events/README.md) shows everything until it ends.

`EffectiveFeed` selects one occurrence per source before freshness filtering. An accepted replacement shadows its publisher copy even after the replacement expires. The reader materializes a separate [FeedSnapshot](../../../../backend/src/Oggio.Domain/FeedSnapshot.cs) for each surviving observation block. Each retains its original `CheckedAt` and `GeneratedAt`. A single source can supply several blocks. The cache groups blocks by source instead of overwriting one block with another.

[Verification.Merge](../../../../backend/src/Oggio.Domain/Verification.cs) checks both the observation and the earlier of generation and check time. Its 48-hour limit excludes evidence exactly at expiry. The catalogue also applies registration, venue, availability and audience checks and preserves the normal attribution path. It counts independent hosts only after merging eligible sources. The destination supplies credit and terms. Import time never substitutes for `VerifiedAt`.

For a linked calendar the transfer projection extracts the matching page attempt and audience expiry from `DetailChecks` into `DetailCheckedAt` and `AudienceUntil`. The catalogue checks both bounds without restoring HTTP validators. A source that requires page evidence cannot publish an imported listing with missing evidence. The cache takes the earliest remaining expiry across blocks and page limits. For example, a 49-hour-old listing stays expired beside a two-hour-old listing from the same source.

**Local publication.** The production catalogue extends its read allowlist only with explicitly approved local sources from `TransferSources`. For those sources it reads imported blocks alone. [Registry.Load](../../../../backend/src/Oggio.Application/Discovery/Registry.cs) retains its existing production exclusion for scheduled adapters. The read grant never registers a crawler. The separate [public subscription exporter](../../../../backend/src/Oggio.Application/Discovery/CalendarExport.cs) keeps its existing publisher-specific source and provenance checks.

**Refresh.** A complete successful publisher response replaces `Data` and retires the corresponding imported blocks atomically. A valid unchanged response applies only to the previously fetched publisher snapshot. It cannot confirm imported facts. A complete revalidation restores the publisher snapshot as authoritative. A failed fetch retains both prior stores under their existing expiry limits. Partial linked-page passes retain imported facts for unresolved pages and retire only the facts covered by successful observations. A complete later pass handles omissions.

The refresh path compares the revision observed before fetching with the current revision under the write transaction. A concurrent import invalidates a stale refresh write. The next pass reads the latest state. Health-only failure recording preserves `Imported`. The [registration and refresh design](../../discovery/refresh-and-retain-snapshots/README.md) still governs discovery cadence.

**Deployment and checks.** The existing migration process adds the columns, initializes revisions, populates source policy and provisions the transfer views and procedure. All API and discovery instances adopt revision-aware reads and writes before production transfer permissions become active. The CLI rejects an incompatible destination schema. Disabling write access stops further imports without deleting the retained publisher data.

Integration checks warm two catalogue caches before importing, then read both after expiry. They cover an unchanged publisher timestamp, a revoked local publication grant, an absent publisher snapshot, mixed evidence ages, a failed fetch and a complete refresh that omits an imported occurrence.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-264`](../../../specs/L2.md#l2-264-discovery-and-catalogue-integration) | `L1-029` | Given imported listings, when read after normal catalogue cache expiry, then eligible sources participate in the same verification, attribution, deduplication and freshness rules as discovered events. Explicitly approved local sources must be readable in production without enabling scheduled local adapters. |

<details>
<summary>L2-264: Discovery and catalogue integration · Implemented</summary>

1. Given imported listings, when read after normal catalogue cache expiry, then eligible sources participate in the same verification, attribution, deduplication and freshness rules as discovered events. Explicitly approved local sources must be readable in production without enabling scheduled local adapters.
2. Given an old or mixed-age snapshot, when merged, then retain the original freshness evidence for each listing. Import time and newer checks of other listings must never refresh stale facts, create verification, count as a successful fetch or postpone a due refresh.
3. Given a source refreshed after import, when a complete successful publisher snapshot omits an imported event, then the refreshed snapshot replaces the source and that event disappears from that source. A failed refresh preserves the prior snapshot subject to normal expiry.

</details>

## Diagrams

### System context

An operator supplies facts while publishers supply calendar observations. Families see only the eligible catalogue.

![System context — Show imported events in the catalogue](diagrams/c4-context.png)

### Containers

The command and discovery job share a database. The API detects changes through revisions on its next catalogue check.

![Containers — Show imported events in the catalogue](diagrams/c4-container.png)

### Components

The index loads changed source blocks through the feed store. Discovery reads its own publisher history for rechecks.

![Components — Show imported events in the catalogue](diagrams/c4-component.png)

### Class structure

Source revisions describe change. Observation times describe freshness. A single row can contribute several independently dated blocks.

![Class structure — Show imported events in the catalogue](diagrams/class-structure.png)

### Read imported occurrences

A changed revision reloads a source even when discovery has made no new check. Each block expires on its own schedule.

![Read imported occurrences — Show imported events in the catalogue](diagrams/sequence-read.png)

### Refresh the publisher calendar

A complete publisher check retires the imported blocks. A failure leaves their existing evidence intact.

![Refresh the publisher calendar — Show imported events in the catalogue](diagrams/sequence-refresh.png)
