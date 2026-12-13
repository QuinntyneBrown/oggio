# Isolate development samples

## Overview

Sample listings are synthetic activities for exercising the local interface without public calendar access. Their badge distinguishes fixtures from verified events.

## Description

The API composition root passes a sample flag to `DataServices.AddOggioData` only in Development. `SampleListings.Read` creates Toronto examples relative to the supplied clock. Other configurations resolve `IListings` to `FeedStore`.

`Ranking.ForDay` assigns Sample and clears `VerifiedToday`. The target card presents Sample only and suppresses the placeholder URL.

| Mock | States |
|---|---|
| Today | [sample](../../../mocks/pages/today/sample.html) |

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [DataServices.cs](../../../../backend/src/Oggio.Infrastructure/DataServices.cs) · [SampleListings.cs](../../../../backend/src/Oggio.Infrastructure/SampleListings.cs) · [FeedStore.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-052`](../../../specs/L2.md#l2-052-development-samples) | `L1-011` | Given Development with `Samples=true`, when Today is requested for Toronto, then sample picks are labelled "Sample" and `verifiedToday` is false. |

<details>
<summary>L2-052: Development samples · Implemented in the spec baseline</summary>

1. Given Development with `Samples=true`, when Today is requested for Toronto, then sample picks are labelled "Sample" and `verifiedToday` is false.
2. Given any non-Development environment, when the API starts with `Samples=true`, then no sample listings are served.

</details>

## Diagrams

### System context

Developers can exercise the card layout with synthetic activities in a local environment.

![System context — Isolate development samples](diagrams/c4-context.png)

### Containers

The feature spans the HTTP API and relational storage. Feed rows retain public observations.

![Containers — Isolate development samples](diagrams/c4-container.png)

### Components

`DataServices` binds the listing interface to one provider according to the environment.

![Components — Isolate development samples](diagrams/c4-component.png)

### Class structure

The registration decision selects one listing provider for the process.

![Class structure — Isolate development samples](diagrams/class-structure.png)

### Behaviour — Choose a listing provider

An environment check prevents a production sample flag from selecting fixtures.

![Behaviour — Choose a listing provider — Isolate development samples](diagrams/sequence-choose-a-listing-provider.png)
