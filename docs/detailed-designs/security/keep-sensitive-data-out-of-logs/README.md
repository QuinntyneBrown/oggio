# Keep sensitive data out of logs

## Overview

Operational records identify the operation and outcome while protecting family answers and credentials.

## Description

`RequestPipeline`, a MediatR `IPipelineBehavior` registered by `AddOggioRequests`, logs the request type. The proposed diagnostic filter retains approved operation names, route templates, durations and status codes. It excludes cookies, query values, identifiers, request bodies and raw exception text before export.

A capture test supplies recognizable synthetic inputs through success, rejection and concurrency paths. It inspects structured scopes, rendered messages, spans and metric dimensions for the original values and digest.

**Proposed design elements** — `SafeDiagnostics`.

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [RequestPipeline.cs](../../../../backend/src/Oggio.Application/RequestPipeline.cs) · [RequestServices.cs](../../../../backend/src/Oggio.Application/RequestServices.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-094`](../../../specs/L2.md#l2-094-logging-hygiene) | `L1-021` | Given any request, when logs and telemetry are captured, then they contain no cookie value, token, hash, name, age, faith, coordinates or plan text. |

<details>
<summary>L2-094: Logging hygiene · Partial in the spec baseline</summary>

1. Given any request, when logs and telemetry are captured, then they contain no cookie value, token, hash, name, age, faith, coordinates or plan text.

</details>

## Diagrams

### System context

Operators diagnose failed requests without exposing private values.

![System context — Keep sensitive data out of logs](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Program`, `RequestPipeline`, `SafeDiagnostics` and `OpenTelemetry`.

![Containers — Keep sensitive data out of logs](diagrams/c4-container.png)

### Components

`RequestPipeline` identifies the operation. `SafeDiagnostics` filters attributes before export.

![Components — Keep sensitive data out of logs](diagrams/c4-component.png)

### Class structure

The diagnostics filter limits what reaches a telemetry provider.

![Class structure — Keep sensitive data out of logs](diagrams/class-structure.png)

### Behaviour — Filter diagnostic attributes

The same allowlist applies before local logging and remote export.

![Behaviour — Filter diagnostic attributes — Keep sensitive data out of logs](diagrams/sequence-filter-diagnostic-attributes.png)
