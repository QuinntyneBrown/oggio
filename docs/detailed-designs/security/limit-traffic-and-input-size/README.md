# Limit traffic and input size

## Overview

Request limits bound the work a single caller can trigger. Input checks constrain the data that reaches application handlers.

## Description

The proposed `RequestLimits` policy counts creation attempts by client IP and ordinary reads and writes by household digest in separate rolling 60 s windows. Shared counters cover both web replicas. The shared counter provider is `<TO SUPPLY>`. Trusted ingress supplies the client address.

The API caps bodies at 16 KiB before binding, including streamed bodies. Saving or publishing a collection takes up to 64 KiB. `GroupBody` checks field names, duplicate keys, 50 entries and 100 characters per value. The handler validates a group before any write. Malformed input returns safe problem details. Angular interpolates returned values as text.

**Proposed design elements** — `RequestLimits`.

| Mock | States |
|---|---|
| Setup · About you | [invalid](../../../mocks/pages/setup-about/invalid.html) |

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [RequestPipeline.cs](../../../../backend/src/Oggio.Application/RequestPipeline.cs) · [RequestServices.cs](../../../../backend/src/Oggio.Application/RequestServices.cs) · [BodyLimit.cs](../../../../backend/src/Oggio.Api/BodyLimit.cs) · [GroupBody.cs](../../../../backend/src/Oggio.Api/Controllers/GroupBody.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-092`](../../../specs/L2.md#l2-092-rate-limiting) | `L1-021` | Given more than 10 household creations from one client IP within 60 s, when the 11th arrives, then the API returns 429 with `Retry-After`. |
| [`L2-093`](../../../specs/L2.md#l2-093-input-limits) | `L1-021` | Given a request body over 16 KiB to `/api/*`, declared or streamed, when received, then the API rejects it before anything is saved. A grouped `PUT /api/steps/{key}` returns 400 (L2-230 criterion 7). Other endpoints return 413. The multipart uploads of an event photo (L2-116) and a collection's hero (L2-327) keep their own limit of 8 MiB for the file plus form overhead and their image checks. Saving a collection, `PUT /api/admin/collections/{id}`, and publishing it, `POST /api/admin/collections/{id}/publish`, take up to 64 KiB, because its sections can hold 14,400 characters (L2-329). No other limit is raised. |

<details>
<summary>L2-092: Rate limiting · Gap in the spec baseline</summary>

1. Given more than 10 household creations from one client IP within 60 s, when the 11th arrives, then the API returns 429 with `Retry-After`.
2. Given more than 60 write requests for one household within 60 s, when the 61st arrives, then the API returns 429.
3. Given more than 120 read requests for one household within 60 s, when the next arrives, then the API returns 429.

</details>

<details>
<summary>L2-093: Input limits · Partial in the spec baseline</summary>

1. Given a request body over 16 KiB to `/api/*`, declared or streamed, when received, then the API rejects it before anything is saved. A grouped `PUT /api/steps/{key}` returns 400 (L2-230 criterion 7). Other endpoints return 413. The multipart uploads of an event photo (L2-116) and a collection's hero (L2-327) keep their own limit of 8 MiB for the file plus form overhead and their image checks. Saving a collection, `PUT /api/admin/collections/{id}`, and publishing it, `POST /api/admin/collections/{id}/publish`, take up to 64 KiB, because its sections can hold 14,400 characters (L2-329). No other limit is raised.
2. Given a step answer with more than 50 values or any value over 100 characters, when received, then the API returns 400 "Check your answer."
3. Given malformed JSON or wrong types, when received, then the API returns 400 ProblemDetails without a stack trace.
4. Given any text input, when rendered back, then it is encoded as text and never interpreted as HTML.

</details>

## Diagrams

### System context

Oggio bounds request frequency and input size for each caller.

![System context — Limit traffic and input size](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Program`, `BodyLimit`, `RequestPipeline` and `GroupBody`.

![Containers — Limit traffic and input size](diagrams/c4-container.png)

### Components

`BodyLimit` counts bytes before `GroupBody` reads an answer and the controller dispatches `EditGroup`.

![Components — Limit traffic and input size](diagrams/c4-component.png)

### Class structure

Admission quotas and answer validation operate at distinct stages.

![Class structure — Limit traffic and input size](diagrams/class-structure.png)

### Behaviour — Apply quotas

A full partition refuses further work and communicates when a retry becomes possible.

![Behaviour — Apply quotas — Limit traffic and input size](diagrams/sequence-apply-quotas.png)

### Behaviour — Validate an answer body

Oversized requests stop before model binding. Bound arrays receive a separate domain check.

![Behaviour — Validate an answer body — Limit traffic and input size](diagrams/sequence-validate-an-answer-body.png)
