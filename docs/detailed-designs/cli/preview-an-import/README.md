# Preview an import

## Overview

An operator previews a file against one database before importing it. A preview compares every eligible occurrence with the destination and reports the proposed changes. It makes no changes to that database. A conflict means the newest observations disagree and their timestamps cannot establish a winner.

## Description

```text
og events import --local --input events.json --dry-run
og events import --production --input events.json --dry-run --json
```

**Target and access.** The proposed `TargetResolver` rejects missing or conflicting targets, credential arguments and the combination of `--confirm` with `--dry-run` before opening a connection. [Offline validation](../validate-event-files/README.md) precedes comparison. `--local` resolves `LocalDatabase` or the existing `oggio.db` under `LocalApplicationData` as [DataServices](../../../../backend/src/Oggio.Infrastructure/DataServices.cs) does. Preview opens SQLite read-only.

`--production` reads only the server and database identifiers from the operator's configured `ConnectionStrings:Sql`. The resolver rejects embedded credentials and requires the configured Azure SQL endpoint. It builds a new encrypted connection with certificate validation, using the operator's Microsoft Entra identity. The tool has no fallback between databases. It prints the verified environment and database name on standard error before a write.

[Database grants](../../../../infra/permissions.sql) currently distinguish the API, job and migration identities. The design adds separate operator roles. The reader selects the feed transfer and source directory views. The writer also executes the guarded [apply procedure](../import-events/README.md#description). Neither role has direct household, administrator document, policy update or schema permissions. An authorization failure returns 3.

**Destination policy.** The proposed `TransferSources` directory projects canonical URL, former URL, format, active status, approval, production publication permission and a policy revision. Deployment populates built-in entries from the destination's full [registry](../../../../backend/src/Oggio.Application/Discovery/Registry.cs), including local formats. Local initialization synchronizes the local registry. A managed calendar change updates its projection in the same transaction as its revision. [ManagedSources.Active](../../../../backend/src/Oggio.Infrastructure/Discovery/ManagedSources.cs) defines readiness, approval and enablement. Built-in current and former URLs take precedence over managed entries.

`SourcePolicy` resolves each input URL to its registered current address using the same absolute URI representation as discovery. It checks both current and former storage keys. An unavailable policy directory fails comparison. An unknown individual source counts as excluded.

| Destination evidence | Decision |
|---|---|
| Unknown, disabled, incomplete or unapproved | Exclude the source and count each listing as rejected. |
| Approved public source | Compare against its effective destination listings. |
| Approved `local-*` source in SQLite | Compare locally. |
| Approved `local-*` source in production | Require an additional explicit publication grant for the canonical URL. The grant defaults to absent. |

The release configuration supplies publication grants after the source terms and attribution review. A grant permits catalogue reads of imported facts only. File `Format`, a copied approval flag or an installed tool's own registry cannot confer permission. A claimed approval field also fails the file schema.

**Comparison.** The proposed `ImportPlanner` reads the source directory and effective feeds from one consistent view. It groups by canonical source and [Verification.Key](../../../../backend/src/Oggio.Domain/Verification.cs). That key collapses whitespace, uppercases title and venue invariantly and compares start instants in UTC. `Verification.EventId` supplies a safe occurrence identifier for diagnostics. The planner compares the full key even when it indexes by digest.

The planner considers every copy before deciding. It compares typed facts after applying optional defaults and normalizing key fields and time offsets. JSON property order has no effect. Price, end time, verification and publisher generation evidence remain significant. `CheckedAt` orders observations within a group. The existing destination participates in that ordering.

| Group result | Treatment of incoming records |
|---|---|
| A single newest fact set with no destination | Add one representative. |
| The newest facts agree with the destination | Count matching copies as unchanged. Preserve the destination check time. |
| Newer facts differ from the destination | Update one occurrence with the winning observation and its evidence. |
| Redundant input copies | Count copies matching the winner as unchanged. Count older differing copies as older. |
| Different facts tied at the newest check | Mark each tied incoming record as conflicting. Block the entire transfer. Older copies cannot resolve a tie. |
| Same key from a different source | Keep independent evidence. Catalogue reads merge across sources later. |

For equivalent input winners the earliest file position represents the group. A tie among older observations cannot block a newer winner. The planner keeps destination-only occurrences. A changed start creates another occurrence. A complete publisher refresh handles later removals.

**Worked comparison.** The destination contains a walk checked at 10:00 UTC. An 11:00 observation changes its price. A second copy of that observation, an older differing copy and one unknown source complete the four input records. The preview reports one update, one unchanged copy, one older copy and one rejection. It reports zero committed changes. A second price at 11:00 instead of the matching copy produces two conflicting inputs and blocks every write.

**Result.** `TransferReport` identifies the source by a digest of its URL, the occurrence by ID and the inputs by feed and listing indexes. A conflict with stored data identifies the destination side explicitly. Reconciliation means correcting conflicting observations against the publisher and rerunning preview. [Import](../import-events/README.md) recomputes the plan against current state. It never trusts a saved preview as authorization.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-259`](../../../specs/L2.md#l2-259-duplicate-and-conflict-handling) | `L1-029` | Given listings within a file or already stored for the same source, when normalized title, UTC start and normalized venue match under L2-057, then treat them as one occurrence. Case, repeated whitespace and equivalent time offsets do not create new occurrences. Different starts remain separate. |
| [`L2-260`](../../../specs/L2.md#l2-260-preview-and-results) | `L1-029` | Given either target, when `--dry-run` is added to import, then validate the file, check eligibility and compare against the destination without writing or requiring confirmation. Reject combining `--dry-run` and `--confirm`. |
| [`L2-261`](../../../specs/L2.md#l2-261-production-access-and-publication-rules) | `L1-029` | Given production access, when connecting, then use the operator's Microsoft Entra identity over encrypted Azure SQL access. Require read access for export and preview and separate write authorization for import. Never require household access or accept credentials in command arguments. |

<details>
<summary>L2-259: Duplicate and conflict handling · Implemented</summary>

1. Given listings within a file or already stored for the same source, when normalized title, UTC start and normalized venue match under L2-057, then treat them as one occurrence. Case, repeated whitespace and equivalent time offsets do not create new occurrences. Different starts remain separate.
2. Given identical copies, when merged, then count redundant copies as unchanged. Given differing facts, when merged, then the newest source check wins and older copies are skipped. Equal newest check times with differing facts produce a blocking conflict identifying the source and occurrence. The operator must reconcile the file and retry.
3. Given the same occurrence from different sources, when imported, then retain each source's evidence and apply L2-057 at catalogue read time. Repeating an unchanged import against an unchanged destination produces zero inserts and updates.

</details>

<details>
<summary>L2-260: Preview and results · Implemented</summary>

1. Given either target, when `--dry-run` is added to import, then validate the file, check eligibility and compare against the destination without writing or requiring confirmation. Reject combining `--dry-run` and `--confirm`.
2. Given unchanged inputs and destination, when preview and import run, then they report the same proposed counts for additions, updates, unchanged duplicates, older copies, conflicts and rejected listings. Identify reasons by source and input position and report actual committed counts separately.

</details>

<details>
<summary>L2-261: Production access and publication rules · Implemented</summary>

1. Given production access, when connecting, then use the operator's Microsoft Entra identity over encrypted Azure SQL access. Require read access for export and preview and separate write authorization for import. Never require household access or accept credentials in command arguments.
2. Given missing authorization or a production write without `--confirm`, when attempted, then fail without writing. Show the selected target and database name before applying changes.
3. Given any file, when determining eligibility, then use the destination's active approved sources, including managed calendars, and resolve registered former URLs to the current source. Skip and report unknown, disabled and unapproved sources. File metadata cannot grant approval.
4. Given a local-* source, when importing locally, then accept it if locally approved. When importing to production, accept it only with explicit production publication approval for that source under L1-013. Otherwise skip and report it while processing eligible sources. Import never changes source permissions or enables crawling.

</details>

## Diagrams

### System context

A production preview uses the operator's identity. File contents never authorize a source.

![System context — Preview an import](diagrams/c4-context.png)

### Containers

The command compares validated input with one destination. Deployment and calendar administration maintain eligibility independently.

![Containers — Preview an import](diagrams/c4-container.png)

### Components

The planner uses destination rules for eligibility and domain rules for identity. Preview and commit share the planner.

![Components — Preview an import](diagrams/c4-component.png)

### Class structure

Each proposed change carries a source identity and the destination revision used for comparison.

![Class structure — Preview an import](diagrams/class-structure.png)

### Preview without writing

Preview reads one destination without requesting write permission. A source exclusion leaves other sources eligible.

![Preview without writing — Preview an import](diagrams/sequence-preview.png)

### Resolve duplicates and ties

The planner compares the newest copies as a group. A disagreement at that time blocks unrelated changes as well.

![Resolve duplicates and ties — Preview an import](diagrams/sequence-conflict.png)
