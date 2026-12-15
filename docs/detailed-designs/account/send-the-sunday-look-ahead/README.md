# Send the Sunday look-ahead

## Overview

On Sunday at 18:00 in the household's time zone, a family that turned on "Sunday look-ahead" gets one email with the week's best bets: Ahead's next seven days with the top pick of each. There is no time to choose and no reasons in the email, because Ahead's picks are still firming up. A week with no pick at all sends nothing.

**look-ahead** — the Sunday email built from Ahead's seven days
**best bet** — the top pick of one day, with its confidence label, or "A day at home"

The switch is saved like the other two, as [Schedule the morning email](../schedule-the-morning-email/README.md) describes. Ahead itself is specified in L2-041; the email is derived from it and is not in the Magic Patterns design.

## Description

No look-ahead code exists yet. This section describes the components that the design introduces. Names are proposals.

The row "Sunday look-ahead" always reads "The week’s best bets, Sunday at 18:00" and saves `weeklyLookAhead` through the shared preferences endpoint. Turning it on stores consent; the first email is the next Sunday that has not reached 18:00 (L2-186).

`WeeklyMailJob` runs every few minutes. `DueLookAheadFinder` selects accounts with the switch on whose local time is Sunday 18:00 or later and that have no send log row for the week. `AheadService.NextSevenDays` returns Ahead's own result for the household, Monday to Sunday; nothing is invented. When no day has a pick the job sends nothing. `LookAheadEmailBuilder` writes the subject "Your week ahead: {n} good days", seven rows (day and date, top pick title and place, confidence label or "A day at home"), the button "See the week" to Ahead, the footer "You get this because you turned on Oggio’s Sunday look-ahead." and the same unsubscribe headers as the morning email. `MailSender` is keyed by account, kind and week, so a retry or a restart sends at most one a week (L2-190, L2-194).

The email shares the safeguards of the morning email: only the Google address, no tracking pixel, no remote image, 16 px text, 44 px buttons, and a plain-text twin.

| Case | Result |
|---|---|
| Switch on, a pick in the week | One email Sunday 18:00 local |
| No day has a pick | No email |
| Switch turned off, or unsubscribed | No further email |
| Daylight saving change | Still 18:00 local |

**Acceptance tests** — `<TO SUPPLY>`. Each test shall name the L2s it covers.

**Mocks** — [Sunday look-ahead on](../../../mocks/pages/account/default.html) · [Saved](../../../mocks/notifications/account-toast/success.html) · [Look-ahead email, derived](../../../mocks/notifications/sunday-email/default.html) · [Unsubscribe from the look-ahead, derived](../../../mocks/pages/unsubscribe/sunday.html)

**Design system** — [Preference row](../../../design-system/components/pref-row.html) · [Email preview](../../../design-system/components/email-preview.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-186`](../../../specs/L2.md#l2-186-sunday-look-ahead) | `L1-028` | The Sunday look-ahead shall be sent at 18:00 local on Sundays only while the switch is on. |
| [`L2-190`](../../../specs/L2.md#l2-190-the-sunday-look-ahead-email) | `L1-028`, `L1-009` | The look-ahead shall list Ahead's seven days with the top pick of each and no reasons. |

## Diagrams

### System context

One email a week leaves Oggio for the family's mail app.

![System context](diagrams/c4-context.png)

### Containers

A weekly job sits beside the API and shares the database with it.

![Containers](diagrams/c4-container.png)

### Components

The job reads Ahead's week and never calls the page.

![Components](diagrams/c4-component.png)

### Class structure

The send log keyed by week keeps the email to one a week.

![Class structure](diagrams/class-structure.png)

### Behaviour — Turn on the Sunday look-ahead

Saving is the shared preferences flow.

![Behaviour — Turn on the Sunday look-ahead](diagrams/sequence-turn-on-the-look-ahead.png)

### Behaviour — Send the look-ahead

A week with no pick sends nothing.

![Behaviour — Send the look-ahead](diagrams/sequence-send-the-look-ahead.png)
