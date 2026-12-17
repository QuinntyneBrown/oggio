# Configure travel limits

## Overview

A travel limit is the maximum one-way journey in minutes. Car availability determines whether Oggio estimates a walk or a drive.

## Description

`SetupGroup` and the Household editor both use `DrivingFields`. Three [choice cards](../../../design-system/components/choice-card.html) select the car count. The range label, helper and reach follow the selected mode. The screen restores the saved choices and otherwise starts with one car and 25 minutes. Switching modes keeps the chosen minutes. The native range advances in 5-minute steps from 5 to 60 minutes. Its visible output and `aria-valuetext` track keyboard and pointer input.

`PUT /api/steps/driving` accepts `{ "cars": 0, "minutes": 25 }`. The car count is 0, 1 or 2, with 2 meaning two or more (L2-230). `EditGroupHandler` validates both values together through `Onboarding.SaveGroup` for setup and `Onboarding.Edit` for Household. A rejected field leaves both earlier values intact. Setup continues to Weekly plans. An edit returns to Household. `Household.TravelLimit()` supplies the same bound to filtering and scoring. Legacy walkers retain 20 minutes and legacy drivers retain their band until replacement. The old 90+ band retains 120 minutes. The thumb sits at 60 and a note explains that the saved limit applies until the slider moves.

`StraightLine.Minutes` multiplies haversine kilometres by 1.25. Walking adds 1 minute at 4.5 km/h. Driving adds 4 minutes at 35 km/h. The reach calculation inverts that formula for the selected mode, rounds to the nearest kilometre and shows at least 1 km. From MD the [reach figure](../../../design-system/components/reach-figure.html) draws the same distance in kilometres, so the hint line and the picture always agree (L2-228). The slider’s ticks show 5, 15, 30, 45 and 60 minutes.

| Mock | States |
|---|---|
| Setup · Driving | [default](../../../mocks/pages/setup-driving/default.html) · [walk](../../../mocks/pages/setup-driving/walk.html) · [two](../../../mocks/pages/setup-driving/two.html) · [loading](../../../mocks/pages/setup-driving/loading.html) · [error](../../../mocks/pages/setup-driving/error.html) · [submitting](../../../mocks/pages/setup-driving/submitting.html) |

