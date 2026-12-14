# Configure travel limits

## Overview

A travel limit is the maximum one-way journey in minutes. Car availability determines whether Oggio estimates a walk or a drive.

## Description

`Onboarding.Path` emits `travel` after `cars` in both modes. `Wizard` restores the draft or saved minutes and otherwise starts at 25. The native range advances in 5-minute steps from 5 to 60 minutes. Its visible output and `aria-valuetext` track keyboard and pointer input.

`PUT /api/steps/travel` accepts a single minute string. `Onboarding.Save` rejects invalid increments. `Household.TravelLimit()` supplies the same bound to filtering and scoring. Legacy walkers retain 20 minutes and legacy drivers retain their band until replacement. The old 90+ band ranks at 120 minutes and opens at the slider maximum of 60 minutes for editing.

`StraightLine.Minutes` multiplies haversine kilometres by 1.25. Walking adds 1 minute at 4.5 km/h. Driving adds 4 minutes at 35 km/h. The driving hint inverts that formula and rounds to whole kilometres. The remaining copy change concerns the cars introduction.

| Mock | States |
|---|---|
| Setup · Cars | [default](../../../mocks/pages/setup-cars/default.html) · [loading](../../../mocks/pages/setup-cars/loading.html) · [error](../../../mocks/pages/setup-cars/error.html) · [submitting](../../../mocks/pages/setup-cars/submitting.html) |
| Setup · How far | [default](../../../mocks/pages/setup-travel/default.html) · [walk](../../../mocks/pages/setup-travel/walk.html) · [loading](../../../mocks/pages/setup-travel/loading.html) · [error](../../../mocks/pages/setup-travel/error.html) · [submitting](../../../mocks/pages/setup-travel/submitting.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [StraightLine.cs](../../../../backend/src/Oggio.Infrastructure/StraightLine.cs) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [Household.cs](../../../../backend/src/Oggio.Domain/Household.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-022`](../../../specs/L2.md#l2-022-cars) | `L1-006` | Given the `cars` question, when it renders, then it shows "How do you get about?", the lead "So we never pick something you can't reach, or that has you driving all afternoon.", and the single choice "None", "One", "Two or more". |
| [`L2-023`](../../../specs/L2.md#l2-023-travel-limit-slider) | `L1-006` | Given the `travel` question with cars ≠ "None", when it renders, then a slider labelled "Furthest you'll drive" runs from 5 to 60 minutes in steps of 5, defaults to 25, shows "{n} min" and has end labels "Round the corner" and "An hour". |
| [`L2-024`](../../../specs/L2.md#l2-024-travel-time-model) | `L1-006` | Given home and venue points, when travel minutes are computed, then distance = haversine × 1.25, walking = distance ÷ 4.5 km/h + 1 minute, driving = distance ÷ 35 km/h + 4 minutes, rounded up to a whole minute. |

<details>
<summary>L2-022: Cars · Implemented in the spec baseline</summary>

1. Given the `cars` question, when it renders, then it shows "How do you get about?", the lead "So we never pick something you can't reach, or that has you driving all afternoon.", and the single choice "None", "One", "Two or more".
2. Given any other value, when submitted, then the API returns 400 "Choose an option."

</details>

<details>
<summary>L2-023: Travel limit slider · Gap in the spec baseline</summary>

1. Given the `travel` question with cars ≠ "None", when it renders, then a slider labelled "Furthest you'll drive" runs from 5 to 60 minutes in steps of 5, defaults to 25, shows "{n} min" and has end labels "Round the corner" and "An hour".
2. Given cars = "None", when it renders, then the label is "Furthest you'll travel" and the helper reads "We'll stick to places you can walk to within {n} minutes."
3. Given cars ≠ "None", when the value changes, then the helper reads "About {km} km each way. We also leave time to get back for your regular plans.", where km is the straight-line distance the travel model (L2-024) covers in n minutes, rounded to the nearest whole km.
4. Given 0, 3, 65 or a non-multiple of 5, when submitted, then the API returns 400 "Choose an option."
5. Given the slider has focus, when the arrow keys are pressed, then the value changes by 5 and the new value is announced.

</details>

<details>
<summary>L2-024: Travel time model · Implemented in the spec baseline</summary>

1. Given home and venue points, when travel minutes are computed, then distance = haversine × 1.25, walking = distance ÷ 4.5 km/h + 1 minute, driving = distance ÷ 35 km/h + 4 minutes, rounded up to a whole minute.
2. Given cars = "None", when an outing is evaluated, then walking time is used and reasons say "walk". Otherwise driving time is used and reasons say "drive".

</details>

## Diagrams

### System context

The visitor sets a one-way limit for the travel mode selected by car availability.

![System context — Configure travel limits](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, browser services, the HTTP API and relational storage. The household row holds the private state.

![Containers — Configure travel limits](diagrams/c4-container.png)

### Components

`Wizard` stores minute strings. `Schedule` supplies travel estimates and `Ranking` checks them against `Household.TravelLimit`.

![Components — Configure travel limits](diagrams/c4-component.png)

### Class structure

The saved minute value connects the setup question to the route estimate and ranking cutoff.

![Class structure — Configure travel limits](diagrams/class-structure.png)

### Behaviour — Adjust the range

The driving hint shows about 10 km at the 25 minute default. Walking displays the selected time.

![Behaviour — Adjust the range — Configure travel limits](diagrams/sequence-adjust-the-range.png)

### Behaviour — Save a limit

The server accepts only a single five-minute increment within bounds.

![Behaviour — Save a limit — Configure travel limits](diagrams/sequence-save-a-limit.png)

### Behaviour — Apply the saved limit

Ranking compares the rounded travel estimate with the household limit.

![Behaviour — Apply the saved limit — Configure travel limits](diagrams/sequence-apply-the-saved-limit.png)
