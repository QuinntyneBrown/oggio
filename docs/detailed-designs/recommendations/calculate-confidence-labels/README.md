# Calculate confidence labels

## Overview

Confidence describes the strength of evidence behind an outing. A day inherits the label of its highest-ranked pick.

## Description

`Confidence.Label` receives the day offset, verification age and count of agreeing source hosts. Day zero through 25 hours is Verified. Within 48 hours, days through three qualify as Likely. Days four through seven also require two hosts. Other cases receive Early look.

`Ranking` treats missing verification as 168 hours old. The same-local-date eligibility check still precedes Today’s label. `OutingDay.Confidence` returns No picks for an empty array.

| Mock | States |
|---|---|
| Ahead | [default](../../../mocks/pages/ahead/default.html) · [month](../../../mocks/pages/ahead/month.html) |
| Confidence explainer | [default](../../../mocks/dialogs/how-sure/default.html) |
| Today | [default](../../../mocks/pages/today/default.html) |

**Implementation references** — [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [Confidence.cs](../../../../backend/src/Oggio.Domain/Confidence.cs) · [OutingDay.cs](../../../../backend/src/Oggio.Domain/OutingDay.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-050`](../../../specs/L2.md#l2-050-confidence-labels) | `L1-011` | Given day 0 and last verification 25 hours ago or less, when labelled, then the label is "Verified". |
| [`L2-053`](../../../specs/L2.md#l2-053-day-label) | `L1-011` | Given a day with picks, when the forecast is built, then the day's label equals its first pick's label. |

<details>
<summary>L2-050: Confidence labels · Implemented in the spec baseline</summary>

1. Given day 0 and last verification 25 hours ago or less, when labelled, then the label is "Verified".
2. Given day 2 and verification 30 hours ago, when labelled, then it is "Likely".
3. Given day 6, verification 30 hours ago and 2 distinct source hosts, when labelled, then it is "Likely". With 1 host it is "Early look".
4. Given verification 49 hours ago, when labelled, then it is "Early look".

</details>

<details>
<summary>L2-053: Day label · Implemented in the spec baseline</summary>

1. Given a day with picks, when the forecast is built, then the day's label equals its first pick's label.
2. Given a day without picks, when built, then the label is "No picks".

</details>

## Diagrams

### System context

The household sees the certainty of the best pick for each date.

![System context — Calculate confidence labels](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Schedule`, `Ranking`, `Confidence` and `OutingDay`.

![Containers — Calculate confidence labels](diagrams/c4-container.png)

### Components

`Ranking` calls `Confidence.Label` for individual picks. `OutingDay` derives the daily result.

![Components — Calculate confidence labels](diagrams/c4-component.png)

### Class structure

The first pick determines the daily label, including when a second pick has different evidence.

![Class structure — Calculate confidence labels](diagrams/class-structure.png)

### Behaviour — Label the leading pick

The day label follows the first pick even when the alternative has stronger evidence.

![Behaviour — Label the leading pick — Calculate confidence labels](diagrams/sequence-label-the-leading-pick.png)
