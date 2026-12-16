# Measure API response times

## Overview

The 95th percentile describes the server duration reached by 95 percent of a workload. A repeatable measurement separates ranking cost from browser and network delays.

## Description

A GitHub-hosted Linux runner starts SQL Server 2022 on loopback with a fresh password. [The seeder](../../../../tools/latency-seed.cs) migrates a new database and writes 50 synthetic calendars of 500 listings. The published Release API uses this database and the matching source registry. No deployed URL, existing database, real family or production secret is an input. The SQLite run stays available for local checks.

[The driver](../../../../tools/latency.mjs) creates ten households and a weekly plan for each through HTTP. It sends two warm-ups and twenty measured requests per household per operation, serially, with production rate limits. ASP.NET Core reports the elapsed milliseconds of each completed request through its JSON console provider. Only the benchmark process enables these events. The driver keeps durations from successful matching requests, discards warm-ups and excludes verification reads. Missing measurements, unexpected replies or failed persistence checks invalidate the run. The 190th sorted value of each distribution decides its own budget. Record the revision, host, counts and p95 in the [discovery plan](../../../test-plans/discovery.md#api-latency-on-an-isolated-host).

After timing, Chromium reopens one measured household on the same host and checks its picks, month and final saved values. Browser time stays out of the samples. This changes no interface or loading thresholds. The [Today](../../../mocks/pages/today/loading.html) and [Ahead](../../../mocks/pages/ahead/month.html) views retain their skeleton and retry states. [About](../../../mocks/pages/setup-about/submitting.html) and [Plans](../../../mocks/pages/plans/default.html) keep their save and recovery behaviour. The [skeleton](../../../design-system/components/skeleton.html), [alert](../../../design-system/components/alert.html), [plan pane](../../../design-system/components/plan-pane.html) and [toast](../../../design-system/components/toast.html) stay unchanged.

**Implementation references** — [FamilyDb.cs](../../../../backend/src/Oggio.Infrastructure/FamilyDb.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-097`](../../../specs/L2.md#l2-097-api-response-time) | `L1-022` | Check each warm path separately against its budget. |

<details>
<summary>L2-097: API response time</summary>

1. Given 50 synthetic feeds with 500 listings each on an isolated hosted SQL database, when the warm API serves 200 successful `GET /api/today` requests, then server-side p95 is at most 300 ms.
2. Given the same warm workload, when 200 successful `GET /api/forecast?days=30` requests return 30 days each, then server-side p95 is at most 800 ms.
3. Given the same warm workload, when 200 successful `PUT /api/steps/about` and 200 successful `PUT /api/commitments/{id}` requests persist their changes, then server-side p95 for each path is at most 200 ms.

</details>

## Diagrams

### System context

A test engineer measures response times against a fixed workload.

![System context — Measure API response times](diagrams/c4-context.png)

### Containers

The feature spans the build and test tools and the HTTP API.

![Containers — Measure API response times](diagrams/c4-container.png)

### Components

The latency driver prepares the database once and samples the server path for each operation.

![Components — Measure API response times](diagrams/c4-component.png)

### Class structure

The benchmark records one independent distribution per operation.

![Class structure — Measure API response times](diagrams/class-structure.png)

### Behaviour — Measure a warm workload

Separate results for each endpoint prevent fast reads from hiding a slow write path.

![Behaviour — Measure a warm workload — Measure API response times](diagrams/sequence-measure-a-warm-workload.png)
