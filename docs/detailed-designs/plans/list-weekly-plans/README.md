# List weekly plans

## Overview

The Plans tab is a Monday-first agenda of weekly commitments. The time block identifies the start of each plan at a glance.

## Description

`PlansClient.list` requests `GET /api/commitments`. `GetPlansHandler` returns the current household array. `Plans` orders a view by weekday index and then by zero-padded start time. A change action carries the title in its accessible name. From MD a decorative "Your week at a glance" strip shows each plan and its travel time straight under the list, or beside it from LG (L2-232). **Evenings for two** (L2-247) follows. One grid places all three, so the order on the page is the order in the document at every width; the list stays the accessible source. The tab does not edit inline: Change opens the sheet.

`OutingsClient.todayPlans` also requests `GET /api/today/plans`. `GetTodayPlansHandler` returns the plans dated today in the household's time zone, in start order. They show in a **Today** group above **Every week** (L2-242) and stay out of the strip and the 30-plan limit. The strip is the `og-week-glance` component.

While the plans load, three blank rows built from `og-skeleton` hold the list's place and **Add a plan** waits. If they do not load, an `og-empty-state` alert says the plans are safe and offers **Try again**. During setup the same two moments are one line each, because the step keeps its own question and footer. A successful empty array reveals the first-plan invitation. The location appears only when supplied.

| Mock | States |
|---|---|
| Plans | [default](../../../mocks/pages/plans/default.html) · [loading](../../../mocks/pages/plans/loading.html) · [empty](../../../mocks/pages/plans/empty.html) · [error](../../../mocks/pages/plans/error.html) · [limit](../../../mocks/pages/plans/limit.html) |

**Implementation references** — [plans.ts](../../../../frontend/projects/commitments/src/lib/plans/plans.ts) · [plans-client.ts](../../../../frontend/projects/api/src/lib/plans-client.ts) · [PlansController.cs](../../../../backend/src/Oggio.Api/Controllers/PlansController.cs) · [GetPlansHandler.cs](../../../../backend/src/Oggio.Application/Commitments/GetPlans/GetPlansHandler.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-027`](../../../specs/L2.md#l2-027-plans-tab-list) | `L1-007` | Given the Plans tab, when it renders, then it shows the heading "Plans", the subline "What you do every week. Picks always leave room for these, travel included." and an "Add a plan" button, which reads "Add" below SM. |
| [`L2-232`](../../../specs/L2.md#l2-232-plans-tab-layout-and-week-at-a-glance) | `L1-007` | Given the Plans tab, when it renders, then the heading, subline and "Add a plan" button of L2-027 sit on one row, with the button at the end and level with the bottom of the subline, and the list is the main column. |

<details>
<summary>L2-027: Plans tab list · Partial in the spec baseline</summary>

1. Given the Plans tab, when it renders, then it shows the heading "Plans", the subline "What you do every week. Picks always leave room for these, travel included." and an "Add a plan" button, which reads "Add" below SM.
2. Given plans exist, when listed, then they are sorted Monday to Sunday and then by start time. Each row shows a block like "TUE 16:00", the title, who goes, "{from} – {until}", the place when set, and an edit button named "Change {title}".
3. Given no plans, when the tab renders, then it shows "No regular plans" and "Add lessons, clubs or services and we'll pick around them, travel included."
4. Given the plans are loading, when the tab renders, then three blank rows in the shape of a plan hold the list's place above "Loading your plans…", and "Add a plan" is disabled.
5. Given the plans do not load, when the tab renders, then an alert reads "We couldn’t load your plans." and "They’re safe, and picks still work around them. Try again in a moment.", followed by "Try again", which loads them again.

</details>

<details>
<summary>L2-232: Plans tab layout and week at a glance · Gap in the spec baseline</summary>

The design edits a plan in a sheet (L2-234), never inline, on the Plans tab at every width.

1. Given the Plans tab, when it renders, then the heading, subline and "Add a plan" button of L2-027 sit on one row, with the button at the end and level with the bottom of the subline, and the list is the main column.
2. Given MD or wider, when plans exist or not, then "Your week at a glance" shows beside the list from LG and straight under it at MD, before "Evenings for two" (L2-247), which follows the list at every other width: seven day strips from 08:00 to 20:00 with axis labels 08:00, 12:00, 16:00 and 20:00. Each plan is a block named with who goes, at least 4% wide, with a lighter band of 30 minutes either side for travel. A plan outside 08:00–20:00 is clipped to the strip.
3. Given the strip, when it renders, then it carries its heading and the line "Shaded time is kept clear, with time either side for travel." It is `aria-hidden`: the list is the accessible source, and each block has a `title` "{title} · {from}–{until}".
4. Given XS or SM, when the tab renders, then the strip is not shown.
5. Given the tab is loading or failed, when it renders, then the strip is not shown.
6. Given 30 plans (L2-031), when the tab renders, then "Add a plan" is disabled, describes itself by "You can keep up to 30 weekly plans." and the message shows under the heading row.
7. Given at least one today plan (L2-241), when the tab renders, then a "Today" group shows above the weekly list as L2-242 says, and the strip and the 30-plan limit count weekly plans only.
8. Given a plan is saved or removed, when the sheet or dialog closes, then focus returns to the "Add a plan" button or the row's "Change {title}" button, and the message of L2-029 is announced once.

</details>

## Diagrams

### System context

A household member reviews commitments in the order they occur each week.

![System context — List weekly plans](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — List weekly plans](diagrams/c4-container.png)

### Components

`PlansClient` reads the scoped agenda through `PlansController` and `GetPlansHandler`.

![Components — List weekly plans](diagrams/c4-component.png)

### Class structure

The list projects a sorted agenda from the saved commitments.

![Class structure — List weekly plans](diagrams/class-structure.png)

### Behaviour — Load the agenda

The response distinguishes an empty week from a failed request.

![Behaviour — Load the agenda — List weekly plans](diagrams/sequence-load-the-agenda.png)
