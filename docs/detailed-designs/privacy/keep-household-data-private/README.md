# Keep household data private

## Overview

Household information stays within the application boundary. The job that reads publishers runs independently from personal requests.

## Description

The web app uses same-origin API calls and locally bundled fonts. `EventCard` opens a public destination only on activation with referrer suppression. The design permits locally served illustrations and excludes automatic third-party image loads and browser analytics.

`RefreshHandler` receives a registry source and public snapshot. `PoliteFetcher` uses an HTTP client with cookies disabled. Neither component reads household rows. Browser traffic checks cover first render, editing and explicit outbound navigation.

**Proposed design elements** — `HouseholdPage`.

| Mock | States |
|---|---|
| Household | [default](../../../mocks/pages/household/default.html) |
| Today | [default](../../../mocks/pages/today/default.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs) · [PoliteFetcher.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/PoliteFetcher.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-072`](../../../specs/L2.md#l2-072-no-profile-data-to-third-parties) | `L1-015` | Given any page, when someone browses, chooses an area or searches, then the browser contacts only Oggio, plus Google for a signed-in member's photo (L2-181). |

<details>
<summary>L2-072: No profile data to third parties</summary>

1. Given any page, when someone browses, chooses an area or searches, then the browser contacts only Oggio, plus Google for a signed-in member's photo (L2-181). Search text stays on the device. Listing links open only when chosen and omit the referring page.
2. Given the discovery job, when it fetches, then requests contain no household data.
3. Given any page, when inspected, then no browser analytics or third-party telemetry script is loaded.
4. Optional AI search runs on explicit activation with an available local model. Tools can query the loaded index but cannot open URLs or invent result cards. Invalid tool arguments, an unavailable model or timeout leave ordinary search usable.

</details>

## Diagrams

### System context

Families use Oggio without disclosing their answers to event publishers.

![System context — Keep household data private](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and the discovery job.

![Containers — Keep household data private](diagrams/c4-container.png)

### Components

`FamilyClient` communicates with household routes. `PoliteFetcher` reads only approved public sources.

![Components — Keep household data private](diagrams/c4-component.png)

### Class structure

The private request and the scheduled public fetch have separate data paths.

![Class structure — Keep household data private](diagrams/class-structure.png)

### Behaviour — Render private data

Loading a household sends its cookie only to the application origin.

![Behaviour — Render private data — Keep household data private](diagrams/sequence-render-private-data.png)

### Behaviour — Fetch public data

Discovery uses public validators and a product user agent independently of visitor activity.

![Behaviour — Fetch public data — Keep household data private](diagrams/sequence-fetch-public-data.png)
