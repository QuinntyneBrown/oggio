# Offer on-device rephrasing

## Overview

Rephrasing lets a visitor request alternative wording for a reason using a model already available on the device.

## Description

`REASONS` supplies the `Reasoner` interface. The current synchronous check verifies the secure context and existence of `LanguageModel`. The target adds an asynchronous English availability check before displaying the button.

Activation loads `local-reasons` dynamically. `localReasons.explain` checks availability again before session creation. Missing, downloading or downloadable models leave the standard text in place. The browser initiates no download.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [rephrasing](../../../mocks/pages/today/rephrasing.html) |
| Today message | [warning](../../../mocks/notifications/today-toast/warning.html) |

**Implementation references** — [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts) · [reasons.ts](../../../../frontend/projects/today/src/lib/reasons.ts) · [local-reasons.ts](../../../../frontend/projects/today/src/lib/local-reasons.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-073`](../../../specs/L2.md#l2-073-rephrase-availability) | `L1-016` | Given a secure context whose `LanguageModel.availability` reports "available" for English, when Today renders with picks, then a "Rephrase on this device" button is shown. |

<details>
<summary>L2-073: Rephrase availability · Implemented in the spec baseline</summary>

1. Given a secure context whose `LanguageModel.availability` reports "available" for English, when Today renders with picks, then a "Rephrase on this device" button is shown.
2. Given `LanguageModel` is absent or the context is insecure, when Today renders, then the button is not shown and the rephrasing code is not downloaded.
3. Given the model is "downloadable" or "downloading", when activated, then no download starts and the standard wording remains.

</details>

## Diagrams

### System context

A visitor can request local wording when a compatible English model is already available.

![System context — Offer on-device rephrasing](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and browser services.

![Containers — Offer on-device rephrasing](diagrams/c4-container.png)

### Components

The `REASONS` provider defers local inference until the visitor activates the action.

![Components — Offer on-device rephrasing](diagrams/c4-component.png)

### Class structure

The provider defers loading the implementation until activation.

![Class structure — Offer on-device rephrasing](diagrams/class-structure.png)

### Behaviour — Check readiness

The browser exposes the action only when English inference is ready.

![Behaviour — Check readiness — Offer on-device rephrasing](diagrams/sequence-check-readiness.png)

### Behaviour — Activate local wording

A second check handles availability changes between render and activation.

![Behaviour — Activate local wording — Offer on-device rephrasing](diagrams/sequence-activate-local-wording.png)
