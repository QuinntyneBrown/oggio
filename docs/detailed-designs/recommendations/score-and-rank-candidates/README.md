# Score and rank candidates

## Overview

A score orders feasible outings by interest, cost, travel and freshness. The same household, clock and listings produce the same two leading results.

## Description

`Ranking.ForDay` counts matching person-interest pairs. The base score begins at 50. Three matches exhaust the interest boost. A free event verified now with one match and zero travel scores 98. Each additional match contributes 24 until the cap. The price and freshness terms apply before the final cutoff.

The proposed catalog adds community keywords and local worship windows. A matching title adds 10. A travel-inclusive overlap deducts 15. Explicit plan conflicts exclude first. A skipped or neutral preference contributes zero. The keyword lists are `<TO SUPPLY>`.

The threshold applies after adjustments. Remaining candidates sort by descending score, ascending start instant and ordinal title. The projection takes two.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [one](../../../mocks/pages/today/one.html) |

**Implementation references** — [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [Household.cs](../../../../backend/src/Oggio.Domain/Household.cs) · [Catalog.cs](../../../../backend/src/Oggio.Domain/Catalog.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-045`](../../../specs/L2.md#l2-045-scoring) | `L1-010` | Scoring |
| [`L2-046`](../../../specs/L2.md#l2-046-faith-in-ranking) | `L1-010` | Faith in ranking |
| [`L2-047`](../../../specs/L2.md#l2-047-pick-limit-and-determinism) | `L1-010` | Given identical household, listings and clock, when Today is requested twice, then both responses are identical. |

<details>
<summary>L2-045: Scoring · Implemented in the spec baseline</summary>

Score = 50 + 24 × min(3, interest matches) − 30 × travel ÷ limit + price term + freshness. Here:
- price term = +12 if free, 0 if unknown, −min(20, price ÷ 3) if paid
- freshness = max(0, 12 − hours since verification ÷ 4), with unverified counted as 168 hours

1. Given a free event, 0 travel minutes, 1 interest match and verified now, when scored, then the score is 98.
2. Given a score below 35, when ranked, then the event is excluded.
3. Given two events with equal score, when ordered, then the earlier start comes first. If starts are equal, the ordinal title order decides.

</details>

<details>
<summary>L2-046: Faith in ranking · Gap in the spec baseline</summary>

The catalog holds, per faith, festival and community keywords and typical worship windows:
- Christian and Catholic: Sunday 09:00–12:00
- Jewish: Saturday 09:00–12:00
- Muslim: Friday 12:00–14:00
- Others: no window

1. Given faith "Catholic" and an event whose title matches a Catholic keyword, when scored, then 10 is added.
2. Given faith "Catholic" and an event whose window [start − travel, end + travel] overlaps Sunday 09:00–12:00, when scored, then 15 is subtracted. The event is not excluded.
3. Given the household has its own weekly plan covering the worship window, when ranked, then L2-044 exclusion applies and the penalty is not added on top.
4. Given no faith, "No faith" or "Something else", when scored, then no faith adjustment applies.

</details>

<details>
<summary>L2-047: Pick limit and determinism · Implemented in the spec baseline</summary>

1. Given identical household, listings and clock, when Today is requested twice, then both responses are identical.
2. Given five qualifying events, when ranked, then only the two highest are returned.

</details>

## Diagrams

### System context

Oggio orders feasible outings according to household preferences and current evidence.

![System context — Score and rank candidates](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Schedule`, `Ranking`, `Household` and `Catalog`.

![Containers — Score and rank candidates](diagrams/c4-container.png)

### Components

`Ranking` combines the household’s stated interests with catalog rules and listing evidence.

![Components — Score and rank candidates](diagrams/c4-component.png)

### Class structure

The preference inputs affect the numeric score before the two-pick limit.

![Class structure — Score and rank candidates](diagrams/class-structure.png)

### Behaviour — Apply preference weights

A worship window adjusts a score only after mandatory exclusions.

![Behaviour — Apply preference weights — Score and rank candidates](diagrams/sequence-apply-preference-weights.png)
