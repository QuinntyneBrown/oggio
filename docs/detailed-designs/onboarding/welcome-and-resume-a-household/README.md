# Welcome and resume a household

## Overview

Oggio ties a household to one browser. Welcome lets a visitor choose when to begin and identifies the first unfinished group on a return visit.

## Description

The [route guard](../../../../frontend/projects/oggio/src/app/app.routes.ts) calls `FamilyClient.restore()` to look for a household with `GET /api/household`. A missing cookie or household (401) opens Welcome. An outage opens recovery. [Welcome](../../../../frontend/projects/oggio/src/app/welcome/welcome.ts) starts a new household on request. The cookie remains HttpOnly.

An unfinished household supplies the saved name when present. Welcome quotes the heading for `next` above the pick. For About you the line uses “First, who’s this for?” as specified in L2-002.6. The setup heading keeps the straight apostrophe specified in L2-005. “Carry on” opens the group with any saved answers and current tab edits. A signed-in visitor goes straight to the next group. A finished household opens `/today`.

“Find events” opens `about`. “Start over” creates a new household after a successful deletion. A failed deletion leaves the earlier answers available. The [responsive checks](../../../../frontend/e2e/specs/space-welcome.spec.ts) cover the top actions at 576 px and the action beside the pick at 768 px. The [seven resume cases](../../../../frontend/e2e/specs/resume.spec.ts) use the same Welcome layout as the Faith mock.

