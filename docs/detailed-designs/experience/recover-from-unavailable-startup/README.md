# Recover from unavailable startup

## Overview

Startup can fail before Oggio knows whether a saved household exists. An independent recovery page gives the visitor a route back to the entry check.

## Description

The guard catches a failed `FamilyClient.open()` and redirects to the unguarded `Unavailable` component. Its native link to the root starts a fresh attempt. The proposed Welcome lookup treats 401 as a first visit and transport failure as unavailable.

The recovery screen renders its own heading, connection hint and action without a household dependency. A failed creation on an already loaded Welcome screen uses the inline error state.

The page has the logo and one centred column, and no tabs, because the tabs need the household that could not load. Its picture is an inline SVG drawn with the illustration tokens, so it follows the theme and needs no request of its own while the connection is down. "Browse public events" leads to Explore, which works without a household.

| Mock | States |
|---|---|
| Unavailable | [default](../../../mocks/pages/unavailable/default.html) |
| Welcome | [error](../../../mocks/pages/welcome/error.html) |

**Implementation references** — [app.routes.ts](../../../../frontend/projects/oggio/src/app/app.routes.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [unavailable.ts](../../../../frontend/projects/oggio/src/app/unavailable/unavailable.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-077`](../../../specs/L2.md#l2-077-unavailable) | `L1-017` | Given `POST /api/household` fails on start-up, when the guard runs, then `/unavailable` shows "We couldn’t load your family’s plans.", "Check your connection and try again." and a "Try again" link to `/`. |

<details>
<summary>L2-077: Unavailable · Implemented in the spec baseline</summary>

1. Given `POST /api/household` fails on start-up, when the guard runs, then `/unavailable` shows "We couldn’t load your family’s plans.", "Check your connection and try again." and a "Try again" link to `/`.
2. Given any width, when the page renders, then a picture, the message, "Try again" and "Browse public events" sit in one centred column. The title is 30 px, 36 px from MD and 44 px from XL.

</details>

## Diagrams

### System context

An offline visitor has an independent way to retry startup.

![System context — Recover from unavailable startup](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and browser services.

![Containers — Recover from unavailable startup](diagrams/c4-container.png)

### Components

`Unavailable` bypasses the household guard and offers a fresh navigation to the root.

![Components — Recover from unavailable startup](diagrams/c4-component.png)

### Class structure

The recovery component has no dependency on a successful household read.

![Class structure — Recover from unavailable startup](diagrams/class-structure.png)

### Behaviour — Retry startup

The recovery route prevents a guard loop when the service is offline.

![Behaviour — Retry startup — Recover from unavailable startup](diagrams/sequence-retry-startup.png)
