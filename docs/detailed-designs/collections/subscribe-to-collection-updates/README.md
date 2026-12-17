# Subscribe to collection updates

**Status:** Partial. Signing up, the confirmation email and confirming are built, behind `Collections:Emails`, which production leaves off ([server](../../../../backend/tests/Oggio.Tests/CollectionSignupTests.cs), [page checks](../../../../frontend/e2e/specs/collection-signup.spec.ts)). PRIVACY.md says what is kept. Not built: ending a subscription after a bounce or a complaint. Considered complete on 17 December 2026, when [#555](https://github.com/QuinntyneBrown/oggio/issues/555) was closed.

## Overview

A collection page can carry a signup box. Anyone can leave an email address there to hear when new events join the collection, with no account and no household. Oggio sends nothing else until the person confirms through a link in their inbox, so an address typed by someone else gets one email and no more. This feature covers the signup box, the confirmation email, the confirm page, the stored subscription and what Oggio keeps about a subscriber.

**subscriber** — person whose email address is on a collection's list
**subscription** — stored row that links one address to one collection, unconfirmed until its owner confirms
**double opt-in** — rule that an address gets updates only after its owner follows a link sent to it
**express consent** — recorded agreement that Canada's anti-spam law requires before commercial email: here, the time of the confirmation and the page the signup came from

The update emails, their schedule and how a subscriber stops them are designed in [Send collection updates](../send-collection-updates/README.md). The page that holds the box is designed in [Open a collection page](../open-a-collection-page/README.md).

This feature changes two earlier rules. L1-028 and L2-193 criteria 1 and 3 allowed email only to an account or from a share. They now also allow it to a confirmed subscriber of a collection.

## Description

### The signup box

`og-signup-box` in `@oggio/components` draws the signup section of a `CollectionView` (L2-335 criterion 1). It shows the team's heading and text, "{Every Thursday | Once a month | When new events are added} · unsubscribe any time", "Email", "Sign up" and "We’ll only email you about {name}. See our privacy notice.", which links to `/privacy`. The view carries a signup section only while the collection's email updates are on and `CollectionMail.Ready` holds, so the box never offers what cannot be sent.

Before anything is sent, the box checks the address as typed. It shall be one `@` with text on both sides and a dot in the domain, and at most 254 characters. Otherwise "That email doesn’t look quite right." shows beside the field as an alert and nothing is sent (L2-335 criterion 2).

`CollectionClient.signUp` posts `{ email }` to `POST /api/collections/{slug}/signups`. The button reads "Signing up…" until the server answers, and a second press sends nothing. A 202 turns the box into "Check your inbox" and "We’ve sent a link to {email}. Tap it to confirm and you’ll get {name} updates — {every Thursday}." (L2-335 criterion 3). An error, or no answer within 10 seconds, shows "Couldn’t sign you up. Try again." and keeps the address in the field (L2-335 criterion 6).

### Storing a signup

`CollectionSignups.SignUp` resolves the slug through the collections document's `Slugs`. A slug that names no published collection with a signup section, or a moment when `CollectionMail.Ready` is false, answers 404. The server trims the address, writes it in lower case and checks it again with the rule shares use, `ShareContacts.CanMail`. An address it refuses answers 400.

Each case answers 202 with no body, so the answer never says whether the address is new, waiting, confirmed or stopped (L2-335 criterion 4):

| The address | What happens |
|---|---|
| Has stopped all Oggio emails | Nothing is stored or sent. `ShareStops.Stopped` finds its keyed hash under the empty account (L2-335 criterion 5). |
| Is new to this collection | A subscription is stored and a confirmation email is queued |
| Waits for confirmation, last email under 24 hours ago | Nothing is sent again (L2-335 criterion 5) |
| Waits for confirmation, last email 24 hours ago or more | `ConfirmSentTicks` moves to now and a new confirmation email is queued |
| Is confirmed | Nothing changes |

Queuing the email rather than sending it in the request keeps every answer equally fast, so its timing reveals nothing either. The confirmation is a `CollectionSends` row of the kind `confirm`, which the send job of [Send collection updates](../send-collection-updates/README.md) delivers within seconds. A confirmation takes a slot from the 20 a minute that exports and shares use.

### The subscription

`CollectionSubscriptions` holds one row per address and collection, unique on `CollectionId` and `Email`. Times are UTC ticks, so both databases can compare them:

| Column | Holds |
|---|---|
| `Id` | The subscription |
| `CollectionId` | The collection |
| `Email` | The address, trimmed and in lower case |
| `AddressHash` | The keyed hash that "Stop all Oggio emails" uses, so a stop finds the address's subscriptions without the address |
| `SignedUpTicks` | When it signed up |
| `ConfirmSentTicks` | When the last confirmation email was queued |
| `ConfirmedTicks` | When it was confirmed, or nothing |
| `SourcePage` | The page it came from, `https://oggio.ca/c/{slug}` |
| `LastSentTicks` | When its last update went, or nothing |

Nothing else is kept: no name, account, household, IP address or browser details (L2-340 criterion 1). The row has no account column, so it is neither part of an account's export nor removed with an account. It belongs to the address, and every email can end it (L2-340 criterion 4).

`ConfirmedTicks` and `SourcePage` are the express consent. They are kept while the subscription lasts (L2-340 criterion 2). When a subscription ends by unsubscribing, a bounce, a complaint or the collection's deletion, its row is deleted at once with the address. Only "Stop all Oggio emails" keeps anything, the keyed hash of L2-290 criterion 7 (L2-340 criterion 3).

`CollectionSignups.Sweep` deletes each unconfirmed subscription whose `ConfirmSentTicks` is 7 days old. The send job, `CollectionUpdateJob`, runs it every hour (L2-335 criterion 13). The same sweep deletes any address that signed up while its collection was being deleted.

### The confirmation email

`CollectionConfirmEmail` builds the email with an HTML and a plain-text part (L2-335 criteria 7 and 8):

- Subject "Confirm your {name} updates"
- "One tap and you’re in"
- "Someone — hopefully you — asked for {name} updates at this address. Confirm and we’ll email you {every Thursday}."
- The hero from the 1200 × 600 crop, "Confirm my email" and the link written out
- "Didn’t sign up? Ignore this email and you won’t hear from us. The link works for 7 days." and Oggio's postal address from `Email__PostalAddress`

It is drawn on [the card every email shares](../../account/schedule-the-morning-email/README.md#the-card) and stays light in a mail app's dark mode. Every link uses `https` on oggio.ca, and nothing in it is tracked.

### The link

`CollectionTokens.Confirm` makes the link `https://oggio.ca/c/{slug}/confirm?t={token}`. The token signs `collection-confirm.{subscription}.{expiry}` with HMAC-SHA-256 under the key that `UnsubscribeTokens` reads from the secret store. The prefix keeps a confirmation token from ever reading as an unsubscribe token or a share stop. It expires 7 days after the email was queued and holds no address (L2-335 criterion 9).

### The confirm page

The family route `c/:slug/confirm` loads `CollectionConfirm`, which needs no sign-in and no household. It reads `GET /api/collections/{slug}/confirm?t={token}`, which changes nothing, so a mail scanner that opens the link subscribes nobody (L2-335 criterion 10).

| Answer | The page |
|---|---|
| Waiting | "Confirm your {name} updates" with "Confirm" and "Not you? Close this page and nothing changes." |
| Already confirmed | "You’re in", as after "Confirm" |
| Expired, tampered with, for a signup that no longer exists, or for another collection | "This link has expired" with "Sign up again on the {name} page." and a link to it (L2-335 criterion 12) |

"Confirm" posts to `POST /api/collections/{slug}/confirm?t={token}` and reads "Confirming…" meanwhile. `CollectionSignups.Confirm` sets `ConfirmedTicks` if it is empty, so confirming again changes nothing. The page then reads "You’re in" and "We’ll email you {every Thursday} with what’s new in {name}." with "See the collection" (L2-335 criterion 11). A failure reads "Couldn’t confirm. Try again." above the same question.

A token is accepted only when its subscription's collection is the one the slug names now or named before, so a token moved to another address reads as expired. For an expired link, the name and link come from the slug in the address alone. When that slug names no published collection, the line "Sign up again…" is left out. The page reveals nothing more.

### Keeping the link private

`Program.cs` treats `/c/{slug}/confirm` and `/api/collections/{slug}/confirm` as it treats the unsubscribe paths. The query is dropped from telemetry before any handler runs, and every answer carries `Cache-Control: no-store`, `Referrer-Policy: no-referrer` and `X-Robots-Tag: noindex`.

`DeliveryLimits` gains a `signups` window of 10 a minute for each client IP on `POST /api/collections/{slug}/signups`. Confirm requests spend from the `links` window that unsubscribe uses, 20 a minute for each client IP. A refusal is 429 with a body that says nothing about the token (L2-341 criterion 6).

### What is never recorded

A subscriber's address is never logged, measured, reported or sent to a language model. Failures are logged by exception type only, as the share job does. The mail provider receives the address only to deliver the email (L2-340 criterion 5). [PRIVACY.md](../../../../PRIVACY.md) says what is kept about a subscriber, why, for how long, who receives it and how to stop (L2-340 criterion 6).

| Endpoint | Purpose |
|---|---|
| `POST /api/collections/{slug}/signups` | Stores a signup and queues the confirmation email |
| `GET /api/collections/{slug}/confirm?t=` | What the confirm page shows, as `{ state, name, slug, cadence }`; changes nothing |
| `POST /api/collections/{slug}/confirm?t=` | Confirms the subscription |

| Outcome | Result |
|---|---|
| A signup with a valid address | 202, whatever the address's state |
| An address the server refuses | 400 with "That email doesn’t look quite right." |
| No published collection with a signup box, or mail not ready | 404 |
| More than 10 signups, or 20 confirms and unsubscribes, a minute from one client IP | 429 |
| A confirm token that is expired, tampered with or for another collection | 200 with the expired state |

| Mock | States |
|---|---|
| Collection | [the signup box](../../../mocks/pages/collection/default.html) · [signing up](../../../mocks/pages/collection/signup-sending.html) · [the inbox message](../../../mocks/pages/collection/signup-sent.html) · [a mistyped email](../../../mocks/pages/collection/signup-invalid.html) · [failed](../../../mocks/pages/collection/signup-error.html) |
| Collection emails | [the confirmation email](../../../mocks/notifications/collection-email/confirm.html) |
| Confirm collection updates | [confirm](../../../mocks/pages/collection-confirm/default.html) · [confirming](../../../mocks/pages/collection-confirm/loading.html) · [confirmed](../../../mocks/pages/collection-confirm/done.html) · [expired](../../../mocks/pages/collection-confirm/expired.html) · [could not confirm](../../../mocks/pages/collection-confirm/error.html) |
| Admin · Collection | [counts only](../../../mocks/pages/admin-collection/email.html) |

**Design system** — [Signup box](../../../design-system/components/signup-box.html) · [Collection email](../../../design-system/components/collection-email.html) · [Text field](../../../design-system/components/text-field.html) · [Button](../../../design-system/components/button.html)

**Implementation references** — [signup-box.ts](../../../../frontend/projects/components/src/lib/signup-box/signup-box.ts) · [collection-client.ts](../../../../frontend/projects/api/src/lib/collection-client.ts) · [collection-confirm.ts](../../../../frontend/projects/oggio/src/app/collection-confirm/collection-confirm.ts) · [CollectionSignups.cs](../../../../backend/src/Oggio.Api/Email/CollectionSignups.cs) · [CollectionTokens.cs](../../../../backend/src/Oggio.Api/Email/CollectionTokens.cs) · [CollectionConfirmEmail.cs](../../../../backend/src/Oggio.Api/Email/CollectionConfirmEmail.cs) · [CollectionUpdateJob.cs](../../../../backend/src/Oggio.Api/Email/CollectionUpdateJob.cs) · [CollectionRows.cs](../../../../backend/src/Oggio.Infrastructure/CollectionRows.cs) · [ShareStops.cs](../../../../backend/src/Oggio.Api/Share/ShareStops.cs) · [EmailPreferences.cs](../../../../backend/src/Oggio.Api/Accounts/EmailPreferences.cs) · [AdminDirectory.cs](../../../../backend/src/Oggio.Api/Admin/AdminDirectory.cs) · [CreationLimiter.cs](../../../../backend/src/Oggio.Api/CreationLimiter.cs) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [PRIVACY.md](../../../../PRIVACY.md) · [Keep sensitive data out of logs](../../security/keep-sensitive-data-out-of-logs/README.md)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-335`](../../../specs/L2.md#l2-335-sign-up-and-confirm) | `L1-037` | Anyone shall be able to sign up for a collection's emails and shall get nothing but the confirmation email until the address is confirmed. |
| [`L2-340`](../../../specs/L2.md#l2-340-subscriber-privacy-and-consent) | `L1-037`, `L1-015` | Oggio shall keep only what it needs to send what a subscriber asked for, record their consent and delete the address when the subscription ends. |

<details>
<summary>L2-335: Sign up and confirm · Implemented</summary>

Mocks: [the signup box](../../../mocks/pages/collection/default.html), [signing up](../../../mocks/pages/collection/signup-sending.html), [check your inbox](../../../mocks/pages/collection/signup-sent.html), [a mistyped email](../../../mocks/pages/collection/signup-invalid.html), [failed](../../../mocks/pages/collection/signup-error.html), [the confirmation email](../../../mocks/notifications/collection-email/confirm.html), [confirm](../../../mocks/pages/collection-confirm/default.html), [confirmed](../../../mocks/pages/collection-confirm/done.html), [expired](../../../mocks/pages/collection-confirm/expired.html), [loading](../../../mocks/pages/collection-confirm/loading.html), [could not confirm](../../../mocks/pages/collection-confirm/error.html). The [Confirm email](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=sjAC4mcanNDHWorToYhmMn) is the design of the message.

Building this changes [L1-028](../../../specs/L1.md#l1-028-optional-family-accounts) and [L2-193](../../../specs/L2.md#l2-193-consent-and-privacy-of-emails-and-push) criteria 1 and 3, which allow emails only to an account or from a share.

**Acceptance Criteria:**
1. Given a signup section while email updates are on, when it renders, then it shows the team's heading and text, "{Every Thursday | Once a month | When new events are added} · unsubscribe any time", "Email", "Sign up" and "We’ll only email you about {name}. See our privacy notice." The notice links to `/privacy`.
2. Given an address that is not one `@` with text on both sides and a dot in the domain, or is over 254 characters, when "Sign up" is activated, then "That email doesn’t look quite right." shows beside the field, is announced, and nothing is sent.
3. Given a valid address, when "Sign up" is activated, then the button reads "Signing up…" until the server answers. The box then reads "Check your inbox" and "We’ve sent a link to {email}. Tap it to confirm and you’ll get {name} updates — {every Thursday}."
4. Given the signup, when the server accepts it, then it stores an unconfirmed signup and sends the confirmation email at once. The answer is the same whether the address is new, waiting, confirmed or has stopped all Oggio emails, so the page reveals nothing about who signed up.
5. Given an address, when it signs up for the same collection again within 24 hours, then no second confirmation email is sent. Given it has stopped all Oggio emails (L2-290), then no email is sent at all.
6. Given the server fails, when the page hears back or times out after 10 seconds, then "Couldn’t sign you up. Try again." shows and the address stays in the field.
7. Given the confirmation email, when it is read, then its subject is "Confirm your {name} updates". It holds "One tap and you’re in", "Someone — hopefully you — asked for {name} updates at this address. Confirm and we’ll email you {every Thursday}.", the hero, "Confirm my email" and the link written out.
8. Given the confirmation email, when it ends, then it reads "Didn’t sign up? Ignore this email and you won’t hear from us. The link works for 7 days." and Oggio's postal address. It has an HTML and a plain-text part, and nothing else is sent until the address is confirmed.
9. Given the link (`https://oggio.ca/c/{slug}/confirm?t={token}`), when it is made, then the token is signed (HMAC-SHA-256, a key in the secret store), names the signup, expires 7 days after it was sent and holds no address.
10. Given the link, when it is opened, then the page asks "Confirm your {name} updates" with "Confirm" and "Not you? Close this page and nothing changes." Opening it changes nothing, so a mail scanner subscribes nobody.
11. Given "Confirm", when the server accepts it, then the page reads "You’re in" and "We’ll email you {every Thursday} with what’s new in {name}." with "See the collection". Confirming again shows the same.
12. Given a link that is expired, tampered with or for a signup that no longer exists, when it is opened, then the page reads "This link has expired" with "Sign up again on the {name} page." and a link to it, and reveals nothing more.
13. Given an unconfirmed signup, when 7 days pass since its last confirmation email, then it is deleted.

</details>

<details>
<summary>L2-340: Subscriber privacy and consent · Partial</summary>

Mocks: [the small print](../../../mocks/pages/collection/default.html), [counts only](../../../mocks/pages/admin-collection/email.html).

**Acceptance Criteria:**
1. Given a signup, when it is stored, then Oggio keeps the address, the collection, when it signed up, when the last confirmation email went, when it was confirmed, the page it came from and when its last update went. It keeps no name, account, household, IP address or browser details.
2. Given a confirmation, when it is stored, then its time and page are the express consent that Canada's anti-spam law requires. They are kept while the subscription lasts.
3. Given a subscription, when it ends by unsubscribing, a bounce, a complaint or the collection's deletion, then the address is deleted at once. Only "Stop all Oggio emails" keeps anything: a keyed hash of the address (L2-290 criterion 7).
4. Given a subscription, when an account is exported or deleted, then the subscription is not part of it, because it belongs to the address and not to an account. Every email can end it.
5. Given a subscriber's address, when anything is logged, measured, reported or sent to a language model, then the address is not in it. The mail provider gets it only to deliver (L2-193 criterion 4).
6. Given PRIVACY.md, when this ships, then it says what is kept about a subscriber, why, for how long, who receives it and how to stop.

</details>

## Diagrams

### System context

A visitor signs up on the page and confirms from their inbox. The mail provider only delivers.

![System context](diagrams/c4-context.png)

### Containers

The API stores the signup and queues the email. A job in the same container sends it.

![Containers](diagrams/c4-container.png)

### Components

The same key that signs unsubscribe links signs confirmation links, under a prefix of their own.

![Components](diagrams/c4-component.png)

### Class structure

A subscription holds the address, the collection and the times that prove consent, and nothing more.

![Class structure](diagrams/class-structure.png)

### Behaviour — Sign up

Every signup with a valid address gets the same answer, whatever the address's state.

![Behaviour — Sign up](diagrams/sequence-sign-up.png)

### Behaviour — Confirm

Opening the link changes nothing. Only "Confirm" does.

![Behaviour — Confirm](diagrams/sequence-confirm.png)
