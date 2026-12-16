# Add an outing to today's plans

## Overview

A weekly plan repeats every week (`L1-007`). The Today design adds a button, "Add to today's plans", to each pick. This design treats what it adds as a **today plan**: a one-off plan dated today. It blocks the household's time for that outing like a weekly plan, appears in Plans under "Today" and ends at local midnight.

The design draws only the idle button. The states, the copy, the toasts and the today plan itself are assumptions built from the weekly plans model, and each is open to change.

## Description

`AddToPlansButton` sits at the foot of `PickCard` and has five states: idle, adding, added, clash and failed. Added is a pressed toggle, so pressing it again removes the plan.

`TodayPlansClient` calls `POST /api/today/plans` with `{ eventId }`. `TodayPlansController` dispatches `AddTodayPlanHandler`, which checks that the event is one of the household's picks today, computes the window as start minus travel to end plus travel including the plan buffer, and compares it with weekly plans and other today plans. An overlap returns 409 with the plan it clashes with. A success stores a `TodayPlan` for the household (title, venue, date, start, end, event id and source link) and returns 201. A repeat for the same event returns 200. `DELETE /api/today/plans/{id}` removes a plan and is idempotent. At most five today plans exist at once, and a job removes yesterday's.

`Ranking.Eligible` also excludes events that overlap a today plan, apart from the planned event, so the next load of Today and its carousels works around it. The Plans tab lists today plans in a "Today" group with Remove and no Change, and the week-at-a-glance strip shows weekly plans only. The API half is built: `TodayPlan` is stored inside the household record, so no table or migration is needed and deleting the household erases it. A plan stops counting at local midnight and the household's next addition drops it. Ahead and search do not use today plans. `<TO SUPPLY>`: the schedule of the clean-up job.

| Mock | States |
|---|---|
| Today | [adding](../../../mocks/pages/today/adding.html) · [added](../../../mocks/pages/today/added.html) · [clash](../../../mocks/pages/today/clash.html) · [failed](../../../mocks/pages/today/add-failed.html) |
| Plans | [with a plan for today](../../../mocks/pages/plans/today-plan.html) |
| Today message | [added](../../../mocks/notifications/today-toast/added.html) · [removed](../../../mocks/notifications/today-toast/removed.html) · [clash](../../../mocks/notifications/today-toast/clash.html) · [failed](../../../mocks/notifications/today-toast/add-failed.html) |

**Design system** — [Add to plans button](../../../design-system/components/add-to-plans-button.html)

