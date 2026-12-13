# Report test coverage

## Overview

Code coverage records which application code runs during tests. The backend and browser libraries produce separate report formats.

## Description

The backend test command uses the XPlat collector and `coverage.runsettings`. It restricts collection to Domain and Application and excludes migrations and generated files. The result is Cobertura XML.

The Angular test target enables coverage for project library sources. The current test target specifies the source selection. The proposed configuration adds an explicit LCOV reporter to ensure the expected format. The reports describe execution without enforcing a percentage threshold. Requirement trace coverage remains an independent check.

**Implementation references** — [ci](../../../../ci) · [coverage.runsettings](../../../../backend/coverage.runsettings)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-108`](../../../specs/L2.md#l2-108-coverage-reporting) | `L1-024` | Given CI, when tests run, then Cobertura coverage is produced for `Oggio.Domain` and `Oggio.Application`, and lcov coverage for `frontend/projects/*/src/lib`. |

<details>
<summary>L2-108: Coverage reporting · Implemented in the spec baseline</summary>

1. Given CI, when tests run, then Cobertura coverage is produced for `Oggio.Domain` and `Oggio.Application`, and lcov coverage for `frontend/projects/*/src/lib`.

</details>

## Diagrams

### System context

The test engineer receives separate execution reports for the backend and Angular libraries.

![System context — Report test coverage](diagrams/c4-context.png)

### Containers

The CI runner boundary contains `ci`, `TestRunner` and `CoverageReport`.

![Containers — Report test coverage](diagrams/c4-container.png)

### Components

The test runners collect data during execution and write separate backend and frontend reports.

![Components — Report test coverage](diagrams/c4-component.png)

### Class structure

The report format and file scope depend on the test runner.

![Class structure — Report test coverage](diagrams/class-structure.png)

### Behaviour — Collect coverage reports

The two test runners emit reports with different source boundaries.

![Behaviour — Collect coverage reports — Report test coverage](diagrams/sequence-collect-coverage-reports.png)
