# Browse the 30-day calendar

## Overview

A rolling range of thirty days. A visitor chooses a date to see what Oggio suggests for it.

## Description

`DatePicker` aligns the first date under its Monday-based weekday, then adds one button for each returned date. It works on date components, so the browser’s time zone cannot shift a day.

Each button’s name gives the date, the confidence and the day’s pick. The number is its only visible text. From XL the cell is tall enough to show the pick’s title too. The title is drawn over the cell rather than inside the button, so that the button’s visible label stays part of its name. A key under the grid explains the confidence dots.

Choosing a date makes no request. `DayPanel` shows that day in one card: the first pick with its details and listing, the second pick, and a button to browse the day’s other outings. Only the date, title and confidence are announced. The card follows the grid, and sits beside it from LG with the [confidence explanations](../explain-forecast-confidence/README.md) below it. At MD the two sit side by side under the grid. A change of range discards the selection.

**Design elements** — `DatePicker`, `DayPanel`, `EventCard`, `ConfidenceMeter`.

| Mock | States |
|---|---|
| Ahead | [month](../../../mocks/pages/ahead/month.html) |

**Implementation references** — [forecast.ts](../../../../frontend/projects/forecast/src/lib/forecast/forecast.ts) · [outings-client.ts](../../../../frontend/projects/api/src/lib/outings-client.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-042`](../../../specs/L2.md#l2-042-next-30-days-calendar) | `L1-009` | Given "Next 30 days", when it renders, then the intro "An early look. Most of these will change as organisers publish and confirm." and a Monday-first grid show 30 day cells starting today. Leading cells before today are empty. The columns are headed M T W T F S S on phones and Mon to Sun from MD. |

<details>
<summary>L2-042: Next 30 days calendar</summary>

1. Given "Next 30 days", when it renders, then the intro "An early look. Most of these will change as organisers publish and confirm." and a Monday-first grid show 30 day cells starting today. Leading cells before today are empty. The columns are headed M T W T F S S on phones and Mon to Sun from MD.
2. Given each day cell, when it renders, then it shows the date and a mark for its label: three leaf dots for Verified, two ink dots for Likely, one faint dot for Early look. The number of dots tells them apart without colour. Its accessible name includes the date, the label text and the title of the day's pick. From XL the cell also shows that title on one line.
3. Given a day cell is activated, when the card for that day opens, then it shows "{Weekday} {d} {Month}" and the pick title with meter, or "Nothing yet — we'll keep looking." A pick also shows its place, time, travel, price, reason and listing. The day's second pick and a button to browse every outing that day follow in the same card. The card comes after the grid, and sits beside it from LG.
4. Given the grid, when it renders, then a key shows "Verified", "Likely" and "Early look".

</details>

## Diagrams

### System context

The household explores thirty dates spanning one or two calendar months.

![System context — Browse the 30-day calendar](diagrams/c4-context.png)

### Containers

The Oggio web app boundary contains `Forecast`, `OutingsClient`, `DatePicker`, `DayPanel`, `EventCard` and `ConfidenceMeter`.

![Containers — Browse the 30-day calendar](diagrams/c4-container.png)

### Components

`DatePicker` selects a date without changing the range held by `Forecast`. `Forecast` passes that day to `DayPanel` and places the second pick, an `EventCard`, inside it.

![Components — Browse the 30-day calendar](diagrams/c4-component.png)

### Class structure

The selected date identifies a returned entry without a second fetch.

![Class structure — Browse the 30-day calendar](diagrams/class-structure.png)

### Behaviour — Switch to the calendar

A blank grid holds the place of the days until the range request succeeds. The first date then starts as the chosen one.

![Behaviour — Switch to the calendar — Browse the 30-day calendar](diagrams/sequence-switch-to-the-calendar.png)

### Behaviour — Select a date

The chosen day’s card shows its picks, or says that nothing fits yet.

![Behaviour — Select a date — Browse the 30-day calendar](diagrams/sequence-select-a-date.png)
