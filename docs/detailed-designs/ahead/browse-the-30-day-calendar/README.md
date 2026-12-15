# Browse the 30-day calendar

## Overview

The calendar presents a rolling thirty-day range. A visitor selects a date to see the best available suggestion.

## Description

The proposed `MonthGrid` aligns the first date under its Monday-based weekday. It adds leading blanks, then one button per returned date. Calendar arithmetic operates on date components to avoid browser time-zone shifts.

A visible key explains the confidence dots. Accessible names combine date and label. The selected date drives the detail panel locally. A range change discards a stale selection.

**Proposed design elements** — `MonthGrid`, `ConfidenceMeter`.

| Mock | States |
|---|---|
| Ahead | [month](../../../mocks/pages/ahead/month.html) |

**Implementation references** — [forecast.ts](../../../../frontend/projects/forecast/src/lib/forecast/forecast.ts) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-042`](../../../specs/L2.md#l2-042-next-30-days-calendar) | `L1-009` | Given "Next 30 days", when it renders, then the intro "An early look. Most of these will change as organisers publish and confirm." and a Monday-first grid (M T W T F S S) show 30 day cells starting today. Leading cells before today are empty. |

<details>
<summary>L2-042: Next 30 days calendar · Gap in the spec baseline</summary>

1. Given "Next 30 days", when it renders, then the intro "An early look. Most of these will change as organisers publish and confirm." and a Monday-first grid (M T W T F S S) show 30 day cells starting today. Leading cells before today are empty.
2. Given each day cell, when it renders, then it shows the date and a mark for its label: three leaf dots for Verified, two ink dots for Likely, one faint dot for Early look. The number of dots tells them apart without colour. Its accessible name includes the date and the label text.
3. Given a day cell is activated, when the detail panel opens, then it shows "{Weekday} {d} {Month}" and the pick title with meter, or "Nothing yet — we'll keep looking."
4. Given the grid, when it renders, then a key shows "Verified", "Likely" and "Early look".

</details>

## Diagrams

### System context

The household explores thirty dates spanning one or two calendar months.

![System context — Browse the 30-day calendar](diagrams/c4-context.png)

### Containers

The Oggio web app boundary contains `Forecast`, `OutingsClient`, `MonthGrid` and `ConfidenceMeter`.

![Containers — Browse the 30-day calendar](diagrams/c4-container.png)

### Components

`MonthGrid` selects the entry for a date without changing the range held by `Forecast`.

![Components — Browse the 30-day calendar](diagrams/c4-component.png)

### Class structure

The selected date identifies a returned entry without a second fetch.

![Class structure — Browse the 30-day calendar](diagrams/class-structure.png)

### Behaviour — Switch to the calendar

Forecast replaces the week with a thirty-day grid after the range request succeeds.

![Behaviour — Switch to the calendar — Browse the 30-day calendar](diagrams/sequence-switch-to-the-calendar.png)

### Behaviour — Select a date

The selected cell reveals its title and meter or an empty-day explanation.

![Behaviour — Select a date — Browse the 30-day calendar](diagrams/sequence-select-a-date.png)