**Implementation references** — [setup-group.ts](../../../../frontend/projects/oggio/src/app/setup-group/setup-group.ts) · [driving-fields.ts](../../../../frontend/projects/oggio/src/app/household/fields/driving-fields.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [EditGroupHandler.cs](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs) · [HouseholdEdit.cs](../../../../backend/src/Oggio.Domain/HouseholdEdit.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [StraightLine.cs](../../../../backend/src/Oggio.Infrastructure/StraightLine.cs) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [Household.cs](../../../../backend/src/Oggio.Domain/Household.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-022`](../../../specs/L2.md#l2-022-cars) | `L1-006` | Given the `driving` group, when it renders, then it shows the heading "How do you get about?", the lead "So we never pick something you can't reach, or that has you driving all afternoon.", and a group named by the legend "Cars in the household" with three cards: "None" ("Walk, bike or bus"), "One" ("One driver at a time") and "Two or more" ("Can split up"), each with an icon (a bicycle, a car from the side, a car from the front). They are one column of 56 px rows at XS, where the description is hidden, and three columns from SM. The chosen card is filled with the ink colour. |
| [`L2-023`](../../../specs/L2.md#l2-023-travel-limit-slider) | `L1-006` | Given the `driving` group with cars ≠ "None", when it renders, then under the cars a slider labelled "Furthest you'll drive" runs from 5 to 60 minutes in steps of 5, defaults to 25 and shows "{n} min" at the end of its label row in large type. |
| [`L2-024`](../../../specs/L2.md#l2-024-travel-time-model) | `L1-006` | Given home and venue points, when travel minutes are computed, then distance = haversine × 1.25, walking = distance ÷ 4.5 km/h + 1 minute, driving = distance ÷ 35 km/h + 4 minutes, rounded up to a whole minute. |
| [`L2-228`](../../../specs/L2.md#l2-228-reach-figure) | `L1-006` | Given MD or wider, when the `driving` group renders, then a figure beside the slider draws a dashed circle for one hour and a filled circle for the chosen time, with a dot at its centre, and the caption "Home · ~{km} km reach". Below MD the figure is not shown. |

<details>
<summary>L2-022: Cars · Partial in the spec baseline</summary>

1. Given the `driving` group, when it renders, then it shows the heading "How do you get about?", the lead "So we never pick something you can't reach, or that has you driving all afternoon.", and a group named by the legend "Cars in the household" with three cards: "None" ("Walk, bike or bus"), "One" ("One driver at a time") and "Two or more" ("Can split up"), each with an icon (a bicycle, a car from the side, a car from the front). They are one column of 56 px rows at XS, where the description is hidden, and three columns from SM. The chosen card is filled with the ink colour.
2. Given a new household, when the group renders, then "One" is selected and the travel limit is 25 minutes.
3. Given any other value, when submitted, then the API returns 400 "Choose an option."

</details>

<details>
<summary>L2-023: Travel limit slider · Partial in the spec baseline</summary>

1. Given the `driving` group with cars ≠ "None", when it renders, then under the cars a slider labelled "Furthest you'll drive" runs from 5 to 60 minutes in steps of 5, defaults to 25 and shows "{n} min" at the end of its label row in large type.
2. Given the slider, when it renders, then under the track the labels "5 min", "15 min", "30 min", "45 min" and "1 hr" sit at their values; the label of the current value is bold.
3. Given cars = "None", when it renders, then the label is "Furthest you'll travel" and the helper reads "We'll stick to places you can walk to or reach by bus within {n} minutes."
4. Given cars ≠ "None", when the value changes, then the helper reads "About {km} km each way. We also leave time to get back for your regular plans.", where km is the straight-line distance the travel model (L2-024) covers in n minutes, rounded to the nearest whole km. The helper is a quiet panel under the slider.
5. Given 0, 3, 65 or a non-multiple of 5, when submitted, then the API returns 400 "Choose an option."
6. Given the slider has focus, when the arrow keys are pressed, then the value changes by 5 and the new value is announced as "{n} minutes".
7. Given the visitor changes the cars choice, when the slider already has a value, then the value is kept.

</details>

<details>
<summary>L2-024: Travel time model · Implemented in the spec baseline</summary>

1. Given home and venue points, when travel minutes are computed, then distance = haversine × 1.25, walking = distance ÷ 4.5 km/h + 1 minute, driving = distance ÷ 35 km/h + 4 minutes, rounded up to a whole minute.
2. Given cars = "None", when an outing is evaluated, then walking time is used and reasons say "walk". Otherwise driving time is used and reasons say "drive".

</details>

<details>
<summary>L2-228: Reach figure · Gap in the spec baseline</summary>

1. Given MD or wider, when the `driving` group renders, then a figure beside the slider draws a dashed circle for one hour and a filled circle for the chosen time, with a dot at its centre, and the caption "Home · ~{km} km reach". Below MD the figure is not shown.
2. Given the slider moves, when its value changes, then the filled circle's radius is the value ÷ 60 of the dashed one's (at least 10 of 74 units) and the caption's number follows. The change animates in 200 ms and does not animate under reduced motion.
3. Given cars ≠ "None", when km is computed, then it is the straight-line distance the driving model of L2-024 covers in n minutes; given cars = "None", then it is the distance the walking model covers. Both are rounded to the nearest whole km and are at least 1.
4. Given the figure, when it is read by a screen reader, then it is a `figure` named "Reach: about {km} km", its drawing is hidden from assistive technology and its caption is the text.
5. Given the helper text of L2-023 criteria 3 and 4 says the same distance, when both show, then the numbers agree.

</details>

## Diagrams

### System context

The visitor sets a one-way limit for the travel mode selected by car availability.

![System context — Configure travel limits](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Configure travel limits](diagrams/c4-container.png)

### Components

`DrivingFields` calculates reach locally. Continue sends one answer with two numbers. `Schedule` supplies travel estimates and `Ranking` checks them against `Household.TravelLimit`.

![Components — Configure travel limits](diagrams/c4-component.png)

### Class structure

The saved minute value connects the setup question to the route estimate and ranking cutoff.

![Class structure — Configure travel limits](diagrams/class-structure.png)

### Behaviour — Adjust the range

The driving hint shows about 10 km at the 25 minute default. Walking displays the selected time.

![Behaviour — Adjust the range — Configure travel limits](diagrams/sequence-adjust-the-range.png)

### Behaviour — Save a limit

The server validates both numbers before writing the family row. New limits range from 5 to 60 in five-minute steps.

![Behaviour — Save a limit — Configure travel limits](diagrams/sequence-save-a-limit.png)

### Behaviour — Apply the saved limit

Ranking compares the rounded travel estimate with the household limit.

![Behaviour — Apply the saved limit — Configure travel limits](diagrams/sequence-apply-the-saved-limit.png)
