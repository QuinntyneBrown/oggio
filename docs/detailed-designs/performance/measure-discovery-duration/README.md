# Measure discovery duration

## Overview

A discovery run has a fixed time budget. The budget includes publisher delays and all source processing.

## Description

The scheduled replica has a 480 s timeout. The proposed test marks every source due, supplies local representative responses and times the full job. A controlled clock advances through the real delay schedule without calling publishers.

The result includes parsing and storage time alongside modeled pauses. A separate timed run against controlled responses verifies elapsed wall time. A timeout or failed source remains visible even if the elapsed figure falls below the budget.

**Proposed design elements** — `DiscoveryBenchmark`.

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Discovery/Program.cs) · [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs) · [PoliteFetcher.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/PoliteFetcher.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-100`](../../../specs/L2.md#l2-100-discovery-duration) | `L1-022` | Given the current registry with every source due, when the job runs, then it completes within 480 s including crawl delays. |

<details>
<summary>L2-100: Discovery duration · Partial in the spec baseline</summary>

1. Given the current registry with every source due, when the job runs, then it completes within 480 s including crawl delays.

</details>

## Diagrams

### System context

Operators need the entire source registry to fit within a scheduled execution.

![System context — Measure discovery duration](diagrams/c4-context.png)

### Containers

The feature spans the build and test tools and the discovery job.

![Containers — Measure discovery duration](diagrams/c4-container.png)

### Components

`DiscoveryBenchmark` observes the complete worker invocation, including time spent waiting between requests.

![Components — Measure discovery duration](diagrams/c4-component.png)

### Class structure

The benchmark accounts for elapsed work and host-specific waits.

![Class structure — Measure discovery duration](diagrams/class-structure.png)

### Behaviour — Time a full refresh

The duration includes pauses imposed by each host.

![Behaviour — Time a full refresh — Measure discovery duration](diagrams/sequence-time-a-full-refresh.png)
