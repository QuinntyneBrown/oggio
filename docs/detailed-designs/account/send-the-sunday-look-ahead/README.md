# Send the Sunday look-ahead

## Overview

On Sunday at 18:00 in the household's time zone, a family that turned on "Sunday look-ahead" gets one email with the week's best bets: Ahead's next seven days with the top pick of each. There is no time to choose and no reasons in the email, because Ahead's picks are still firming up. A week with no pick at all sends nothing.

**look-ahead** — the Sunday email built from Ahead's seven days
**best bet** — the top pick of one day, with its confidence label, or "A day at home"

The switch is saved like the other two, as [Schedule the morning email](../schedule-the-morning-email/README.md) describes. Ahead itself is specified in L2-041. The [Sunday Email](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=wAerntYs4DgNpdYGJtRrjJ) is the design of the message.

## Description

The morning and Sunday schedules share the send job and SMTP transport. Each has its own consent timestamp, cancellation link and send log key.

The row "Sunday look-ahead" always reads "The week’s best bets, Sunday at 18:00" and saves `weeklyLookAhead` through the shared preferences endpoint. Turning it on stores consent; the first email is the next Sunday that has not reached 18:00 (L2-186).

Every minute, `MorningEmailJob` checks for a Sunday due at 18:00 in the household zone. Consent must precede that instant. An identical preference save preserves the existing timestamp. The job asks `GetForecast` for 30 days, skips the current Sunday and takes the next seven days, Monday through Sunday. An entirely quiet week sends nothing.

`SundayEmail` counts days with picks for the subject. It writes “Your week ahead: 1 good day” for one and “Your week ahead: {n} good days” for more. Both bodies list the top title, venue and confidence or “A day at home”. Neither contains a family greeting, a reason or a time of day. “See the week” opens Ahead. The footer names Sunday consent, and both unsubscribe headers target only the Sunday choice.

The job claims the unique account, Sunday kind and local Sunday date before calling `SmtpMailSender`. A temporary refusal can retry for up to 30 minutes. The job suppresses repeats after an accepted or uncertain handoff. It checks the current consent again before sending (L2-186, L2-190, L2-194).

The email is drawn on [the card every email shares](../schedule-the-morning-email/README.md#the-card). The week is a real table, with each row named by its day and date. It shares the safeguards of the morning email: only the Google address, no tracking pixel, no picture but the wordmark, and a plain-text twin.

| Case | Result |
|---|---|
| Switch on, a pick in the week | One email Sunday 18:00 local |
| No day has a pick | No email |
| Switch turned off, or unsubscribed | No further email |
| Daylight saving change | Still 18:00 local |

**Acceptance tests** — [Sunday delivery and the received message](../../../test-plans/sunday-email/README.md).

**Mocks** — [Sunday look-ahead on](../../../mocks/pages/account/default.html) · [Saved](../../../mocks/notifications/account-toast/success.html) · [Look-ahead email](../../../mocks/notifications/sunday-email/default.html) · [Unsubscribe from the look-ahead, derived](../../../mocks/pages/unsubscribe/sunday.html)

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

The API hosts one job for both email schedules.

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
