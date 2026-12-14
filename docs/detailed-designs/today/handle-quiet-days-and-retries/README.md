# Handle quiet days and retries

## Overview

An empty day means the service checked local listings and found no qualifying pick. A failed check offers a retry without making a claim about availability.

## Description

`Schedule.Build` counts distinct listings starting on the household’s local date within its one-way travel limit, before applying age, verification, plan and other suitability checks. [Duplicate listings](../../discovery/validate-and-consolidate-listings/README.md) count once. `OutingDay` returns `checkedCount`, `travelLimit` and `travelMode` together so Today can describe the actual check, including a retained driving limit above the current slider maximum.

`Today` shows placeholders during the initial request and while `day.reload()` retries a failure. A successful check can return zero. An empty result with a missing or invalid count offers a retry.

On a quiet day, Today requests the seven-day forecast at any screen width. If the forecast starts on the same household date, the first pick for the next calendar date supplies the title and reason of one link to Ahead. If tomorrow has no pick or the forecast fails, Today keeps the message and omits the link.

The [Nothing today walkthrough](../../../test-plans/nothing-today.md) covers all three acceptance criteria.

| Mock | States |
|---|---|
| Today | [empty](../../../mocks/pages/today/empty.html) · [loading](../../../mocks/pages/today/loading.html) · [error](../../../mocks/pages/today/error.html) |

**Implementation references** — [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [GetTodayHandler.cs](../../../../backend/src/Oggio.Application/Outings/GetToday/GetTodayHandler.cs) · [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-035`](../../../specs/L2.md#l2-035-nothing-today) | `L1-008` | Given no qualifying picks, when Today renders, then it shows "Nothing worth going out for today." and a body that states the real number of listings checked within the household's travel limit, ending "A slow day at home is a fine plan, {name}." |
| [`L2-037`](../../../specs/L2.md#l2-037-today-loading-and-error) | `L1-008` | Given the request is pending, when Today renders, then placeholder blocks and "Checking this morning's listings…" are shown, with the region labelled "Finding today's picks". |

<details>
<summary>L2-035: Nothing today · Partial in the spec baseline</summary>

1. Given no qualifying picks, when Today renders, then it shows "Nothing worth going out for today." and a body that states the real number of listings checked within the household's travel limit, ending "A slow day at home is a fine plan, {name}."
2. Given tomorrow has a pick, when the nothing state renders, then a "Tomorrow looks good" card shows that pick's title and reason and links to Ahead.
3. Given no listings exist at all, when the nothing state renders, then the count reads 0 and no invented names or numbers appear.

</details>

<details>
<summary>L2-037: Today loading and error · Implemented in the spec baseline</summary>

1. Given the request is pending, when Today renders, then placeholder blocks and "Checking this morning's listings…" are shown, with the region labelled "Finding today's picks".
2. Given the request fails, when Today renders, then "We couldn’t check today’s plans." and a "Try again" button are shown, and activating it retries without reloading the page.

</details>

## Diagrams

### System context

The household can distinguish a quiet day from an unavailable result.

![System context — Handle quiet days and retries](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — Handle quiet days and retries](diagrams/c4-container.png)

### Components

Today treats an empty day as a successful response and reserves retry for a failed resource.

![Components — Handle quiet days and retries](diagrams/c4-component.png)

### Class structure

The response carries a real count alongside the possibly empty pick array.

![Class structure — Handle quiet days and retries](diagrams/class-structure.png)

### Behaviour — Report an empty day

An optional tomorrow card links to Ahead when the next local day has a pick.

![Behaviour — Report an empty day — Handle quiet days and retries](diagrams/sequence-report-an-empty-day.png)

### Behaviour — Retry a failed check

Retry refreshes the resource in place.

![Behaviour — Retry a failed check — Handle quiet days and retries](diagrams/sequence-retry-a-failed-check.png)
