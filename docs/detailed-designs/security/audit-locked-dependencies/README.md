# Audit locked dependencies

## Overview

Dependency checks make builds reproducible and prevent promotion of packages with known high or critical findings.

## Description

The repository runs locked NuGet restore and `npm ci`. The proposed audit runs separately from installation because npm installation currently suppresses its automatic audit.

The .NET job parses severity from the machine-readable vulnerable package report. The frontend runs `npm audit --audit-level=high`. A high or critical result or an incomplete audit fails the corresponding job with package-level evidence.

**Implementation references** — [ci.yml](../../../../.github/workflows/ci.yml) · [ci](../../../../ci)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-095`](../../../specs/L2.md#l2-095-supply-chain) | `L1-021` | Given CI, when restoring, then NuGet uses locked mode and npm uses the lockfile. |

<details>
<summary>L2-095: Supply chain · Partial in the spec baseline</summary>

1. Given CI, when restoring, then NuGet uses locked mode and npm uses the lockfile.
2. Given CI, when a dependency has a known high or critical vulnerability (`dotnet list package --vulnerable`, `npm audit --audit-level=high`), then the build fails.

</details>

## Diagrams

### System context

Build maintainers receive dependency findings before accepting a revision.

![System context — Audit locked dependencies](diagrams/c4-context.png)

### Containers

The CI runner boundary contains `ci.yml`, `ci`, `NuGet` and `npm`.

![Containers — Audit locked dependencies](diagrams/c4-container.png)

### Components

The build script executes ecosystem-specific restore and audit commands in separate jobs.

![Components — Audit locked dependencies](diagrams/c4-component.png)

### Class structure

Separate package managers supply audit results to one build decision.

![Class structure — Audit locked dependencies](diagrams/class-structure.png)

### Behaviour — Audit both dependency graphs

Locked restore precedes the severity check for each ecosystem.

![Behaviour — Audit both dependency graphs — Audit locked dependencies](diagrams/sequence-audit-both-dependency-graphs.png)
