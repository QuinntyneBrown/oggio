# Trace acceptance tests

## Overview

A trace header identifies the requirements exercised by an acceptance test file. The coverage check compares those identifiers with the current detailed specification.

## Description

The proposed `TraceCheck` reads xUnit, Vitest and Playwright acceptance files. It parses the opening Acceptance Test, Traces to and Description comments. Each listed identifier resolves to an L2 heading. Unknown identifiers or missing headers fail the check.

The check compares the union of referenced IDs to the Implemented set in the specification. It reports uncovered IDs and offending paths separately. A workflow trigger includes changes to specs and tests so a documentation edit can reveal a missing test.

**Proposed design elements** — `TraceCheck`.

**Report command** — `node tools/trace.mjs` ([source](../../../../tools/trace.mjs), [fixtures](../../../../tools/trace.test.mjs)) implements the parser and prints per-suite file and distinct-requirement totals, offending paths, and uncovered implemented IDs. It only reports; the CI gate follows the coverage work. It adds no screen, so `docs/mocks` and `docs/design-system` are unchanged.

**Unit-only convention** — A spec that checks a parser or helper with no implemented L2 behaviour of its own opens with `// Unit Test: <what it checks>` instead of an acceptance header. The report counts it separately and it never claims coverage. A spec that asserts user-visible or API behaviour must carry the three acceptance lines with specific IDs. The component catalog check and the tests of developer tools under `tools/families` are unit-only.

**Helper convention** — An xUnit file with no `[Fact]` or `[Theory]` is a fixture or helper (`Clock`, `FakeListings`, `FamilyHost`, `WebStub`). The report counts it apart and it claims no coverage. A comment inside a test body or a helper method never creates a trace; only the three opening lines do.

**Implementation references** — [trace.mjs](../../../../tools/trace.mjs) · [ci.yml](../../../../.github/workflows/ci.yml)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-106`](../../../specs/L2.md#l2-106-acceptance-test-traceability) | `L1-024` | Given any xUnit, Vitest or Playwright acceptance test file, when inspected, then it begins with a comment that lists `Traces to:` with one or more existing L2 IDs. |

<details>
<summary>L2-106: Acceptance test traceability · Gap in the spec baseline</summary>

1. Given any xUnit, Vitest or Playwright acceptance test file, when inspected, then it begins with a comment that lists `Traces to:` with one or more existing L2 IDs.
2. Given the requirements, when a coverage script runs in CI, then every L2 with status Implemented is named by at least one test, and the build fails otherwise.

</details>

## Diagrams

### System context

The test engineer maps acceptance files to the requirements they exercise.

![System context — Trace acceptance tests](diagrams/c4-context.png)

### Containers

The CI runner boundary contains `ci.yml` and `TraceCheck`.

![Containers — Trace acceptance tests](diagrams/c4-container.png)

### Components

`TraceCheck` compares the status list with identifiers collected from acceptance files.

![Components — Trace acceptance tests](diagrams/c4-component.png)

### Class structure

The coverage check compares the implemented and referenced identifier sets.

![Class structure — Trace acceptance tests](diagrams/class-structure.png)

### Behaviour — Check acceptance coverage

A valid header still leaves a failure when an implemented requirement lacks a test.

![Behaviour — Check acceptance coverage — Trace acceptance tests](diagrams/sequence-check-acceptance-coverage.png)

The report also reads the Node tests under `tools/`: `tools/pipeline.test.mjs` checks the bundle budgets, lazy routes, pull request versus main workflows and coverage settings against the real configuration. Developer-tool tests with no product requirement are marked `// Unit Test:`.

**Gate.** `./ci trace` (`node tools/trace.mjs --check`) runs as the `trace` job of the verification workflow, on every pull request and main commit and on spec-only and test-only changes. It prints each offending path or requirement ID and exits 1. The same job [checks the design index](../../../../tools/designs-check.mjs): every requirement, feature design and mock state is listed, and the totals match. It never reuses a saved result. No mock or design-system change is needed.
