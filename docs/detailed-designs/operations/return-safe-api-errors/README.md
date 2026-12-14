# Return safe API errors

## Overview

API callers need predictable error bodies and private responses. A missing API route has a different recovery path from a browser deep link.

## Description

The API registers ProblemDetails, status code handling and attribute-routed MVC controllers marked `[ApiController]`. The exception middleware in `Program` wraps every controller action. It converts validation, missing identity, absent resources and concurrency failures into 400, 401, 404 and 409. Error detail contains only safe corrective text.

A request body that cannot bind never reaches an action. `ApiBehaviorOptions.InvalidModelStateResponseFactory` replaces MVC's default validation response, which echoes JSON parser messages, with a 400 ProblemDetails. Its detail is the same "Check your answer" text the validation pipeline uses. Implicit `[Required]` inference for non-nullable reference types is off, so a well-formed body with missing fields reaches the application layer, which returns its own corrective 400 detail.

The `/api` middleware sets `Cache-Control: no-store`. `MapControllers` registers the action routes. The `/api/{**path}` fallback returns a problem response for any unmatched API path before the SPA fallback serves other paths. Tests check headers on errors as well as successful responses.

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [ControllerBindingTests.cs](../../../../backend/tests/Oggio.Tests/ControllerBindingTests.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-102`](../../../specs/L2.md#l2-102-error-format-and-caching) | `L1-023` | Given validation, auth, missing resource or concurrency failures, when they occur, then the API returns `application/problem+json` with 400, 401, 404 or 409 respectively. |

<details>
<summary>L2-102: Error format and caching · Implemented in the spec baseline</summary>

1. Given validation, auth, missing resource or concurrency failures, when they occur, then the API returns `application/problem+json` with 400, 401, 404 or 409 respectively.
2. Given an unmatched `/api/*` path, when called, then it returns 404 ProblemDetails, not the SPA.
3. Given any `/api/*` response, when inspected, then it carries `Cache-Control: no-store`.

</details>

## Diagrams

### System context

API clients receive structured failure details for rejected or missing requests.

![System context — Return safe API errors](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and browser services.

![Containers — Return safe API errors](diagrams/c4-container.png)

### Components

API middleware maps controller exceptions and evaluates the API fallback before serving the web application.

![Components — Return safe API errors](diagrams/c4-component.png)

### Class structure

The middleware applies the cache policy independently of the error mapping. MVC owns binding failures through `ApiBehaviorOptions`.

![Class structure — Return safe API errors](diagrams/class-structure.png)

### Behaviour — Map a controller failure

A failed save returns a machine-readable status and keeps the draft in the browser. A binding failure and a handler exception produce the same problem format.

![Behaviour — Map a controller failure — Return safe API errors](diagrams/sequence-map-a-controller-failure.png)

### Behaviour — Resolve an unknown route

The API prefix determines whether the browser receives a problem document or application HTML.

![Behaviour — Resolve an unknown route — Return safe API errors](diagrams/sequence-resolve-an-unknown-route.png)
