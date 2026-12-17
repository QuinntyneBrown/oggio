# Enforce browser policies

## Overview

The browser receives a policy with each response. It limits which resources the application loads and which device permissions it requests.

## Description

The proposed `ResponsePolicies` middleware wraps static files, SPA fallback, errors and API routes. It applies transport security outside Development and sends content-type, referrer and permissions headers on every response.

HTML receives the specified content policy. The design uses locally served scripts and fonts. Angular style injection uses a per-response nonce shared by the policy and application root. Geolocation remains available to the application origin.

**Proposed design elements** — `ResponsePolicies`.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) |
| Setup · Location | [default](../../../mocks/pages/setup-location/default.html) |

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-090`](../../../specs/L2.md#l2-090-browser-security-policies) | `L1-021` | Given any HTML response from the published app, when inspected, then it carries a Content-Security-Policy with `default-src 'self'`, `script-src 'self'` (no `unsafe-inline` or `unsafe-eval`), `worker-src 'self'`, `object-src 'none'`, `frame-ancestors 'none'`, `base-uri 'self'` and `form-action 'self'`. Fonts are bundled, so they come from `'self'`. `img-src` is `'self' data:`, plus `https://*.googleusercontent.com` on the family site for a signed-in member's Google photo (L2-181) and `blob:` on the Admin host for local photo previews. `connect-src` is `'self'` alone on both hosts. The one script relaxation is none; the one style relaxation is `style-src 'self' 'unsafe-inline'`, because Angular components set inline styles. No directive uses a wildcard. |

<details>
<summary>L2-090: Browser security policies</summary>

1. Given any HTML response from the published app, when inspected, then it carries a Content-Security-Policy with `default-src 'self'`, `script-src 'self'` (no `unsafe-inline` or `unsafe-eval`), `worker-src 'self'`, `object-src 'none'`, `frame-ancestors 'none'`, `base-uri 'self'` and `form-action 'self'`. Fonts are bundled, so they come from `'self'`. `img-src` is `'self' data:`, plus `https://*.googleusercontent.com` on the family site for a signed-in member's Google photo (L2-181) and `blob:` on the Admin host for local photo previews. `connect-src` is `'self'` alone on both hosts. The one script relaxation is none; the one style relaxation is `style-src 'self' 'unsafe-inline'`, because Angular components set inline styles. No directive uses a wildcard.
2. Given any response, when inspected, then it carries `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`, `Permissions-Policy` that denies camera and microphone and allows geolocation only to the family site, and (outside Development) `Strict-Transport-Security: max-age=31536000; includeSubDomains`.
3. Given the search worker, when served, then it carries `default-src 'none'; script-src 'self'; connect-src 'none'`, so it has no network access.
4. Given the shipped pages, when inspected, then they have no inline script, inline event handler or `javascript:` URL.

</details>

## Diagrams

### System context

Oggio supplies the browser with resource and device permission restrictions.

![System context — Enforce browser policies](diagrams/c4-context.png)

### Containers

The feature spans browser services and the HTTP API.

![Containers — Enforce browser policies](diagrams/c4-container.png)

### Components

`ResponsePolicies` applies common headers before the application sends the response.

![Components — Enforce browser policies](diagrams/c4-component.png)

### Class structure

Response headers constrain document behavior across entry points.

![Class structure — Enforce browser policies](diagrams/class-structure.png)

### Behaviour — Deliver policy headers

Deep links and direct HTML requests use the same policy path.

![Behaviour — Deliver policy headers — Enforce browser policies](diagrams/sequence-deliver-policy-headers.png)
