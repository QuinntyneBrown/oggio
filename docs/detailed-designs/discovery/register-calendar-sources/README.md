# Register calendar sources

## Overview

A source is a public calendar with an approved format, a region, a time zone and recorded terms. The registry defines the job’s entire input set.

## Description

The discovery entry point binds `sources.json` to `Registry.Sources`. Startup validation rejects invalid endpoints, venues, zones, terms and formats before the first refresh. The target IANA check also rejects platform-specific zone aliases.

The list command prints region, format and host before any database work. During a run, `RefreshHandler` checks approval before reading a snapshot. Operators record coverage and restrictions in the [source inventory](../../../sources.md).

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Discovery/Program.cs) · [Registry.cs](../../../../backend/src/Oggio.Discovery/Registry.cs) · [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-054`](../../../specs/L2.md#l2-054-source-registry) | `L1-012` | Given a source with an http, loopback or relative URL, an unknown format, an invalid IANA zone, empty Terms, or a venue latitude or longitude out of range, when the job starts, then validation fails and nothing is fetched. |

<details>
<summary>L2-054: Source registry · Implemented in the spec baseline</summary>

1. Given a source with an http, loopback or relative URL, an unknown format, an invalid IANA zone, empty Terms, or a venue latitude or longitude out of range, when the job starts, then validation fails and nothing is fetched.
2. Given `--list`, when the job runs, then it prints the sources and exits without network or storage access.
3. Given a source with `Approved = false`, when processed, then it reports "Terms not approved" and is not fetched.
4. Supported formats are exactly `ical`, `rss` (including Atom), `jsonld` and `toronto-drop-in`.

</details>

## Diagrams

### System context

A calendar maintainer reviews which feeds the worker can access.

![System context — Register calendar sources](diagrams/c4-context.png)

### Containers

The Discovery job boundary contains `Program`, `Registry` and `RefreshHandler`.

![Containers — Register calendar sources](diagrams/c4-container.png)

### Components

`Registry` validates all entries before the host dispatches the first refresh.

![Components — Register calendar sources](diagrams/c4-component.png)

### Class structure

A validated source carries its format, approval state and venue map.

![Class structure — Register calendar sources](diagrams/class-structure.png)

### Behaviour — Validate the registry

One invalid entry prevents partial startup.

![Behaviour — Validate the registry — Register calendar sources](diagrams/sequence-validate-the-registry.png)

### Behaviour — Inspect or refresh

List mode and unapproved entries avoid network access.

![Behaviour — Inspect or refresh — Register calendar sources](diagrams/sequence-inspect-or-refresh.png)
