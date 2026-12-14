# Explain a recommendation

## Overview

A reason explains a suggestion using a household interest or the available travel time. A second sentence relates it to a recent commitment when the timing fits.

## Description

`Ranking.ForDay` gives `ReasonText` the first matching person and interest, travel minutes and mode. When nobody matches, the explanation describes a walk or drive that fits the schedule.

Each pick uses its own start time. `Commitment.WindowsOn` supplies the same local plan times used by the conflict check. Of the plans ending in the previous 120 elapsed minutes on that local date, the most recent supplies the second sentence. A named attendee gives “It starts after Ada’s Ballet.” A plan for Everyone gives “It starts after Ballet.”

The formatter removes markup and normalizes line breaks. It shortens the title at a word boundary or, for a long single word, a complete text element. If the attendee’s name would leave no room for a title, it shortens that name too. The explanation stays within 135 characters including punctuation. Only this text reaches optional local rephrasing.

The API returns the complete plain title separately as `pick.afterPlan`. Ahead displays it for the top pick, even when the explanation ends in an ellipsis. The day’s `planLabel` still supplies context for an empty day.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [edge](../../../mocks/pages/today/edge.html) |
| Ahead | [default](../../../mocks/pages/ahead/default.html) |

**Implementation references** — [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [ReasonText.cs](../../../../backend/src/Oggio.Domain/ReasonText.cs) · [Commitment.cs](../../../../backend/src/Oggio.Domain/Commitment.cs) · [Ahead](../../../../frontend/projects/forecast/src/lib/forecast/forecast.html) · [Acceptance checks](../../../test-plans/see-why-it-fits.md)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-048`](../../../specs/L2.md#l2-048-reasons) | `L1-010` | Given Leo loves Swimming and the event is a 9-minute drive, when the reason is built, then it reads "Leo loves swimming, a 9-minute drive away." |

<details>
<summary>L2-048: Reasons · Partial in the spec baseline</summary>

1. Given Leo loves Swimming and the event is a 9-minute drive, when the reason is built, then it reads "Leo loves swimming, a 9-minute drive away."
2. Given no interest match, when built, then it reads "A {N}-minute {walk|drive} that fits your schedule."
3. Given the event starts within 2 hours after a plan ends that day, when built, then it appends " It starts after {who}'s {plan title}." (for "Everyone", " after {plan title}").
4. Given any reason, when built, then it is one sentence or two, at most 135 characters, and contains no HTML.

</details>

## Diagrams

### System context

The household receives a short explanation for each suggested outing.

![System context — Explain a recommendation](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Ranking`, `ReasonText` and `Commitment`.

![Containers — Explain a recommendation](diagrams/c4-container.png)

### Components

`ReasonText` uses the preceding commitment only when it qualifies for the second sentence.

![Components — Explain a recommendation](diagrams/c4-component.png)

### Class structure

The formatter combines an interest match with optional plan context.

![Class structure — Explain a recommendation](diagrams/class-structure.png)

### Behaviour — Compose a reason

A plan ending just before an outing gives the household a concrete scheduling cue.

![Behaviour — Compose a reason — Explain a recommendation](diagrams/sequence-compose-a-reason.png)
