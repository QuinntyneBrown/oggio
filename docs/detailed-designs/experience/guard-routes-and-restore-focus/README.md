# Guard routes and restore focus

## Overview

Route activation checks whether the requested screen is reachable. A heading and document title orient visitors after a route change.

`/account` has its own guard: a visitor with no session goes to sign-in with the return address `/account`. See [Navigate to My Account](../../account/navigate-to-my-account/README.md) (`L2-175`).

## Description

The `resume` guard reads the journey, permits reachable keys and routes other requests to the saved step or Today. The target introduces an explicit root Welcome route ahead of the wildcard. Unknown paths redirect to guarded Today.

`Wizard` already focuses the heading after render. The target extends that behavior to the shell and sets the title at successful navigation. A redirected request focuses only the destination heading.

| Mock | States |
|---|---|
| Setup · About you | [default](../../../mocks/pages/setup-about/default.html) |
| Today | [default](../../../mocks/pages/today/default.html) |

**Implementation references** — [app.routes.ts](../../../../frontend/projects/oggio/src/app/app.routes.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [app.ts](../../../../frontend/projects/oggio/src/app/app.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-076`](../../../specs/L2.md#l2-076-route-guard) | `L1-017` | Given an unknown path, when opened, then the app routes to `/today`, which applies the setup gate. |

<details>
<summary>L2-076: Route guard · Implemented in the spec baseline</summary>

1. Given an unknown path, when opened, then the app routes to `/today`, which applies the setup gate.
2. Given each route change, when the new view renders, then focus moves to its `h1` and the document title names the view.

</details>

## Diagrams

### System context

A visitor following a deep link reaches the appropriate question or tab.

![System context — Guard routes and restore focus](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and browser services.

![Containers — Guard routes and restore focus](diagrams/c4-container.png)

### Components

The `resume` guard resolves redirects before `App` assigns the destination title and heading focus.

![Components — Guard routes and restore focus](diagrams/c4-component.png)

### Class structure

The guard selects the destination before the shell manages focus.

![Class structure — Guard routes and restore focus](diagrams/class-structure.png)

### Behaviour — Resolve a deep link

The final view receives focus after the guard resolves any redirect.

![Behaviour — Resolve a deep link — Guard routes and restore focus](diagrams/sequence-resolve-a-deep-link.png)
