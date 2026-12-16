# Export all events

## Overview

An operator exports calendar events from one Oggio database to a local JSON file. A feed groups listings from one calendar URL. A listing describes one occurrence at a venue and time. The file preserves evidence from separate feeds even when families see a single event.

## Description

```text
og events export --local --output events.json
og events export --production --output production.json --json
```

**Selection.** The proposed `ExportEvents` command accepts exactly one environment and one output path. [Target selection and permissions](../preview-an-import/README.md#description) apply before a database read. A missing local database fails the command. The tool never creates an empty database as a side effect of export.

**Read boundary.** `TransferReader` opens one read transaction on the existing database. SQLite uses a deferred read transaction. Azure SQL uses snapshot isolation, enabled at deployment. Failure to obtain a consistent view stops export. The transaction covers source metadata and the entire scan in `Feeds.Id` order.

[FeedStore.ReadInventory](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs) filters calendars and merges listings for families. Export reads stored rows directly, including stale, unverified, disabled and unknown sources. `TransferReader` shares the snapshot checks extracted from `FeedStore.Decode`. A first failed fetch leaves the literal JSON `null` with no check time in [CalendarMonitor](../../../../backend/src/Oggio.Infrastructure/Discovery/CalendarMonitor.cs). That marker contributes no discovered listings. An unreadable nonempty snapshot aborts export and identifies the row by a safe identifier.

**Projection.** The proposed `EffectiveFeed` combines the publisher snapshot and [imported facts](../show-imported-events/README.md#description) for each source. A superseded publisher copy remains available to the refresh job. Export emits the effective occurrence once within that source. The projection runs before any expiry, registration, audience or cross-source filtering.

| Stored value | File treatment |
|---|---|
| `FeedRow.Id` | Storage key only. The full `Source` URL survives even when the key is a digest. |
| Registry or managed calendar format | `Format` from the source directory, or `null` when unknown. |
| `CheckedAt` and `GeneratedAt` | One feed block for each distinct source and timestamp pair. Repeated source URLs preserve mixed ages. |
| `Listing` facts | [Version 1 fields](../validate-event-files/README.md#description), including verification and time offsets. |
| Health, fetch validators, mapping, raw responses, private data and scores | Excluded by a field allowlist. The transfer role has no household access. |

**File publication.** `TransferWriter` streams UTF-8 JSON to an exclusively created sibling temporary file. It writes `{"schemaVersion":1,"feeds":[]}` for an empty database. No step collects all feeds in memory. Large rows use sequential reads and the [disk-backed staging strategy](../import-events/README.md#description) where grouping requires sorting.

`OutputFile` closes the read transaction, flushes the complete document and closes the stream before a same-directory, no-overwrite move. A competing file creation loses no data. Unsupported no-overwrite publication, cancellation before publication, unreadable input or storage failure leaves the requested path untouched. Cleanup removes only this run's temporary file. A process crash can leave an unpublished temporary file.

The [transfer summary](../import-events/README.md#description) reports the number of events written only after publication. The `--json` option affects standard output alone. A round-trip check exports both databases, imports each file into an empty eligible destination and compares source, occurrence facts and timestamps independently of property order.

**Implementation references** — [FeedRow](../../../../backend/src/Oggio.Infrastructure/FeedRow.cs) · [FeedSnapshot](../../../../backend/src/Oggio.Domain/FeedSnapshot.cs) · [Listing](../../../../backend/src/Oggio.Domain/Listing.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-255`](../../../specs/L2.md#l2-255-export-all-stored-events) | `L1-029` | Given a readable database, when an operator runs `og events export --local --output events.json` or substitutes `--production`, then the file contains every stored listing from one consistent view of Feeds, grouped by source, including expired, unverified and overlapping listings before catalogue filtering. A former address's publisher snapshot is superseded, and omitted, once the current address has its own. |

<details>
<summary>L2-255: Export all stored events · Implemented</summary>

1. Given a readable database, when an operator runs `og events export --local --output events.json` or substitutes `--production`, then the file contains every stored listing from one consistent view of Feeds, grouped by source, including expired, unverified and overlapping listings before catalogue filtering. A former address's publisher snapshot is superseded, and omitted, once the current address has its own.
2. Given zero listings, when exported, then the file is valid with zero events. Given an existing output path, unreadable snapshot or interrupted write, when export fails, then no partial output appears and existing files remain unchanged.
3. Given household, score, photo, administrator and operational data in the database, when exported, then the file contains only the transfer fields in L2-256 and excludes those records, credentials, raw publisher responses and fetch state.

</details>

## Diagrams

### System context

The operator selects one database. Only a production read involves Microsoft Entra.

![System context — Export all events](diagrams/c4-context.png)

### Containers

A single command reads either local SQLite or Azure SQL and publishes one workstation file.

![Containers — Export all events](diagrams/c4-container.png)

### Components

The reader owns the transaction. The writer selects portable fields and the file component owns publication.

![Components — Export all events](diagrams/c4-component.png)

### Class structure

Each feed block carries its own observation time. Only the output file controls the final path.

![Class structure — Export all events](diagrams/class-structure.png)

### Export a consistent snapshot

A consistent read includes all sources. Successful completion publishes the file once, including when the database contains no events.

![Export a consistent snapshot — Export all events](diagrams/sequence-export.png)

### Protect an existing file

The destination remains unchanged on a read failure or a collision during publication.

![Protect an existing file — Export all events](diagrams/sequence-failure.png)
