# Reject cross-site writes

## Overview

A cross-site write attempts to change browser-bound household state from another origin. The target checks request provenance before invoking a handler.

## Description

The current cookie uses SameSite=Lax. A proposed `OriginPolicy` compares a present Origin against the configured public scheme, host and port. It independently rejects a cross-site fetch indicator.

The middleware covers POST, PUT and DELETE under `/api`, including initial creation. Absent headers alone allow processing to continue. A rejected call returns 403 before database access.

**Proposed design elements** — `OriginPolicy`.

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-091`](../../../specs/L2.md#l2-091-cross-site-request-protection) | `L1-021` | Given a POST, PUT or DELETE to `/api/*` whose `Origin` header is present and is not the app's origin, when received, then the API returns 403 and changes nothing. |

<details>
<summary>L2-091: Cross-site request protection · Partial in the spec baseline</summary>

1. Given a POST, PUT or DELETE to `/api/*` whose `Origin` header is present and is not the app's origin, when received, then the API returns 403 and changes nothing.
2. Given an unsafe request with `Sec-Fetch-Site: cross-site`, when received, then the API returns 403.

</details>

## Diagrams

### System context

Oggio checks the provenance of browser mutations before changing household data.

![System context — Reject cross-site writes](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Program`, `OriginPolicy` and `HouseholdController`.

![Containers — Reject cross-site writes](diagrams/c4-container.png)

### Components

`OriginPolicy` checks the browser signals before any `HouseholdController` action receives the request.

![Components — Reject cross-site writes](diagrams/c4-component.png)

### Class structure

The origin policy returns a decision before controller dispatch.

![Class structure — Reject cross-site writes](diagrams/class-structure.png)

### Behaviour — Check request origin

Either disallowed signal stops dispatch before a household change.

![Behaviour — Check request origin — Reject cross-site writes](diagrams/sequence-check-request-origin.png)
