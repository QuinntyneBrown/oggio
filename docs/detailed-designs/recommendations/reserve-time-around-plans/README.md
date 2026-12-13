# Reserve time around plans

## Overview

A buffer is time reserved on each side of a weekly plan. Even a lesson for one child blocks the household’s shared time.

## Description

The proposed schedule resolves optional `Where` text against the local catalog. A point-to-point overload of `StraightLine.Minutes` measures travel between home and the plan location. An absent or unmatched location reserves 15 minutes on each side.

`Ranking.Conflicts` compares the widened plan with departure through return. It considers neighboring dates when padding crosses midnight. A return exactly at the buffered start is allowed. The attendee affects the explanation only.

| Mock | States |
|---|---|
| Plans | [default](../../../mocks/pages/plans/default.html) |
| Add or change a plan | [edit](../../../mocks/dialogs/plan-editor/edit.html) |
| Today | [empty](../../../mocks/pages/today/empty.html) |

**Implementation references** — [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [Place.cs](../../../../backend/src/Oggio.Domain/Place.cs) · [StraightLine.cs](../../../../backend/src/Oggio.Infrastructure/StraightLine.cs) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [Commitment.cs](../../../../backend/src/Oggio.Domain/Commitment.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-049`](../../../specs/L2.md#l2-049-plan-buffer-and-who-goes) | `L1-010` | Given a plan with no Where, or a Where that does not resolve to a catalog place, when conflicts are checked, then the plan window is widened by 15 minutes on each side. |

<details>
<summary>L2-049: Plan buffer and Who goes · Gap in the spec baseline</summary>

1. Given a plan with no Where, or a Where that does not resolve to a catalog place, when conflicts are checked, then the plan window is widened by 15 minutes on each side.
2. Given a Where that resolves to a catalog place, when conflicts are checked, then the plan window is widened on each side by the travel minutes between home and that place.
3. Given a plan for "Leo" only, when conflicts are checked, then it blocks the whole household.

</details>

## Diagrams

### System context

The household’s timetable includes time to reach and leave existing commitments.

![System context — Reserve time around plans](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Schedule`, `Place`, `StraightLine`, `Ranking` and `Commitment`.

![Containers — Reserve time around plans](diagrams/c4-container.png)

### Components

`Schedule` resolves the plan destination before `Ranking` compares the two occupied intervals.

![Components — Reserve time around plans](diagrams/c4-component.png)

### Class structure

A resolved destination changes the size of the plan buffer.

![Class structure — Reserve time around plans](diagrams/class-structure.png)

### Behaviour — Calculate a conflict

Both the outing and the plan reserve travel time before the overlap check.

![Behaviour — Calculate a conflict — Reserve time around plans](diagrams/sequence-calculate-a-conflict.png)
