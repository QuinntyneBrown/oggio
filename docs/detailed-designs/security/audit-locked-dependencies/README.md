# Audit locked dependencies

## Overview

Dependency checks make builds reproducible and prevent promotion of packages with known high or critical findings.

## Description

The shared verification workflow runs an audit job on every revision. The [ci](../../../../ci) task first restores NuGet in locked mode, so the report evaluates exactly the locked packages. It then runs `dotnet list package --vulnerable --include-transitive --format json` and `npm audit --audit-level=high --json`, and [audit.mjs](../../../../tools/audit.mjs) evaluates both machine-readable reports. Direct and transitive packages are covered in each ecosystem.

A high or critical finding in either report fails the job with package, version, project, advisory and transitive evidence. An unavailable or malformed report also fails: the task reports the audit as unusable instead of passing silently. The audit runs separately from installation because npm installation suppresses its automatic audit.

Acceptance fixtures in [ci.test.mjs](../../../../tools/ci.test.mjs) cover clean, moderate, high, critical, malformed and failed reports without live vulnerable packages.

**Implementation references** — [verify.yml](../../../../.github/workflows/verify.yml) · [ci.yml](../../../../.github/workflows/ci.yml) · [ci](../../../../ci) · [ci.mjs](../../../../tools/ci.mjs) · [audit.mjs](../../../../tools/audit.mjs) · [ci.test.mjs](../../../../tools/ci.test.mjs)

**Mocks** — The dependency check has no user-visible state, so `docs/mocks` and `docs/design-system` have no new screens, states or component APIs. This was verified against the manifest and component register on 15 December 2026.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-095`](../../../specs/L2.md#l2-095-supply-chain) | `L1-021` | Given CI, when restoring, then NuGet uses locked mode and npm uses the lockfile, and a known high or critical vulnerability in a direct or transitive package fails the build. |

<details>
<summary>L2-095: Supply chain · Implemented in the spec baseline</summary>

1. Given CI, when restoring, then NuGet uses locked mode and npm uses the lockfile.
2. Given CI, when a dependency has a known high or critical vulnerability (`dotnet list package --vulnerable`, `npm audit --audit-level=high`), then the build fails.

</details>

## Diagrams

### System context

Build maintainers receive dependency findings before accepting a revision.

![System context — Audit locked dependencies](diagrams/c4-context.png)

### Containers

The CI runner boundary contains `verify.yml`, `ci`, `NuGet` and `npm`.

![Containers — Audit locked dependencies](diagrams/c4-container.png)

### Components

The audit job runs the `ci` task, which executes the locked restore and each ecosystem’s audit report.

![Components — Audit locked dependencies](diagrams/c4-component.png)

### Class structure

Separate package managers supply audit results to one build decision.

![Class structure — Audit locked dependencies](diagrams/class-structure.png)

### Behaviour — Audit both dependency graphs

Locked restore precedes the severity check for each ecosystem, and an unusable report fails the job.

![Behaviour — Audit both dependency graphs — Audit locked dependencies](diagrams/sequence-audit-both-dependency-graphs.png)
