# Enforce bundle budgets

## Overview

A bundle budget sets warning and error sizes for assets delivered to the browser. Route splitting keeps optional screens out of the initial download.

## Description

The production target in `angular.json` checks the initial build at 500 kB and 1 MB. It checks each component stylesheet at 4 kB and 8 kB. The build reports warnings at the lower boundaries and fails above the upper boundaries.

`app.routes.ts` loads features dynamically. [Setup's routes](../../../../frontend/projects/oggio/src/app/setup-group/setup.routes.ts) have a file of their own, which brings Privacy and its dialog with the first question. The reason provider imports the local implementation when invoked. A browser trace verifies these requests against the production build. A [check of the real configuration](../../../../tools/pipeline.test.mjs) allows only Welcome and Today in the first download, and it runs whenever a file it reads changes.

**Implementation references** — [ci](../../../../ci) · [angular.json](../../../../frontend/angular.json) · [playwright.config.ts](../../../../frontend/playwright.config.ts) · [reasons.ts](../../../../frontend/projects/today/src/lib/reasons.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-098`](../../../specs/L2.md#l2-098-bundle-budgets) | `L1-022` | Given a production build, when the initial bundle exceeds 500 kB, then the build warns. Above 1 MB it fails. |

<details>
<summary>L2-098: Bundle budgets · Implemented in the spec baseline</summary>

1. Given a production build, when the initial bundle exceeds 500 kB, then the build warns. Above 1 MB it fails.
2. Given any component stylesheet over 4 kB, when built, then it warns. Over 8 kB it fails.
3. Given the initial load, when the network is inspected, then the feature routes and the rephrase code load only when needed.

</details>

## Diagrams

### System context

Build maintainers regulate the assets delivered on a first visit.

![System context — Enforce bundle budgets](diagrams/c4-context.png)

### Containers

The feature spans the build and test tools and the Angular application.

![Containers — Enforce bundle budgets](diagrams/c4-container.png)

### Components

The Angular compiler evaluates budgets. `Playwright` observes which chunks the browser requests.

![Components — Enforce bundle budgets](diagrams/c4-component.png)

### Class structure

The compiler enforces file-size limits and the browser verifies deferred requests.

![Class structure — Enforce bundle budgets](diagrams/class-structure.png)

### Behaviour — Check production output

The Angular builder evaluates initial scripts separately from component styles.

![Behaviour — Check production output — Enforce bundle budgets](diagrams/sequence-check-production-output.png)

### Behaviour — Check deferred loading

Network inspection distinguishes initial resources from optional code.

![Behaviour — Check deferred loading — Enforce bundle budgets](diagrams/sequence-check-deferred-loading.png)
