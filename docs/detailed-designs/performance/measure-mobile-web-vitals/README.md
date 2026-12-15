# Measure mobile web vitals

## Overview

Mobile measurements cover the first welcome visit and the first useful daily result. They measure largest contentful paint, cumulative layout shift and total blocking time.

## Description

The proposed Lighthouse run uses the production SPA, simulated mid-tier hardware and 4G. A clean browser opens Welcome. A second scenario prepares a completed synthetic household with repeatable picks before measuring Today.

The lab report checks each route independently against 2.5 s, 0.1 and 200 ms respectively. A redirect to setup invalidates the Today measurement. The lab collects no real family data.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) |
| Today | [default](../../../mocks/pages/today/default.html) |

**Welcome and Today** are measured by `node tools/vitals.mjs` ([settings and results](../../../test-plans/web-vitals.md)). Welcome: median LCP 2 386 ms, CLS 0, TBT 187 ms. Today, with a seeded household and a verified pick: LCP 2 445 ms, CLS 0.011, TBT 180 ms. All are within budget. The change needs no new screen, so `docs/mocks` and `docs/design-system` are unchanged.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-099`](../../../specs/L2.md#l2-099-web-vitals) | `L1-022` | Given a Lighthouse mobile run (simulated mid-tier phone, 4G) on Welcome and Today, when measured, then LCP ≤ 2.5 s, CLS ≤ 0.1 and Total Blocking Time ≤ 200 ms. |

<details>
<summary>L2-099: Web vitals · Gap in the spec baseline</summary>

1. Given a Lighthouse mobile run (simulated mid-tier phone, 4G) on Welcome and Today, when measured, then LCP ≤ 2.5 s, CLS ≤ 0.1 and Total Blocking Time ≤ 200 ms.

</details>

## Diagrams

### System context

A test engineer measures the experience of a mobile visitor on two entry screens.

![System context — Measure mobile web vitals](diagrams/c4-context.png)

### Containers

The feature spans the build and test tools and browser services.

![Containers — Measure mobile web vitals](diagrams/c4-container.png)

### Components

`Lighthouse` measures each entry screen in a controlled browser session.

![Components — Measure mobile web vitals](diagrams/c4-component.png)

### Class structure

The lab captures rendering and main-thread metrics for the selected route.

![Class structure — Measure mobile web vitals](diagrams/class-structure.png)

### Behaviour — Measure both entry views

The harness verifies the rendered destination before comparing metrics.

![Behaviour — Measure both entry views — Measure mobile web vitals](diagrams/sequence-measure-both-entry-views.png)
