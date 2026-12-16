# Filter unsuitable activities

## Overview

A candidate pairs a public listing with its one-way travel estimate. Eligibility rules remove impossible outings before preference scoring.

## Description

`Schedule.Build` converts the clock to the household zone and computes travel once per listing. `Ranking.ForDay` compares the local start date, departure instant, positive duration, travel limit and every child’s age. A departure exactly at the current instant remains possible.

Today requires verification on the same local date, no later than the request. Future days admit unverified candidates. Every weekday reached by the round trip or a [plan buffer](../reserve-time-around-plans/README.md) participates in the conflict check. A [today plan](../../plans/add-an-outing-to-todays-plans/README.md) reserves its own trip out and back on its date and never rules out the outing it was made from. `Ranking.Eligible` can leave the children at home for the sitter carousel, which skips the age range and the need for a child. Only eligible outings move on to scoring.

| Mock | States |
|---|---|
| Today | [empty](../../../mocks/pages/today/empty.html) |
| Ahead | [default](../../../mocks/pages/ahead/default.html) |

**Implementation references** — [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [StraightLine.cs](../../../../backend/src/Oggio.Infrastructure/StraightLine.cs) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [Household.cs](../../../../backend/src/Oggio.Domain/Household.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-044`](../../../specs/L2.md#l2-044-exclusion-rules) | `L1-010` | Exclusion rules |

<details>
<summary>L2-044: Exclusion rules · Implemented in the spec baseline</summary>

An event is excluded when any of these is true:
- its local start date is not the target date
- start − travel is earlier than now
- end ≤ start
- the target date is today and the event was not verified on today's local date
- travel minutes exceed the household limit
- any child's age is outside [MinAge, MaxAge], or a child is required and the household has none
- [start − travel, end + travel], including the plan buffer (L2-049), overlaps a weekly plan on any weekday it spans
- the same window overlaps a today plan, a one-off plan the household added from a pick (L2-241), on the date of that plan

1. Given an event 31 minutes away and a limit of 30, when ranked, then it is excluded.
2. Given a child aged 4 and an event for ages 6–12, when ranked, then it is excluded.
3. Given a plan on Saturday 13:00–14:00 and an event 14:00–15:00 that is 10 minutes away, when ranked for Saturday, then it is excluded.
4. Given a today event verified yesterday only, when ranked for today, then it is excluded. The same event ranked for tomorrow is eligible.
5. Given now is 10:50 and an event starting at 11:00 is 15 minutes away, when ranked, then it is excluded.
6. Given a today plan 11:00 – 12:00 and an event 11:30 – 12:30 that is 10 minutes away, when ranked for today, then it is excluded. The planned event itself is not excluded by its own plan.
7. Given the weekend carousel (L2-246) and the sitter carousel (L2-245), when they are filled, then the first rule is judged against the event's own date, and the rules about a child's age and about a required child are not applied to the sitter carousel. Every other rule applies to both.

</details>

## Diagrams

### System context

Oggio removes events the household cannot attend before it compares preferences.

![System context — Filter unsuitable activities](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Schedule`, `StraightLine`, `Ranking` and `Household`.

![Containers — Filter unsuitable activities](diagrams/c4-container.png)

### Components

`StraightLine` computes the travel estimate before `Ranking` evaluates household constraints.

![Components — Filter unsuitable activities](diagrams/c4-component.png)

### Class structure

Travel and age constraints apply to every candidate in the selected day.

![Class structure — Filter unsuitable activities](diagrams/class-structure.png)

### Behaviour — Check eligibility

Any single exclusion removes a candidate before scoring.

![Behaviour — Check eligibility — Filter unsuitable activities](diagrams/sequence-check-eligibility.png)
