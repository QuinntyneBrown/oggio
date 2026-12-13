# Measure API response times

## Overview

The 95th percentile describes the server duration reached by 95 percent of a workload. A repeatable measurement separates ranking cost from browser and network delays.

## Description

The proposed `ApiBenchmark` seeds an isolated database with 50 distinct feeds of 500 listings each and a completed household. It warms the data path and measures 200 server requests per operation. It keeps test traffic outside production.

The harness records elapsed time through response serialization and checks each response for success. The 190th sorted observation sets the nearest-rank p95. The limits are 300 ms for Today, 800 ms for 30 days and 200 ms for each write family.

**Proposed design elements** — `ApiBenchmark`.

**Implementation references** — [FamilyDb.cs](../../../../backend/src/Oggio.Infrastructure/FamilyDb.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-097`](../../../specs/L2.md#l2-097-api-response-time) | `L1-022` | Given 50 feeds with 500 listings each and a warm database, when `GET /api/today` is called 200 times, then the server-side p95 is at most 300 ms. |

<details>
<summary>L2-097: API response time · Gap in the spec baseline</summary>

1. Given 50 feeds with 500 listings each and a warm database, when `GET /api/today` is called 200 times, then the server-side p95 is at most 300 ms.
2. Given the same data, when `GET /api/forecast?days=30` is called 200 times, then the p95 is at most 800 ms.
3. Given step and plan writes, when measured the same way, then the p95 is at most 200 ms.

</details>

## Diagrams

### System context

A test engineer measures response times against a fixed workload.

![System context — Measure API response times](diagrams/c4-context.png)

### Containers

The feature spans the build and test tools and the HTTP API.

![Containers — Measure API response times](diagrams/c4-container.png)

### Components

`ApiBenchmark` prepares the database once and samples the server path for each operation.

![Components — Measure API response times](diagrams/c4-component.png)

### Class structure

The benchmark records one independent distribution per operation.

![Class structure — Measure API response times](diagrams/class-structure.png)

### Behaviour — Measure a warm workload

Separate results for each endpoint prevent fast reads from hiding a slow write path.

![Behaviour — Measure a warm workload — Measure API response times](diagrams/sequence-measure-a-warm-workload.png)