**Implementation references** — [commitments-client](../../../../frontend/projects/api/src/lib) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [TodayPlan.cs](../../../../backend/src/Oggio.Domain/TodayPlan.cs) · [AddTodayPlanHandler.cs](../../../../backend/src/Oggio.Application/Commitments/AddTodayPlan/AddTodayPlanHandler.cs) · [TodayPlansController.cs](../../../../backend/src/Oggio.Api/Controllers/TodayPlansController.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-240`](../../../specs/L2.md#l2-240-add-to-today-s-plans-button) | `L1-007` | Given a pick card (L2-237), when it renders, then it ends with a full-width pill button, 52 px high, in the strong ink colour with white text and a plus icon: "Add to today’s plans". It sits at the foot of the card. Hover lightens it to the soft ink, and press scales it to 98% (not with reduced motion). |
| [`L2-241`](../../../specs/L2.md#l2-241-one-off-plan-for-today) | `L1-007` | Given `POST /api/today/plans` with `{ "eventId": "…" }`, when the event is one of today's picks for the household, then it returns 201 with `{ id, title, venue, date, start, end, eventId }`, stores the plan for the household with the event's public facts only (title, venue, time, source link), and is idempotent for the same `eventId`: a repeat returns 200 with the same plan. |
| [`L2-242`](../../../specs/L2.md#l2-242-today-plans-in-plans-and-removing-one) | `L1-007` | Given at least one today plan, when the Plans tab renders, then a group headed "Today" shows above the weekly list: one row per plan with the title, "Today · {start} – {end}", the venue, a "Today only" badge, and an icon-only "Remove {title} from today’s plans" button. A row has no "Change" button. Weekly rows (L2-027) follow under their own heading "Every week". |
| [`L2-243`](../../../specs/L2.md#l2-243-today-plans-and-the-household-s-day) | `L1-008` | Given a today plan exists, when Today renders, then the card of the planned outing shows its button as "In today’s plans" (L2-240) and the heading and the count of picks do not change while the page is open. |
| [`L2-044`](../../../specs/L2.md#l2-044-exclusion-rules) | `L1-010` | Given an event 31 minutes away and a limit of 30, when ranked, then it is excluded. |

<details>
<summary>L2-240: Add to today's plans button · Gap in the spec baseline</summary>

1. Given a pick card (L2-237), when it renders, then it ends with a full-width pill button, 52 px high, in the strong ink colour with white text and a plus icon: "Add to today’s plans". It sits at the foot of the card. Hover lightens it to the soft ink, and press scales it to 98% (not with reduced motion).
2. Given the button is activated, when the request is pending (L2-241), then it is disabled with `aria-busy="true"`, shows a spinner, reads "Adding…", and the other pick's button stays usable. Nothing else on the card changes.
3. Given the add succeeded, when the answer arrives, then the button becomes an outlined pill with a check icon that reads "In today’s plans", with `aria-pressed="true"`; a toast says "Added “{title}” to today’s plans." with an "Undo" action (L2-242); and focus stays on the button.
4. Given the button reads "In today’s plans", when it is activated, then the plan is removed (L2-241 criterion 6), the button returns to idle and a toast says "Removed from today’s plans.". The Undo action of the first toast does the same.
5. Given a pick's time overlaps a plan that was added after the picks were chosen (L2-241 criterion 3), when the card renders or the add is refused, then the button is disabled, reads "Clashes with your plans", and a line under it says "It overlaps {title}, {start} – {end}." with `aria-describedby`; a warning toast says "That clashes with {title} at {start}." The card stays: it is shown until the next load removes it (L2-241 criterion 4).
6. Given the request fails or the connection drops, when the failure arrives, then the button reads "Try again" and is enabled, an inline alert above it says "Couldn’t add it to today’s plans. Please try again." (`role="alert"`), and a danger toast shows the same words. Nothing is added and nothing typed is lost.
7. Given a card for an event that has already ended or started more than 15 minutes ago, when the add is attempted, then the API answers 410 and the button shows the failed state with "That one has started. Try another."
8. Given a screen reader, when the button changes state, then the change is announced once through the toast region (`role="status"`), and the button's accessible name always carries the event after the visible words: "Add to today’s plans: {title}", "In today’s plans: {title}. Select to remove it." (the visible label stays inside the name, WCAG 2.5.3).
9. Given a keyboard, when Space or Enter is pressed on the button, then it behaves as a click. Its focus ring has at least 3:1 contrast against the card and the page in light and dark (L2-089).
10. Given the signed-in and anonymous household, when the button is used, then both behave the same: the plan belongs to the household (L1-015), never to an account.

</details>

<details>
<summary>L2-241: One-off plan for today · Gap in the spec baseline</summary>

1. Given `POST /api/today/plans` with `{ "eventId": "…" }`, when the event is one of today's picks for the household, then it returns 201 with `{ id, title, venue, date, start, end, eventId }`, stores the plan for the household with the event's public facts only (title, venue, time, source link), and is idempotent for the same `eventId`: a repeat returns 200 with the same plan.
2. Given an event with no end time (L2-033), when the plan is stored, then it ends 60 minutes after the start. (Assumption.)
3. Given the new plan's window, which is start minus travel to end plus travel including the plan buffer (L2-049), when it overlaps a weekly plan or another today plan, then the API returns 409 `{ "clashesWith": { "title", "start", "end" } }` and stores nothing. A pick that was ranked clear of weekly plans (L2-044) overlaps only a today plan added after it was chosen.
4. Given a today plan exists, when `GET /api/today` is next called for the household, then no event whose window overlaps it is returned among the picks or the carousels (L2-044 criterion 6), apart from the planned event itself, which stays and is marked `inTodaysPlans: true`. The picks are not re-requested while the visitor is looking at them, so the visible cards stay.
5. Given the event is no longer a pick today (it started, was removed or no longer qualifies), when added, then the API returns 410 (L2-240 criterion 7); given an unknown `eventId` it returns 404 and nothing is stored.
6. Given `DELETE /api/today/plans/{id}` for the household's own plan, when called, then it returns 204; calling it again returns 204; another household's id returns 404 and reveals nothing.
7. Given local midnight passes, when the household next opens Today or Plans, then yesterday's today plans are gone, and a job deletes them by the end of the next day. They are never carried into Ahead.
8. Given a household, when it adds more, then at most 5 today plans exist at once; a sixth returns 400 "You can add up to 5 outings to today’s plans." (Assumption.)
9. Given the request, when it arrives, then it needs the household cookie and the same-origin and CSRF checks of L2-091, accepts only an `eventId` of at most 80 characters, and logs no title (L2-102). Its body carries nothing about the household.
10. Given an anonymous household and a signed-in one, when `GET /api/today` returns, then each pick carries `todayPlanId` (null when none) and the response needs no extra request to show the added state.
11. Given the household is deleted (L2-070, L2-218), when it is erased, then its today plans go with it.
12. Given Ahead and the morning email, when they are worked out, then today plans are not used (Ahead is later days; the email lists picks as Today shows them at send time and does not know the plans of later in the day, L2-189).

</details>

<details>
<summary>L2-242: Today plans in Plans, and removing one · Gap in the spec baseline</summary>

1. Given at least one today plan, when the Plans tab renders, then a group headed "Today" shows above the weekly list: one row per plan with the title, "Today · {start} – {end}", the venue, a "Today only" badge, and an icon-only "Remove {title} from today’s plans" button. A row has no "Change" button. Weekly rows (L2-027) follow under their own heading "Every week".
2. Given no today plan, when the tab renders, then no "Today" group and no heading "Every week" show, so the tab looks as L2-232 describes.
3. Given the "Remove" button, when it is activated, then the plan is removed at once with no confirm, because it is cheap to add back, and a toast says "Removed from today’s plans." with "Undo". Weekly plans keep the confirm of L2-028.
4. Given "Undo" in a toast (here or on Today), when it is activated within 8 seconds, then `POST /api/today/plans` runs again for the same event, so Today's button and the row come back; given the event has since started, then the toast says "That one has started. Try another."
5. Given Plans, when it renders, then "Your week at a glance" (L2-232) shows only weekly plans. Today plans do not count towards "You can keep up to 30 weekly plans." (L2-031).
6. Given a today plan, when it is read by a screen reader, then it is a list item in a list named "Today", and the badge's text is in the row's accessible name.
7. Given XS, when the group renders, then rows stack with the remove button at the end of the title row, each target at least 44 × 44 px.

</details>

<details>
<summary>L2-243: Today plans and the household's day · Gap in the spec baseline</summary>

1. Given a today plan exists, when Today renders, then the card of the planned outing shows its button as "In today’s plans" (L2-240) and the heading and the count of picks do not change while the page is open.
2. Given the visitor reloads Today after adding a pick, when it renders, then the planned outing is still the first card, its button reads "In today’s plans", and a pick that clashes with it has been replaced by the next qualifying event, or, with none, Today shows one pick: "One good thing today, {name}." (L2-032).
3. Given the household added both picks without a clash, when Today renders, then both cards read "In today’s plans" and the heading stays "Two good things today, {name}."
4. Given the carousels (L2-135), when a carousel event overlaps a today plan, then it is absent after the next load (L2-241 criterion 4); a carousel card has no add button (the design gives one only to a pick).
5. Given the nothing state (L2-035), when every candidate overlaps today plans, then the quiet-day text still gives the real number of listings checked and adds "Your plans for today leave no room for more." (Assumption.)

</details>

<details>
<summary>L2-044: Exclusion rules · Partial in the spec baseline</summary>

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

A household turns a pick into a one-off plan for today and can take it out again.

![System context — Add an outing to today's plans](diagrams/c4-context.png)

### Containers

The API checks the window against weekly plans and other today plans before it stores anything.

![Containers — Add an outing to today's plans](diagrams/c4-container.png)

### Components

`AddTodayPlanHandler` reuses the plan-overlap rule of `Ranking` so that a clash is judged the way a pick is.

![Components — Add an outing to today's plans](diagrams/c4-component.png)

### Class structure

A `TodayPlan` is dated and keeps only the event's public facts. It has no recurrence and cannot be edited.

![Class structure — Add an outing to today's plans](diagrams/class-structure.png)

### Behaviour — Add an outing

A clash returns 409 with the plan it overlaps. A failure leaves nothing stored and the button offers Try again.

![Behaviour — Add an outing — Add an outing to today's plans](diagrams/sequence-add-an-outing.png)

### Behaviour — Remove a plan for today

Removal needs no confirmation. Undo adds the same event again while the event has not started.

![Behaviour — Remove a plan for today — Add an outing to today's plans](diagrams/sequence-remove-a-plan-for-today.png)
