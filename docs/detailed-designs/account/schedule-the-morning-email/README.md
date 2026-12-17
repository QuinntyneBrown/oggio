# Schedule the morning email

## Overview

A signed-in family can ask Oggio to email today's pick each morning. The choice lives in the "Your morning pick" section of My Account: a switch, a time select with five choices, and a "Saved." message after every change. This feature covers that section as a whole (its three rows share one way of saving), the preferences endpoints, the morning email itself and the unsubscribe link every email carries. Notifications and the Sunday look-ahead have their own features.

**preference** — one of three account settings: the morning email, its time, and the Sunday look-ahead
**consent** — the time a switch was turned on, stored with the preference, because Canada's anti-spam law asks for express consent
**local time** — the time in the household's own IANA zone, for example `America/Toronto`
**send log** — one row per account, kind and local date, so that a retry never sends twice
**one-click unsubscribe** — a `POST` to the link in the `List-Unsubscribe` header, as RFC 8058 defines

The page that holds the section is in [View My Account](../view-my-account/README.md). The [Morning Email](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=mjjzF7RD64dfy1BykN5g4E) is the design of the message.

## Description

The saved choices (`EmailController`, `EmailPreferences`), the unsubscribe link (`UnsubscribeTokens`) and its page exist. `MorningEmailJob` builds and sends the email through `IMailSender` and records each date in the `EmailSends` table. `SmtpMailSender` hands each email to an SMTP relay unchanged, with TLS unless the relay is on the same machine. The job retries a 4xx reply or a known connection refusal for up to 30 minutes. A permanent refusal, timeout or lost acknowledgement ends that attempt for the day. SMTP cannot prove whether a message arrived if the final reply was lost. Replaying that handoff could send a duplicate. Without a relay the section stays hidden and nothing is sent. Production has [one](../../../deployment.md#mail-provider). Turning delivery on needs a relay that adds no tracking (`Email:Smtp:Host`, `Email:Smtp:From` and optionally `Port`, `Username` and `Password`), `Email:Delivery`, and the `Email:UnsubscribeKey` secret (32 random bytes, base64). The delivery check and the send job both require a usable signing key. With a missing or malformed key, Oggio hides the email choices, skips the send and treats a link as expired. Push uses `PushController`, `WebPush` and `PushJob` with the `Push:PublicKey`, `Push:PrivateKey` and `Push:Subject` settings (a P-256 key pair as base64url, and a `mailto:` address).

`MorningPickSection` renders the three rows from `GET /api/account/preferences` (skeleton rows until it answers) and sends each change on its own through `PreferencesApi.patch()`. A row shows its new value at once and disables its switch while saving. The busy switch announces “Busy” through a polite live region outside the disabled input. The hint shows rotating dots or a static “…” with reduced motion. Each section has its own `AccountMessages` instance, shared in design with the devices section. Each result has its own toast so concurrent saves can finish independently. “Saved.” is announced politely only after a 204. On failure, timeout or 5xx the row returns to its previous value and "Couldn’t save that. It’s back the way it was." is announced through `role="alert"` (L2-187). A 401 sends the visitor to sign-in once.

`EmailController` takes the account from the session, never from the request, validates `emailPick`, `emailTime` (06:30, 07:00, 07:30, 08:00 or 09:00) and `weeklyLookAhead`, applies them in one transaction and answers 204. A body with an unknown field, a wrong type or more than 1 KB is refused. Turning a switch on stores `ConsentAt` (L2-188, L2-193). `OriginCheck` refuses cross-site writes. A new account has every switch off.

`MorningEmailJob` runs every minute. Each send requires an enabled choice and a consent timestamp strictly before the due instant in the household’s time zone. An identical save keeps that timestamp. The job asks `GetToday` for fresh picks. It records a quiet day without spending a slot. Otherwise it builds the subject, preheader, text, HTML and headers, then queues one send per account, kind and local date. Only this key and the state persist. A later attempt rebuilds from current picks. Opting out cancels queued work and retries in the preference transaction.

`MailAllowance` shares 100 timestamped slots across workers. An export can take one of the first 20. Other sends prefer the last 80. A conditional update reserves a slot only when its previous use was at least a minute ago. The worker then claims the waiting row with a conditional state change, checks consent and destination again, and hands off the message. A lost acknowledgement never authorizes a second handoff. A definite temporary refusal can retry for 30 minutes. See [delivery](../../../test-plans/morning-email/README.md) and [capacity checks](../../../test-plans/morning-email/safeguards.md).

The loading and ready states share a heading. The page combines availability and preferences after both reads finish. Labels, copy, interaction order and visible geometry still match the existing mocks and preference row. The new keyboard check measures the rendered outline in both themes.

The page at `GET /unsubscribe?t=…` reads the address from `GET /api/unsubscribe?t=…` without changing either choice. `EmailController` also accepts `POST /unsubscribe?t=…`, which a mail app sends for one-click and the confirm button sends too. `UnsubscribeToken` is an HMAC-SHA-256 value naming the account, the kind and a 90-day expiry; it holds no email. An invalid or expired token shows "This link has expired" and says nothing about whether an account exists (L2-192).

| Outcome | Result |
|---|---|
| Change saved | 204, "Saved." |
| Validation failure | 400 ProblemDetails, row reverts, failure message |
| 401 | Sign-in, once |
| 429 | Treated as a failure |
| No pick today | No email |
| Bounce or spam complaint | Provider feedback is pending [#326](https://github.com/QuinntyneBrown/oggio/issues/326) |

**Acceptance tests** — [saved choices and links](../../../../backend/tests/Oggio.Tests/EmailPreferencesTests.cs), [the section](../../../../frontend/e2e/specs/email-preferences.spec.ts) and [the unsubscribe page](../../../../frontend/e2e/specs/unsubscribe.spec.ts). [The send job](../../../../backend/tests/Oggio.Tests/MorningEmailTests.cs) covers the email, and [its times](../../../../backend/tests/Oggio.Tests/MorningEmailTimingTests.cs) cover the five choices, a move, a missing zone and a month of sends. [Look checks](../../../../frontend/e2e/specs/emails.spec.ts) hold every email to its mock.

**Mocks** — [Default](../../../mocks/pages/account/default.html) · [Email off](../../../mocks/pages/account/email-off.html) · [Saving](../../../mocks/pages/account/saving.html) · [Saved](../../../mocks/notifications/account-toast/success.html) · [Couldn’t save](../../../mocks/notifications/account-toast/danger.html) · [Morning email](../../../mocks/notifications/morning-email/default.html) · [One pick](../../../mocks/notifications/morning-email/one.html) · [Likely](../../../mocks/notifications/morning-email/likely.html) · [Unsubscribe, derived](../../../mocks/pages/unsubscribe/default.html) · [Unsubscribed](../../../mocks/pages/unsubscribe/done.html) · [Link expired](../../../mocks/pages/unsubscribe/error.html)

**Design system** — [Preference row](../../../design-system/components/pref-row.html) · [Settings section](../../../design-system/components/settings-section.html) · [Switch](../../../design-system/components/switch.html) · [Email preview](../../../design-system/components/email-preview.html)

### The card

Every email is drawn on one card: the wordmark, the email's own rows and the small print under it. [`Frame`](../../../../backend/src/Oggio.Api/Email/Frame.cs) builds it. `MorningEmail`, `SundayEmail`, `ExportEmail` and [`ShareEmail`](../../share/share-an-event/README.md#the-email) only say what goes in. The look comes from the [Account Emails](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=ebvLFxcit3ok1ptDJFBUE8) and the [Share Email](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=aLxacxMiNWacpHB4g6S2wW) in Magic Patterns.

A mail app keeps only part of a web page, so the card relies on little (L2-189 criterion 10).

| What goes missing | Where | What the card does |
|---|---|---|
| The style sheet | Gmail's app, for accounts of other providers | Every element carries its own look. The sheet only adds wider margins and the dark colours. |
| `<body>`, `<main>` and other elements | Gmail, Yahoo, Outlook.com | Tables, paragraphs and headings do the work. A table around the card has the page's colour. |
| Rounded corners, and room inside anything but a table cell | Outlook for Windows | Cells give the room. Corners are square there. |
| Pictures, until the reader asks for them | Many apps | The name "Oggio" stands in the wordmark's place, at its size and in its colour. |
| The choice between light and dark | Gmail, Yahoo | They change the light colours in their own way. The wordmark's dark letters have a thin white edge, so they can still be read. |

The wordmark is a picture because mail apps load no web font and draw no SVG. [`brand-pictures.mjs`](../../../../tools/brand-pictures.mjs) draws one for light and one for dark. Both have the same address for everyone, so loading one says nothing about who reads the email. An inbox fills the line beside the subject with the start of the message, so blanks follow the preheader and nothing of the card shows there (L2-189 criterion 3).

[`EmailLookTests`](../../../../backend/tests/Oggio.Tests/EmailLookTests.cs) hold each email to a file, and [`emails.spec.ts`](../../../../frontend/e2e/specs/emails.spec.ts) opens that file beside its mock. Every word, box, line and picture has to be within a pixel of its place, at four widths and in both themes. The same page is opened again without its style sheet and pictures. After changing an email on purpose, run the first with `UPDATE_EMAILS=1` and then the second.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-182`](../../../specs/L2.md#l2-182-your-morning-pick-section) | `L1-028` | The My Account page shall show "Your morning pick" as three rows, each with a label, a hint and a switch, and nothing for an anonymous household. |
| [`L2-183`](../../../specs/L2.md#l2-183-email-me-todays-pick) | `L1-028` | The email switch shall show its time and address when on and what happens instead when off, send only to the Google email and record consent. |
| [`L2-184`](../../../specs/L2.md#l2-184-email-time-and-time-zone) | `L1-028` | The email time shall be one of five choices in the household's own time zone and the email shall leave within 5 minutes after it. |
| [`L2-187`](../../../specs/L2.md#l2-187-saving-a-preference) | `L1-028` | Every change shall save at once, say "Saved." only after the server answers, and revert with a message on failure. |
| [`L2-188`](../../../specs/L2.md#l2-188-preferences-and-push-endpoints) | `L1-028` | The preferences and push-subscription endpoints shall be account-scoped, validated, same-origin and free of personal data in logs. |
| [`L2-189`](../../../specs/L2.md#l2-189-the-morning-email) | `L1-028`, `L1-008` | The morning email shall carry today's picks as Today shows them, once per local date, never on a day with no pick, with no tracking. |
| [`L2-192`](../../../specs/L2.md#l2-192-unsubscribing-from-an-email) | `L1-028` | Every email shall offer one-click and link unsubscribe by a signed 90-day token, and a GET shall change nothing. |
| [`L2-193`](../../../specs/L2.md#l2-193-consent-and-privacy-of-emails-and-push) | `L1-028`, `L1-015` | Nothing shall be sent until a switch is turned on, and what is sent shall go only to the family, the mail provider and the push service. |
| [`L2-194`](../../../specs/L2.md#l2-194-sending-safeguards) | `L1-028`, `L1-021` | Writes and sends shall be rate limited, idempotent per day or week, authenticated at the domain and stopped on bounces. |
| [`L2-195`](../../../specs/L2.md#l2-195-your-morning-pick-layout-and-accessibility) | `L1-028`, `L1-020` | The section shall lay out from XS to XL and be accessible by keyboard and screen reader with 44 px targets. |
| [`L2-196`](../../../specs/L2.md#l2-196-your-morning-pick-performance) | `L1-028`, `L1-022` | The section shall add at most 3 KB, make one preferences call and prepare 10,000 messages within the queueing budget. L2-184 separately governs handoff. |

## Diagrams

### System context

The family changes a setting; Oggio hands one email a day to a mail provider that delivers it.

![System context](diagrams/c4-context.png)

### Containers

The web app and the API handle the setting; a separate job sends.

![Containers](diagrams/c4-container.png)

### Components

The send path and the unsubscribe path share the token and the database but no code with the page.

![Components](diagrams/c4-component.png)

### Class structure

The send log is what makes a send happen once per local date.

![Class structure](diagrams/class-structure.png)

### Behaviour — Change a preference

The row shows the new value first and says "Saved." only after the server has.

![Behaviour — Change a preference](diagrams/sequence-change-a-preference.png)

### Behaviour — Send the morning email and unsubscribe

A day with no pick sends nothing; a one-click unsubscribe needs no session.

![Behaviour — Send the morning email and unsubscribe](diagrams/sequence-send-and-unsubscribe.png)
