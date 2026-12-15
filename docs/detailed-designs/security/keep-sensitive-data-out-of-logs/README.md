# Keep sensitive data out of logs

## Overview

Operational records identify the operation and outcome while protecting family answers and credentials.

## Description

`RequestPipeline`, a MediatR `IPipelineBehavior` registered by `AddOggioRequests`, logs only the request type under the `Operation` field. The API error handler turns each exception into a safe status and message; raw exception text never reaches a log record or a span.

The [capture test](../../../../backend/tests/Oggio.Tests/LoggingTests.cs) sends recognizable synthetic inputs through success, validation failure and exception paths against a real host. An in-memory provider and span listener record every operational record, and the test verifies none contains a cookie value, token, hash, name, age, faith, coordinates or plan text. Captured details stay out of the test output.

**Verification** — [`LoggingTests.CapturedRecordsNameOnlyTheOperation`](../../../../backend/tests/Oggio.Tests/LoggingTests.cs) (L2-094).

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [RequestPipeline.cs](../../../../backend/src/Oggio.Application/RequestPipeline.cs) · [RequestServices.cs](../../../../backend/src/Oggio.Application/RequestServices.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-094`](../../../specs/L2.md#l2-094-logging-hygiene) | `L1-021` | Given any request, when logs and telemetry are captured, then they contain no cookie value, token, hash, name, age, faith, coordinates or plan text. |

<details>
<summary>L2-094: Logging hygiene · Implemented in the spec baseline</summary>

1. Given any request, when logs and telemetry are captured, then they contain no cookie value, token, hash, name, age, faith, coordinates or plan text.

</details>

## Diagrams

### System context

Operators diagnose failed requests without exposing private values.

![System context — Keep sensitive data out of logs](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Program`, `RequestPipeline` and `OpenTelemetry`.

![Containers — Keep sensitive data out of logs](diagrams/c4-container.png)

### Components

`RequestPipeline` identifies the operation. OpenTelemetry records it without private attributes.

![Components — Keep sensitive data out of logs](diagrams/c4-component.png)

### Class structure

Only the operation name reaches a telemetry provider.

![Class structure — Keep sensitive data out of logs](diagrams/class-structure.png)

### Behaviour — Log the operation name

The pipeline records the operation name and nothing else, before local logging or remote export.

![Behaviour — Filter diagnostic attributes — Keep sensitive data out of logs](diagrams/sequence-filter-diagnostic-attributes.png)
