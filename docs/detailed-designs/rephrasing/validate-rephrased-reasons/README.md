# Validate rephrased reasons

## Overview

The original reason remains available throughout local inference. A replacement changes only display text for the selected pick.

## Description

`localReasons.explain` creates an English session with a 6000 ms abort signal. It checks the reply length, digit groups and travel mode. The target checks raw line breaks before trimming and matches the mode as a complete word.

A `finally` block destroys the session. `Today.rephrase` stores a copy in the revised map. Invalid text, errors or timeout restore the original and announce the fallback. The saved household and ranked order stay independent of the result.

| Mock | States |
|---|---|
| Today | [rephrasing](../../../mocks/pages/today/rephrasing.html) · [rephrased](../../../mocks/pages/today/rephrased.html) |
| Today message | [warning](../../../mocks/notifications/today-toast/warning.html) |

**Implementation references** — [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts) · [local-reasons.ts](../../../../frontend/projects/today/src/lib/local-reasons.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-074`](../../../specs/L2.md#l2-074-rephrase-safeguards) | `L1-016` | Given a model reply that is empty, over 135 characters, contains CR, LF, `<` or `>`, changes the sequence of digits, or omits the travel mode word, when validated, then the original reason is kept. |

<details>
<summary>L2-074: Rephrase safeguards · Implemented in the spec baseline</summary>

1. Given a model reply that is empty, over 135 characters, contains CR, LF, `<` or `>`, changes the sequence of digits, or omits the travel mode word, when validated, then the original reason is kept.
2. Given no reply within 6000 ms, when it times out, then the original reason is kept and "Local wording is unavailable." is announced.

</details>

## Diagrams

### System context

Oggio retains the original reason whenever a local rewrite fails its checks.

![System context — Validate rephrased reasons](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and browser services.

![Containers — Validate rephrased reasons](diagrams/c4-container.png)

### Components

Today displays the validated result from `localReasons` and retains the original pick.

![Components — Validate rephrased reasons](diagrams/c4-component.png)

### Class structure

The rephrasing contract returns text while the containing pick retains its original facts.

![Class structure — Validate rephrased reasons](diagrams/class-structure.png)

### Behaviour — Validate a reply

The original explanation stays visible while the model works.

![Behaviour — Validate a reply — Validate rephrased reasons](diagrams/sequence-validate-a-reply.png)
