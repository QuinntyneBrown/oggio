# Import events

## Overview

An import adds or updates calendar occurrences in one Oggio database. A file from either database, or a file written locally, follows the same path. The operator can compare a local file with production before authorizing a write. One transaction commits every accepted change together.

## Description

```text
og events import --local --input events.json
og events import --production --input events.json --dry-run
og events import --production --input events.json --confirm --json
```

**Preflight.** The proposed `ImportEvents` command checks the flags before database access. It requires exactly one target and an input file. Production writes require `--confirm`. A preview rejects that flag. The [target resolver](../preview-an-import/README.md#description) verifies access even for an empty file. No path runs migrations or starts the API.

**Staging.** `StagedFile` holds validated records in a private, temporary SQLite file on the workstation. It uses a unique directory with access limited to the current user. The [version 1 reader](../validate-event-files/README.md#description) reads the input once. It stores the original input indexes, typed facts and observation times. The command closes and discards staging files on success, failure or cancellation. It never executes input as SQL.

After validation, the [planner](../preview-an-import/README.md#description) resolves aliases and indexes staged records by canonical source, occurrence key, check time and input position. It streams destination facts into the comparison. A sealed plan records expected policy and feed revisions, absent keys, resulting import blocks and counts. The commit phase consumes that plan without reopening the user file. A separate invocation always recomputes the plan.

**Atomic apply.** A validation failure or conflicting group prevents the entire write. An excluded source or an older observation contributes to the report without blocking eligible changes. Empty input and unchanged groups create no rows and advance no revisions.

1. `TransferCommitter` opens one write transaction. SQLite uses an immediate transaction. Azure SQL uses a serializable transaction with update and range locks on the compared keys. A proposed `ApplyEventImport` procedure runs under that transaction with permission to update only the transfer fields and create missing rows.
2. The committer checks every compared key in ordinal order, including unchanged sources, former addresses and keys expected to be absent. It compares the directory revision and [feed revisions](../show-imported-events/README.md#description) under the same locks. A new row, a changed revision or a revoked permission cancels the plan.
3. For each changed source the committer replaces its imported blocks with the planned union. It retains destination-only events. It creates a feed only when the source has an accepted change. The procedure validates canonical identity and publication authorization again. Each affected row receives a new revision.
4. The committer checks cancellation before requesting commit. A pre-commit error rolls back every source. A successful acknowledgement promotes the proposed additions and updates to committed counts. The tool never reports a count as committed based on an attempted write alone.

**Recovery.** A lost acknowledgement after the commit request produces `unknown` with null committed counts and exit 4. The command emits a shell-escaped preview command for the same target and file. The operator compares the result before repeating the confirmed command. The planner treats already-applied facts as unchanged. The tool never automatically replays a commit with an uncertain outcome.

**Reporting.** `TransferReport` sends source progress and diagnostic codes to standard error. Source digests and numeric positions identify failures without copying payloads. `--json` reserves standard output for one summary, including on failure. The following example uses the [four-record comparison](../preview-an-import/README.md#description) after a successful write. The elapsed time illustrates the field type.

```json
{
  "operation": "import",
  "target": "production",
  "outcome": "completedWithExclusions",
  "counts": {
    "read": 4,
    "proposed": { "added": 0, "updated": 1 },
    "unchanged": 1,
    "older": 1,
    "conflicts": 0,
    "rejected": 1,
    "committed": { "added": 0, "updated": 1 }
  },
  "elapsedMs": 320
}
```

Each compared input contributes to one proposed or skipped category. Committed counts form a separate result. A preview or confirmed rollback reports zero committed changes. Export reports read and published counts. Offline validation reports read and invalid counts with a null target. All operations measure elapsed time with a monotonic clock.

| Exit | Meaning |
|---|---|
| `0` | Success, including an empty plan, duplicates and older copies. |
| `2` | Usage error, invalid file or unresolved fact conflict. |
| `3` | Missing confirmation or insufficient authorization. |
| `4` | Storage, concurrency or cancellation failure, or unknown commit outcome. |
| `5` | Completed comparison or transfer with excluded sources. |

A blocking failure takes precedence over exclusions. Diagnostics omit credentials, connection strings, records, private data and raw exception messages.

**Resource check.** Streaming readers use bounded buffers. SQLite staging uses a bounded page cache and disk-backed sorting. The command releases each group after classification and streams large serialized values without retaining a tracked database entity per listing. The benchmark runs export, preview and import in separate Release processes on Windows and macOS. Each run measures peak working set against 512 MiB with 100,000 listings across 100 eligible sources, each listing at most 2 KiB. Checks reconcile every count and repeat the import with zero changes.

**Integration checks.** The transfer suite exercises each pairing of SQLite and SQL Server as origin and destination. A competing refresh after comparison, a concurrent insert of a missing source and cancellation after the first write each leave no partial transfer. A connection fault after server commit exercises unknown-outcome recovery.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-257`](../../../specs/L2.md#l2-257-import-into-either-environment) | `L1-029` | Given an eligible file from either environment or authored locally, when an operator runs `og events import --local --input events.json` or `og events import --production --input events.json --confirm`, then the selected database alone receives the validated changes. All four source and destination combinations must work. |
| [`L2-262`](../../../specs/L2.md#l2-262-atomicity-and-concurrent-changes) | `L1-029` | Given a blocking validation error or unresolved conflict, when importing, then commit nothing. Explicitly skipped sources and older copies are exclusions, not blocking errors. |
| [`L2-263`](../../../specs/L2.md#l2-263-operational-reporting-and-resource-limits) | `L1-029` | Given a transfer, when it runs, then send progress by source to standard error and support `--json` for one machine-readable summary on standard output containing operation, target, outcome, counts and elapsed milliseconds. Exclude secrets, connection strings, household data and event payloads from diagnostics. |

<details>
<summary>L2-257: Import into either environment · Implemented</summary>

1. Given an eligible file from either environment or authored locally, when an operator runs `og events import --local --input events.json` or `og events import --production --input events.json --confirm`, then the selected database alone receives the validated changes. All four source and destination combinations must work.
2. Given an empty file of valid structure or events absent from the file, when imported, then no existing event is deleted. A new source snapshot is created only for an eligible source with accepted events.
3. Given missing or conflicting environment flags, when export or import starts, then it fails before database access without choosing a fallback target.

</details>

<details>
<summary>L2-262: Atomicity and concurrent changes · Implemented</summary>

1. Given a blocking validation error or unresolved conflict, when importing, then commit nothing. Explicitly skipped sources and older copies are exclusions, not blocking errors.
2. Given cancellation, storage failure or a concurrent change to a compared source before commit, when applying the import, then roll back the entire transfer, preserve concurrent writes and report the failure. A retry must compare again.
3. Given a lost connection during commit, when the outcome cannot be established, then report an unknown outcome and a safe retry command. Retrying must satisfy L2-259.

</details>

<details>
<summary>L2-263: Operational reporting and resource limits · Implemented</summary>

1. Given a transfer, when it runs, then send progress by source to standard error and support `--json` for one machine-readable summary on standard output containing operation, target, outcome, counts and elapsed milliseconds. Exclude secrets, connection strings, household data and event payloads from diagnostics.
2. Given command completion, when the process exits, then return 0 for success including unchanged and older copies, 2 for usage, validation or conflict failures, 3 for authorization or confirmation failures, 4 for operational failures or unknown commit outcomes and 5 for completed transfers with excluded sources.
3. Given 100,000 valid listings across 100 eligible sources with each serialized listing at most 2 KiB, when exporting, previewing or importing in a fresh release process on Windows or macOS, then peak process working set stays below 512 MiB and reported counts reconcile with the fixture.

</details>

## Diagrams

### System context

The operator authorizes production writes under an individual identity. Local transfers stay on the workstation.

![System context — Import events](diagrams/c4-context.png)

### Containers

The workstation holds the input and temporary plan. Only the selected destination receives changes.

![Containers — Import events](diagrams/c4-container.png)

### Components

The planner has no write path to the destination. The committer receives a sealed plan after the comparison succeeds.

![Components — Import events](diagrams/c4-component.png)

### Class structure

The plan includes the expected destination state. A missing commit result remains distinct from a known zero.

![Class structure — Import events](diagrams/class-structure.png)

### Apply all accepted changes

The destination checks the policy and all expected revisions before any change becomes visible.

![Apply all accepted changes — Import events](diagrams/sequence-commit.png)

### Recover from failure or lost acknowledgement

Concurrency and cancellation leave a known rollback. An interrupted acknowledgement instead requires a fresh comparison.

![Recover from failure or lost acknowledgement — Import events](diagrams/sequence-rollback.png)
