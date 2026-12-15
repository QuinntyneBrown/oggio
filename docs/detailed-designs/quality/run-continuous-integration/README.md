# Run continuous integration

## Overview

Continuous integration checks a revision before review. The repository shares a local task script with the hosted workflow.

## Description

The [workflow](../../../../.github/workflows/ci.yml) starts on pull requests and pushes to `main`. Pull requests run the checks selected by the [input map](../../../../tools/checks.mjs). `main` runs them all. The [task script](../../../../ci) restores locked dependencies, builds Release with warnings as errors, runs xUnit and produces the Angular application.

The frontend job uploads production assets before lint, TypeScript and Vitest checks finish. The browser job downloads the artifact for the same run attempt and executes Playwright with axe. A missing artifact or a failed check fails the run. The workflow has read permissions and no deployment stage.

**Implementation references** — [ci.yml](../../../../.github/workflows/ci.yml) · [verify.yml](../../../../.github/workflows/verify.yml) · [ci](../../../../ci) · [ci.mjs](../../../../tools/ci.mjs) · [angular.json](../../../../frontend/angular.json) · [playwright.config.ts](../../../../frontend/playwright.config.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-107`](../../../specs/L2.md#l2-107-continuous-integration) | `L1-024` | Given a push or pull request, when CI runs, then it builds the backend with warnings as errors, runs xUnit, lints, type-checks, runs Vitest and runs Playwright with axe against the production build. |

<details>
<summary>L2-107: Continuous integration · Implemented in the spec baseline</summary>

1. Given a push or pull request, when CI runs, then it builds the backend with warnings as errors, runs xUnit, lints, type-checks, runs Vitest and runs Playwright with axe against the production build.
2. Given any failing check, when CI completes, then the run fails.
3. Given CI, when it runs, then no provisioning or deployment occurs.

</details>

## Diagrams

### System context

A submitted revision runs the relevant quality checks in the build environment.

![System context — Run continuous integration](diagrams/c4-context.png)

### Containers

The CI runner boundary contains `ci.yml`, `ci`, `AngularBuilder`, `TestRunner`, `Playwright` and `AxeBuilder`.

![Containers — Run continuous integration](diagrams/c4-container.png)

### Components

The workflow passes a production build artifact to `Playwright` and reports each job’s outcome.

![Components — Run continuous integration](diagrams/c4-component.png)

### Class structure

The browser job depends on the artifact from the same workflow attempt.

![Class structure — Run continuous integration](diagrams/class-structure.png)

### Behaviour — Verify a revision

The browser suite exercises the production artifact produced by the frontend job.

![Behaviour — Verify a revision — Run continuous integration](diagrams/sequence-verify-a-revision.png)