The photo carries “Today’s pick” at its top left and the [Oggio score](../../recommendations/compute-the-oggio-score/README.md) in a white pill at its top right. The two wrap when large text leaves no room for both. When an editor set the score and gave a reason, “Reviewed by Oggio” and the quoted reason follow the facts. [Entry page checks](../../../../frontend/e2e/specs/entry-pages.spec.ts) hold each state to its mock at six widths, in both themes.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) · [reviewed](../../../mocks/pages/welcome/reviewed.html) · [resume](../../../mocks/pages/welcome/resume.html) · [loading](../../../mocks/pages/welcome/loading.html) · [error](../../../mocks/pages/welcome/error.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [GetHouseholdHandler.cs](../../../../backend/src/Oggio.Application/Households/GetHousehold/GetHouseholdHandler.cs) · [OpenHouseholdHandler.cs](../../../../backend/src/Oggio.Application/Households/OpenHousehold/OpenHouseholdHandler.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-001`](../../../specs/L2.md#l2-001-first-visit-welcome) | `L1-001` | Given no `__Host-oggio` cookie, when the visitor opens `/`, then the page shows a top bar with the Oggio wordmark on the left, a visually hidden `h1` ("Oggio — today’s pick"), and a featured event card directly beneath the top bar consisting of a rounded hero photo with a "Today’s pick" pill badge in its top-left corner and the score in a white pill in its top-right corner (L2-125), a date tile (day-of-week abbreviation and day number), the event title, a details row with time, venue and price, and a "Find events" accent action button. |
| [`L2-002`](../../../specs/L2.md#l2-002-resume-state) | `L1-001` | Given a household with a saved name "Maya" and `next = "faith"`, when the visitor opens `/`, then the page shows the heading "Welcome back, Maya." and the line "You stopped at “Does your family follow a faith?”" above the featured pick, which starts 20 px under the line, and 28 px from MD, with "Carry on" and "Start over" actions. |

<details>
<summary>L2-001: First-visit welcome · Partial in the spec baseline</summary>

A browser without a household cookie opens on the Welcome landing screen featuring one manually selected local event directly beneath the top bar.

1. Given no `__Host-oggio` cookie, when the visitor opens `/`, then the page shows a top bar with the Oggio wordmark on the left, a visually hidden `h1` ("Oggio — today’s pick"), and a featured event card directly beneath the top bar consisting of a rounded hero photo with a "Today’s pick" pill badge in its top-left corner and the score in a white pill in its top-right corner (L2-125), a date tile (day-of-week abbreviation and day number), the event title, a details row with time, venue and price, and a "Find events" accent action button.
2. Given the Welcome screen, when the visitor activates "Find events", then a household is created (`POST /api/household`) and the first group (`about`, "First, who's this for?") is shown at `/setup/about`.
3. Given the Welcome screen below SM (< 576 px), when it renders, then the header omits the button, the hero photo uses a 4:3 aspect ratio, and a full-width "Find events" button sits in a sticky footer at the bottom of the viewport.
4. Given the Welcome screen from SM (≥ 576 px), when it renders, then the top bar shows "Find events" on the right, 48 px high like the other main buttons, and the hero photo uses a 16:9 aspect ratio (21:9 from LG, ≥ 992 px).
5. Given the Welcome screen from MD (≥ 768 px), when it renders, then the sticky bottom bar hides and the featured event details and "Find events" button (at least 200 px wide) sit side by side in one row below the photo.
6. Welcome reads the editor’s [home pick](../../../../frontend/projects/api/src/lib/home-pick.ts) without household credentials. It stays selected across dates and household states until an explicit change (L2-117). A missing or unavailable pick falls back to Charlie Brown Christmas. The setup action and "Browse public events" remain available.
7. Given the Welcome screen, when it renders, then the wordmark is 28 px, and 32 px from MD. The photo starts 4 px under the top bar, and 8 px from MD. The details row has 16 px icons and stands 8 px under the title.

</details>

<details>
<summary>L2-002: Resume state · Implemented</summary>

A visitor whose household exists but whose setup is unfinished sees where they stopped above the featured pick. The line names the heading of the next group.

1. Given a household with a saved name "Maya" and `next = "faith"`, when the visitor opens `/`, then the page shows the heading "Welcome back, Maya." and the line "You stopped at “Does your family follow a faith?”" above the featured pick, which starts 20 px under the line, and 28 px from MD, with "Carry on" and "Start over" actions.
2. Given the resume state, when the visitor activates "Carry on", then the app navigates to `/setup/faith` with earlier answers intact.
3. Given a household with no saved name, when the visitor opens `/`, then the resume state shows "Welcome back." without a name.
4. Given a household whose setup is complete, when the visitor opens `/`, then the app navigates to `/today`.
5. Given the resume state from SM (≥ 576 px), when it renders, then "Start over" (ghost) and "Carry on" (accent) appear in the top bar; from MD (≥ 768 px), "Carry on" (primary) also appears beside the featured event details and the sticky bottom bar hides; below MD, full-width "Carry on" and "Start over" buttons sit in the sticky bottom bar.
6. Given the next group is `about`, `partner`, `children`, `faith`, `location`, `driving` or `commitments`, when the resume state renders, then the line reads "You stopped at “First, who’s this for?”", with “Tell us about your partner”, “And the children?”, “Does your family follow a faith?”, “Where do you live?”, “How do you get about?” or “Anything you do every week?” for the other groups.

</details>

## Diagrams

### System context

Visitors can inspect saved progress before deciding whether to continue.

![System context — Welcome and resume a household](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — Welcome and resume a household](diagrams/c4-container.png)

### Components

`Welcome` reads the journey through `FamilyClient` before it offers creation or resumption.

![Components — Welcome and resume a household](diagrams/c4-component.png)

### Class structure

The saved name and next group supply the greeting and progress line.

![Class structure — Welcome and resume a household](diagrams/class-structure.png)

### Behaviour — Inspect a returning session

The saved group determines where “Carry on” leads.

![Behaviour — Inspect a returning session — Welcome and resume a household](diagrams/sequence-inspect-a-returning-session.png)

### Behaviour — Start a new household

“Find events” creates one browser session even if the visitor activates it twice while waiting.

![Behaviour — Start a new household — Welcome and resume a household](diagrams/sequence-start-a-new-household.png)
