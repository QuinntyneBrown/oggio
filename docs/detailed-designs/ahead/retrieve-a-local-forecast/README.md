# Retrieve a local forecast

## Overview

A forecast is an ordered set of local calendar days starting today. The household time zone determines the first date even when UTC has advanced.

## Description

`OutingsClient.forecast` calls `GET /api/forecast?days=7` or requests 30. `GetForecastHandler` validates the range, requires the household and reads stored listings. `OutingsController.Forecast` binds `days` as an optional query string, so missing or malformed input reaches the same validation detail instead of failing model binding.

`Schedule.Build` converts a single clock reading into a local date. It advances by calendar days and ranks the same candidate set for each date. Empty days retain their positions.

| Mock | States |
|---|---|
| Ahead | [default](../../../mocks/pages/ahead/default.html) · [month](../../../mocks/pages/ahead/month.html) · [error](../../../mocks/pages/ahead/error.html) |

**Implementation references** — [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [GetForecastHandler.cs](../../../../backend/src/Oggio.Application/Outings/GetForecast/GetForecastHandler.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs) · [FeedStore.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs) · [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-040`](../../../specs/L2.md#l2-040-forecast-api) | `L1-009` | Given `days=7` or `days=30`, when `GET /api/forecast` is called, then it returns that many consecutive days starting with today in the household's time zone. |

<details>
<summary>L2-040: Forecast API · Implemented in the spec baseline</summary>

1. Given `days=7` or `days=30`, when `GET /api/forecast` is called, then it returns that many consecutive days starting with today in the household's time zone.
2. Given `days=14`, `days=0` or no value, when called, then it returns 400 "Choose 7 or 30 days."
3. Given 23:30 in America/Vancouver, which is already the next day in UTC, when called, then the first day is the Vancouver local date.

</details>

## Diagrams

### System context

The household’s local date anchors both forecast ranges.

![System context — Retrieve a local forecast](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state. Feed rows retain public observations.

![Containers — Retrieve a local forecast](diagrams/c4-container.png)

### Components

`GetForecastHandler` combines the household and stored listing facts before calling `Schedule.Build`.

![Components — Retrieve a local forecast](diagrams/c4-component.png)

### Class structure

The query count determines how many consecutive dates the schedule creates.

![Class structure — Retrieve a local forecast](diagrams/class-structure.png)

### Behaviour — Resolve the requested horizon

The first date follows local midnight even across a daylight saving transition.

![Behaviour — Resolve the requested horizon — Retrieve a local forecast](diagrams/sequence-resolve-the-requested-horizon.png)
