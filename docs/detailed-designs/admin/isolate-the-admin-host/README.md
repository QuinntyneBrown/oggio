# Isolate the admin host

## Overview

Oggio has two websites. Families use `oggio.ca`. Editors and owners use `admin.oggio.ca`. One deployment serves both, so the API separates them by host name.

A **host** is the name in the address, such as `admin.oggio.ca`. A **private route** returns admin data or changes it. The **home pick** is the one piece of admin data that both sites may read.

The separation keeps admin pages, data and sessions off the family site, and family data off the admin site.

## Description

### Two builds

`ng build oggio` and `ng build admin` produce separate bundles from one Angular workspace. Both use `@oggio/components` for controls, fonts and tokens. Each has its own unit test target. ESLint stops either app from importing the other.

The [release image](../../../../Dockerfile) publishes the family app into `wwwroot` and copies the admin app to `admin`. The second folder is outside the static web root, so `https://oggio.ca/admin/index.html` returns 404.

### Host routing

`AdminHost.UseAdminHost` runs before routing, authentication and static files:

| Request | `admin.oggio.ca` | `oggio.ca` and any other host |
|---|---|---|
| Page without a file extension | Admin `index.html` | Family `index.html` |
| Script, style, font or image | Admin files only | Family files only |
| `/api/admin/**` | Admin controllers | 404 |
| `GET` or `HEAD /api/home-pick/**` | Allowed | Allowed |
| Any other `/api/**` | 404 | Family controllers |
| `/health` | Allowed | Allowed |

A direct link such as `/admins` opens the app for that host. The admin app then checks the session before it loads private data. In development, `/api/admin` is also available on loopback addresses.

### Access and caching

The host split is the first check. Each private route then applies three more:

| Check | Failure |
|---|---|
| Admin cookie for a current member | 401 |
| Owner role, for access changes | 403 |
| `X-Oggio-Admin: 1`, for every write | 403 |

The header forces a cross-origin page to ask permission first, and the API grants none. Both session cookies use the `__Host-` prefix, so a browser returns each only to its own host. The server does not depend on that rule. An admin cookie replayed on `oggio.ca` gets 404. A family cookie on `admin.oggio.ca` gets 401.

Every `/api` response carries `Cache-Control: no-store`, including errors and photos. Admin pages carry `no-cache` and `noindex, nofollow`. Fingerprinted scripts and styles hold no private data and use a one-year public cache.

### Verification

| Level | Evidence | Simulated |
|---|---|---|
| Host and file routing | [AdminHostTests.cs](../../../../backend/tests/Oggio.Tests/AdminHostTests.cs) | Host name |
| Cookies, roles and caching | [AdminApiTests.cs](../../../../backend/tests/Oggio.Tests/AdminApiTests.cs) | Host name, Google |
| Both apps in a browser | [live/admin.spec.ts](../../../../frontend/e2e/live/admin.spec.ts) | Host name, Google, email off |
| Release image | [verify.yml](../../../../.github/workflows/verify.yml) | Host name |
| DNS, certificate and OAuth registration | [Deployment guide](../../../deployment.md#what-ci-proves) | Checked by hand on the live site |

CI builds both apps once. The browser journeys and the image use those same files.

**Implementation references** — [AdminHost.cs](../../../../backend/src/Oggio.Api/AdminHost.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [BrowserPolicy.cs](../../../../backend/src/Oggio.Api/BrowserPolicy.cs) · [AdminServices.cs](../../../../backend/src/Oggio.Api/Admin/AdminServices.cs) · [app.routes.ts](../../../../frontend/projects/admin/src/app/app.routes.ts) · [angular.json](../../../../frontend/angular.json)

**Mocks** — [Sign in](../../../mocks/pages/admin-sign-in/default.html) is the result of a signed-out direct link. [Welcome](../../../mocks/pages/welcome/default.html) shows the shared home pick. The boundary adds no screen or component.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-119`](../../../specs/L2.md#l2-119-separate-admin-application-and-host) | `L1-025` | The workspace shall build and test the two apps separately. Private routes and assets shall stay off the public host, and household endpoints shall stay off the admin host. The server shall check authentication, role and write protection. Private responses shall not be cached. CI shall exercise the host split without public DNS. |

## Diagrams

### System context

Each audience has its own address.

![System context — Isolate the admin host](diagrams/c4-context.png)

### Containers

One API container holds both sets of files in separate folders.

![Containers — Isolate the admin host](diagrams/c4-container.png)

### Components

The host split runs before authentication, so the public host never reads an admin cookie for a private route.

![Components — Isolate the admin host](diagrams/c4-component.png)

### Class structure

`AdminHost.IsAdmin` is the single test for the admin host.

![Class structure — Isolate the admin host](diagrams/class-structure.png)

### Behaviour — Route a request by host

The host decides which files and API routes exist.

![Behaviour — Route a request by host](diagrams/sequence-route-a-request-by-host.png)

### Behaviour — Open a private link

The app hides private screens, and the API protects the data behind them.

![Behaviour — Open a private link](diagrams/sequence-open-a-private-link.png)
