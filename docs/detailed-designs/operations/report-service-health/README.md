# Report service health

## Overview

A liveness probe answers whether the web process can serve a request. The probe avoids waking an idle database.

## Description

The API registers `AddHealthChecks` and maps `/health` outside household routing. The default healthy response is plain text. The path has no session or storage dependency.

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-101`](../../../specs/L2.md#l2-101-health) | `L1-023` | Given the API is running, when `GET /health` is called, then it returns 200 "Healthy" without opening a database connection. |

<details>
<summary>L2-101: Health · Implemented in the spec baseline</summary>

1. Given the API is running, when `GET /health` is called, then it returns 200 "Healthy" without opening a database connection.

</details>

## Diagrams

### System context

An operator checks whether the API process can answer a probe.

![System context — Report service health](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Program` and `HealthChecks`.

![Containers — Report service health](diagrams/c4-container.png)

### Components

The web host delegates the health route directly to the registered health checks.

![Components — Report service health](diagrams/c4-component.png)

### Class structure

The health route stays independent of the database context.

![Class structure — Report service health](diagrams/class-structure.png)

### Behaviour — Probe the process

The platform receives a process-level signal even while SQL is paused.

![Behaviour — Probe the process — Report service health](diagrams/sequence-probe-the-process.png)
