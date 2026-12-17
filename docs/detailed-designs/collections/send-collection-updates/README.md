# Send collection updates

**Status:** Partial. The Email updates tab, the email, the test email, the schedule, sending and stopping are built, behind `Collections:Emails`. Not built: ending a subscription after a bounce or a complaint, which needs a mail provider that reports them. Considered complete on 17 December 2026, when [#555](https://github.com/QuinntyneBrown/oggio/issues/555) was closed.

## Overview

A confirmed subscriber hears from a collection only when it has something new. At the time the team chose, Oggio looks for events that joined the collection since the subscriber's last email and, if there are any, sends one HTML email that lists them. Every email can stop that collection's emails, or every Oggio email, in one click. This feature covers the team's Email updates tab, the schedule, the send job, the email itself and stopping.

**update email** — HTML email that lists the events that joined a collection since the subscriber's last one
**cadence** — how often a collection's emails may go: when events are added, weekly or monthly
**mailing** — one collection's planned send on one Toronto date
**new event** — event that joined the collection after the subscriber's last email, or after they confirmed, and is still upcoming with a picture

Signing up and confirming are designed in [Subscribe to collection updates](../subscribe-to-collection-updates/README.md). When an event joins a collection is recorded as [Choose collection events](../choose-collection-events/README.md) describes.

This feature changes three earlier rules. L2-192 criteria 1 and 2 gain a kind of unsubscribe link that names a subscription, not an account. L2-194 criteria 4 to 7, which key, cap and address only an account's emails, now cover collection emails too. L2-290 criterion 5 now also ends every collection subscription of the address.

## Description

### The Email updates tab

The third tab of the collection editor holds `CollectionEmailsTab`, drawn as the [Email settings](../../../design-system/components/email-settings.html) page shows. Its values are part of `CollectionDraft.Emails`, so they are saved and published with the rest of the collection, and the job reads only the published version.

- **The switch** "Let families sign up for updates" with "Shows a signup box on the page and sends an HTML email to everyone on the list." A new collection has it on (L2-339 criterion 1). Turned off and published, the page loses its signup box and "Get updates", nothing is sent, the list is kept and the row in Collections reads "Emails off" (L2-339 criterion 6).
- **The counts** "Subscribers" (confirmed addresses, with "+{n} this week" since Monday or "None yet"), "Last sent" (a date or "Never") and "Next" ("Thu 18 Jun, 17:00", "When events are added" or "Mon 6 Jul, 08:00"). No open rate, click rate or other measure of reading is shown, because no email is tracked (L2-339 criteria 2 and 3).
- **Send** offers "When events are added" ("At most once a day"), "Weekly" ("Thursdays at 17:00") and "Monthly" ("First Monday, 08:00") (L2-339 criterion 4).
- **Next email** shows the subject and the events that would go now, up to 6, with an optional "Headline" (up to 80 characters) and "Intro" (up to 300) (L2-339 criterion 5).
- **Send me a test** sends the next email at once to the signed-in admin's own address and announces "Test email sent to {the admin’s email}".

`GET api/admin/collections/{id}/email` returns an `EmailSummary` of the saved draft: the subscribers and this week's, the last time, the next weekly and monthly times, how many events would go and the first 6. The tab writes the subject from that number and the name being typed. Both times come back so that a choice shows its next time before it is saved. Whether email can go out comes with the collection, as `emailsReady`, because the Page tab and the preview need it too. The summary never holds, lists or downloads a subscriber's address; only counts appear, on every admin screen and in every export (L2-339 criterion 8).

`CollectionMail.Ready` holds when `Collections:Emails` is `true` and `IMailSender.Ready`, `UnsubscribeTokens.Ready` and `Email:PostalAddress` are all set. The switch is there because production already has the other three, for sharing. It stays unset until signing up, sending and stopping all work. While it is false, the tab reads "Email updates can’t go out yet" and "Oggio’s email delivery, sender and postal address need setting up on the server first. Until then the page shows no signup box." (L2-339 criterion 7). Nothing is sent and no signup box shows (L2-337 criterion 8).

The headline and intro are for the next email only. `CollectionEmails` keeps them with `SetAt`, the time they were written, and a mailing that uses them keeps that time as `WordsTicks`. `CollectionEmails.Without` takes out words whose time a mailing already has: the editor and the test then show them as empty, the next mailing doesn't use them, and they don't make a page look unpublished. Words written to a draft and published after a mailing are still new, because no mailing has their time. Words nobody got, because no subscriber had anything new, wait for the next email. The job therefore never writes to the collections document, and an admin's save is never refused because an email went.

### The schedule

`CollectionUpdateJob` is a hosted service that plans every minute. For each published collection with email updates on, `CollectionUpdates.Plan` asks `CollectionEmails.Next` whether its time in `America/Toronto` has passed in the last 30 minutes (L2-337 criterion 1). A server that was down for longer leaves that day out, as the morning email does.

| Cadence | Time |
|---|---|
| When events are added | Every day at 17:00 |
| Weekly | Thursdays at 17:00 |
| Monthly | The first Monday of the month at 08:00 |

Once the time passes, the job reads the collection's events and adds one `CollectionMailings` row for the collection and that Toronto date, with the words if they are new, and how many subscribers it goes to. The pair is its key, so two replicas plan it once.

The same transaction queues one `CollectionSends` row of the kind `update` for each confirmed subscriber with at least one new event. New events come from `CollectionMembers`: rows that joined after the later of `LastSentTicks` and `ConfirmedTicks`, and whose event is still among the collection's events. A subscriber with nothing new gets nothing (L2-337 criterion 2). `CollectionSends` is unique on the subscription, the kind and the Toronto date, so a retry, a restart or two servers never send the same email twice (L2-337 criterion 3).

Every time compared here is when a collection's events were read, not when a row was written. An email built by another replica reads the events again unless it has them from the plan or later. So an event that joins while a list goes out is told once, in the next email.

An unpublished collection plans nothing, and a send whose collection was unpublished since it was queued is skipped. Deleting a collection deletes its waiting sends (L2-337 criterion 6).

### Sending

The send loop follows `ShareJob` (L2-337 criterion 4):

1. Every 5 seconds it reads up to 200 waiting rows: confirmations first, then updates, oldest first.
2. Each update takes a slot with `MailAllowance.TryTakeForUpdate`: one of the 20 a minute that exports and shares use, never the morning email's 80 (L2-337 criterion 5). It leaves five of the 20, so a long list never holds up an export, a share or a confirmation.
3. A conditional update claims the row before any work, so only one worker builds it.
4. The email is built from things as they stand now. It is skipped if the subscription is gone, the collection is unpublished, the address has stopped all Oggio emails, or no new event is left.
5. A temporary refusal is retried after 1, 2, 4, 8 and 8 minutes, then given up. An update still waiting for its first slot after 4 hours is given up too, so none arrives at night. A delivery that cannot be confirmed is never sent again. A row whose worker stopped halfway ends as failed after 5 minutes.
6. When an update is sent, `LastSentTicks` becomes the time its events were read, so an event that joins while it goes waits for the next one.

At 15 a minute, 1,200 emails take 80 minutes. With a start up to 30 minutes late, a list of that size still goes out within 2 hours of its time (L2-337 criterion 5). Rows that ended are deleted after 30 days, and every hour the loop also runs `CollectionSignups.Sweep`.

### The test email

`POST api/admin/collections/{id}/email/test` builds the next email from the saved draft and sends it at once to the signed-in admin's own address. Its subject is "[Test] {n} new in {name}", and its events are the ones the tab shows. It changes no subscriber's `LastSentTicks`. `DeliveryLimits` gains an hourly window of 5 for each admin (L2-337 criterion 7). It takes a slot with `MailAllowance.TryTakeForExport`, as every collection email does.

A test is of what is saved, so the button waits while the page has unsaved changes and says so. It belongs to no subscription. Its two links to stop open the page that says a link has ended, and it has no `List-Unsubscribe` header. The hero of a collection that is not published has no public address, so a test leaves it out, and its links to the collection work once it is published.

### The email

`CollectionUpdateEmail.Build` returns a `Mail` with an HTML and a plain-text part that hold the same content (L2-336):

- **From** "Oggio" at the sender the owner chose, `Email:Smtp:From`. That address is monitored, signed with DKIM, passes SPF and DMARC, and its replies are not read (L2-337 criterion 8).
- **Subject** "{n} new in {name}". The preheader is the first sentence of the intro.
- **Top** the wordmark linking to oggio.ca, "View in browser" opening the collection page, the hero from the 1200 × 600 crop linking to the page, the name, a headline and an intro. Without the team's headline and intro, the headline is "{n} new in {name}" and the intro is the tagline.
- **Events** at most 6 new events, in the collection's order. Each has its picture, "{SAT 13 JUN} · {11:30 AM}", the title, "{venue} · {price}" and "See the event", which opens the event's page on oggio.ca.
- **End** "See all {n} in {name}", "Want one good thing picked for your family every day?" and "Try Oggio, free".
- **Footer** "You’re getting this because you signed up for {name} updates ({every Thursday}).", "Unsubscribe from {name}", "Stop all Oggio emails" and Oggio's postal address from `Email__PostalAddress`.

The [Update email](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=o4QwVfshEUxMUB8H9jcpkx) is the design, drawn with `Frame` and its `Top`, `Photo`, `Accent` and `More` on [the card every email shares](../../account/schedule-the-morning-email/README.md#the-card). Buttons are at least 44 px tall and contrast is at least 4.5:1. It declares `color-scheme: light only` and stays light in a mail app's dark mode, as `ShareEmail` does. Every link uses `https` on oggio.ca. Every picture comes from oggio.ca with alt text: the hero from `/images/collections/`, and an event's from the address its collection page uses. No link is tracked or rewritten, and no pixel or remote font is used (L2-336 criteria 7 and 8). Text the team wrote is encoded as text in both parts (L2-336 criterion 9).

### Stopping

`Frame.WithStop` adds `List-Unsubscribe: <https://oggio.ca/unsubscribe?t={token}>` and `List-Unsubscribe-Post: List-Unsubscribe=One-Click` (RFC 8058). "Unsubscribe from {name}" in the footer uses the same address (L2-338 criterion 1). `CollectionTokens.Unsubscribe` signs `collection.{subscription}.{expiry}` under the unsubscribe key. It names the subscription and the kind `collection`, lasts 90 days and holds no address (L2-338 criterion 2).

`EmailController` learns the new kind:

- `GET api/unsubscribe` answers `{ kind: "collection", name, slug }` for a valid token, with `slug` null unless the collection is published. The page asks "Stop {name} emails?" and says "You’ll stop getting {name} updates. Other Oggio emails don’t change." with "Stop emails" and "Keep them". Opening it changes nothing (L2-338 criterion 3).
- `POST /unsubscribe`, from that page or a mail app's one-click request, deletes the subscription and its address before the next email is built, and its waiting send is not sent. The page reads "You won’t get {name} emails any more" and "Changed your mind? Sign up again on the collection page." with a link while it is published (L2-338 criterion 4).

"Stop all Oggio emails" is the existing link of `ShareStops` for the empty account. Saving it also deletes every collection subscription whose `AddressHash` matches, and no later signup from that address gets an email (L2-338 criterion 5). The page never shows the address, needs no sign-in and answers `Cache-Control: no-store` and `Referrer-Policy: no-referrer`. An expired or tampered link reads "This link has expired" (L2-338 criterion 7).

Ending every subscription of an address after a permanent bounce or a spam complaint (L2-338 criterion 6) is not built: the mail relay reports neither to Oggio. L2-194 is waiting for the same hook.

| Endpoint | Purpose |
|---|---|
| `GET api/admin/collections/{id}/email` | Counts, the next time, the subject and the events that would go now |
| `POST api/admin/collections/{id}/email/test` | Sends the next email to the signed-in admin |
| `GET api/unsubscribe?t=` | Names the collection of a collection token |
| `POST /unsubscribe?t=` | Ends the subscription, from the page or one click |

| Outcome | Result |
|---|---|
| A test sent | 202, then "Test email sent to {the admin’s email}" |
| More than 5 tests in an hour from one admin | 429 |
| Email cannot go out, or nothing is new | The tab's notice; a test answers 409 with the reason |
| No slot is free, or the mail provider refuses for now | 503, then "Email is busy. Try again in a minute." |
| A collection token that is expired or tampered with | 404, then "This link has expired" |

**Proposed design elements** — `CollectionSignups.EndAll` and the collection kind in `EmailController`.

| Mock | States |
|---|---|
| Admin · Collection | [email updates](../../../mocks/pages/admin-collection/email.html) · [emails off](../../../mocks/pages/admin-collection/emails-off.html) · [not set up](../../../mocks/pages/admin-collection/email-unavailable.html) |
| Messages | [test sent](../../../mocks/notifications/admin-collection-notice/test-sent.html) |
| Collection emails | [an update](../../../mocks/notifications/collection-email/default.html) · [no headline written](../../../mocks/notifications/collection-email/generated.html) |
| Unsubscribe | [stop one collection](../../../mocks/pages/unsubscribe/collection.html) · [stopped](../../../mocks/pages/unsubscribe/collection-done.html) |

**Design system** — [Email settings](../../../design-system/components/email-settings.html) · [Collection email](../../../design-system/components/collection-email.html) · [Switch](../../../design-system/components/switch.html) · [Radio group](../../../design-system/components/radio-group.html)

**Implementation references** — [CollectionUpdateJob.cs](../../../../backend/src/Oggio.Api/Email/CollectionUpdateJob.cs) · [CollectionUpdates.cs](../../../../backend/src/Oggio.Api/Email/CollectionUpdates.cs) · [CollectionUpdateTests.cs](../../../../backend/tests/Oggio.Tests/CollectionUpdateTests.cs) · [ShareJob.cs](../../../../backend/src/Oggio.Api/Share/ShareJob.cs) · [MorningEmailJob.cs](../../../../backend/src/Oggio.Api/Email/MorningEmailJob.cs) · [MailAllowance.cs](../../../../backend/src/Oggio.Api/Email/MailAllowance.cs) · [Frame.cs](../../../../backend/src/Oggio.Api/Email/Frame.cs) · [EmailController.cs](../../../../backend/src/Oggio.Api/Controllers/EmailController.cs) · [ShareStops.cs](../../../../backend/src/Oggio.Api/Share/ShareStops.cs) · [Share an event](../../share/share-an-event/README.md)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-336`](../../../specs/L2.md#l2-336-the-update-email) | `L1-037` | Each update shall list up to 6 new events in an HTML and plain-text email with no tracking, ending with both ways to stop. |
| [`L2-337`](../../../specs/L2.md#l2-337-when-updates-are-sent) | `L1-037`, `L1-021` | Updates shall go on the collection's schedule in Toronto time, only when something is new, once per subscription and date, within the shared mail allowance. |
| [`L2-338`](../../../specs/L2.md#l2-338-stop-collection-emails) | `L1-037` | Every update shall let the subscriber stop that collection, or every Oggio email, with one click, and a bounce or complaint shall end the address's subscriptions. |
| [`L2-339`](../../../specs/L2.md#l2-339-email-updates-in-oggio-admin) | `L1-037` | The Email updates tab shall turn signups on or off, set how often updates go, show counts only and send a test. |

<details>
<summary>L2-336: The update email · Implemented</summary>

The [Update email](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=o4QwVfshEUxMUB8H9jcpkx) is the design. Mocks: [an update](../../../mocks/notifications/collection-email/default.html), [no headline written](../../../mocks/notifications/collection-email/generated.html).

**Acceptance Criteria:**
1. Given an update, when it is sent, then it comes from "Oggio" at the sender the owner chose (L2-337 criterion 8) and its subject is "{n} new in {name}". The preheader is the first sentence of the intro.
2. Given the body, when it is read, then it shows the wordmark linking to oggio.ca, "View in browser" opening the collection page, the hero linking to the page, the collection's name, a headline and an intro.
3. Given the team wrote a Headline and Intro for the next email (L2-339 criterion 5), when the email is built, then it uses them. Otherwise the headline is "{n} new in {name}" and the intro is the tagline.
4. Given the new events, when they are listed, then at most 6 show in the collection's order. Each has its picture, "{SAT 13 JUN} · {11:30 AM}", the title, "{venue} · {price}" and "See the event", which opens the event's page on oggio.ca.
5. Given the end of the email, when it is read, then it has "See all {n} in {name}", "Want one good thing picked for your family every day?" and "Try Oggio, free".
6. Given the footer, when it is read, then it says "You’re getting this because you signed up for {name} updates ({every Thursday})." with "Unsubscribe from {name}" and "Stop all Oggio emails" (L2-338), and Oggio's postal address from `Email__PostalAddress`.
7. Given the email, when it is built, then it has an HTML and a plain-text part with the same content. The layout is the card of the other emails, in one column of at most 600 px (L2-189 criteria 7 and 10), with buttons at least 44 px tall and contrast of at least 4.5:1. The intro is 16 px. The name, each event's facts and the closing line are 14 or 15 px; a date, "View in browser" and the small print under the card are 12 px. It stays light in a mail app's dark mode, as the share email does.
8. Given every link and picture, when it is built, then each link uses `https` on oggio.ca. Each picture comes from Oggio's own `/images/`, apart from the wordmark of L2-189 criterion 6, and has alt text. No link is tracked or rewritten, and no pixel or remote font is used (L2-189 criterion 6).
9. Given text the team wrote, when it is put in the email, then it is encoded as text in both parts (L2-341 criterion 3).

</details>

<details>
<summary>L2-337: When updates are sent · Implemented</summary>

Mocks: [how often](../../../mocks/pages/admin-collection/email.html).

Building this changes [L2-194](../../../specs/L2.md#l2-194-sending-safeguards) criteria 4 to 6, which key, cap and address only an account's emails.

**Acceptance Criteria:**
1. Given how often, when it is "When events are added", then the collection is checked each day at 17:00. "Weekly" sends on Thursdays at 17:00 and "Monthly" on the first Monday of the month at 08:00. Every time is in `America/Toronto`.
2. Given a confirmed subscriber, when their time comes, then they get an email only if at least one event joined the collection since their last email, or since they confirmed, and is still upcoming with a picture. Otherwise nothing is sent.
3. Given sending, when it runs, then each email is keyed by subscription and Toronto date. A retry, a restart or two servers never send the same email twice.
4. Given the job, when it runs, then it follows the export and share jobs: it claims a row with a conditional update before any work, retries a temporary refusal for up to 30 minutes, never resends a delivery it cannot confirm, and ends a row whose worker stopped halfway after 5 minutes.
5. Given the mail allowance, when collection emails go out, then they take slots from the 20 a minute that exports and shares use, never the morning email's 80 (L2-194 criterion 5). A list of 1,200 subscribers is sent within 2 hours of its time.
6. Given a collection that is unpublished, when its time comes, then nothing is sent to it. Given one that is deleted, then its waiting emails are deleted.
7. Given "Send me a test", when it is activated, then the next email goes at once to the signed-in admin's own address with the subject "[Test] {n} new in {name}". It changes no subscriber's last email, and an admin can send 5 an hour.
8. Given email delivery, the sender or `Email__PostalAddress` is not set, when it is time to send, then nothing is sent and no signup box shows (L2-339 criterion 7). The sender is a monitored address of Oggio, signed with DKIM, passing SPF and DMARC, and its replies are not read.

</details>

<details>
<summary>L2-338: Stop collection emails · Partial</summary>

Mocks: [stop one collection](../../../mocks/pages/unsubscribe/collection.html), [stopped](../../../mocks/pages/unsubscribe/collection-done.html), [the footer](../../../mocks/notifications/collection-email/default.html).

Building this changes [L2-192](../../../specs/L2.md#l2-192-unsubscribing-from-an-email) criteria 1 and 2 (a new kind of link), [L2-194](../../../specs/L2.md#l2-194-sending-safeguards) criterion 7 and [L2-290](../../../specs/L2.md#l2-290-stop-share-emails) criterion 5.

**Acceptance Criteria:**
1. Given an update email, when it is sent, then it carries `List-Unsubscribe: <https://oggio.ca/unsubscribe?t={token}>` and `List-Unsubscribe-Post: List-Unsubscribe=One-Click` (RFC 8058). Its footer has "Unsubscribe from {name}" with the same address and "Stop all Oggio emails" (L2-290).
2. Given the token, when it is made, then it is signed like L2-192, names the subscription and the kind "collection", lasts 90 days and holds no address.
3. Given the footer link, when it is opened, then the page asks "Stop {name} emails?" and says "You’ll stop getting {name} updates. Other Oggio emails don’t change." with "Stop emails" and "Keep them". Opening it changes nothing.
4. Given "Stop emails" or a one-click request, when the server accepts it, then the subscription and its address are deleted before the next email is built, and a waiting email for it is not sent. The page reads "You won’t get {name} emails any more" and "Changed your mind? Sign up again on the collection page." with a link to it while it is published.
5. Given "Stop all Oggio emails", when it is saved, then it also ends every collection subscription of that address, and no new signup from it gets an email (L2-335 criterion 5).
6. Given an address that bounces permanently or is reported as spam, when the mail provider says so, then every collection subscription of that address is deleted.
7. Given the page, when it shows, then it never shows the address. It needs no sign-in and sends `Cache-Control: no-store` and `Referrer-Policy: no-referrer` (L2-192 criterion 7). An expired or tampered link reads "This link has expired" as in L2-192 criterion 6.

</details>

<details>
<summary>L2-339: Email updates in Oggio Admin · Implemented</summary>

Mocks: [email updates](../../../mocks/pages/admin-collection/email.html), [emails off](../../../mocks/pages/admin-collection/emails-off.html), [not set up](../../../mocks/pages/admin-collection/email-unavailable.html), [test sent](../../../mocks/notifications/admin-collection-notice/test-sent.html).

**Acceptance Criteria:**
1. Given the Email updates tab, when it renders, then it shows the switch "Let families sign up for updates" with "Shows a signup box on the page and sends an HTML email to everyone on the list." A new collection has it on.
2. Given the switch is on, when the tab renders, then it shows "Subscribers" (confirmed addresses, with "+{n} this week" since Monday or "None yet"), "Last sent" (a date or "Never") and "Next" ("Thu 18 Jun, 17:00", "When events are added" or "Mon 6 Jul, 08:00").
3. Given the counts, when they render, then no open rate, click rate or other measure of reading is shown, because no email is tracked.
4. Given "Send", when it renders, then it offers "When events are added" ("At most once a day"), "Weekly" ("Thursdays at 17:00") and "Monthly" ("First Monday, 08:00").
5. Given "Next email", when it renders, then it shows the subject, the events that would go now (up to 6) and optional "Headline" (up to 80 characters) and "Intro" (up to 300). They are used for the next email only and then cleared. "Send me a test" announces "Test email sent to {the admin’s email}".
6. Given the switch is turned off, when the change is published, then the page loses its signup box and "Get updates", nothing is sent, and the list is kept. The row in Collections reads "Emails off".
7. Given email delivery, the sender or Oggio's postal address is not set on the server, when the tab renders, then it reads "Email updates can’t go out yet" and "Oggio’s email delivery, sender and postal address need setting up on the server first. Until then the page shows no signup box."
8. Given any admin screen or export, when it is shown, then it never shows, lists or downloads a subscriber's address. Only counts appear.

</details>

## Diagrams

### System context

The team sets how often a collection emails. Oggio decides who gets one and hands it to the mail provider.

![System context](diagrams/c4-context.png)

### Containers

The planning and sending jobs run inside the API, beside the share and export jobs.

![Containers](diagrams/c4-container.png)

### Components

A mailing is planned once per date; each email is claimed once and built from things as they stand.

![Components](diagrams/c4-component.png)

### Class structure

A mailing belongs to a collection and a date; a send belongs to a subscription, a kind and a date.

![Class structure](diagrams/class-structure.png)

### Behaviour — Plan a mailing

Only subscribers with something new get a send.

![Behaviour — Plan a mailing](diagrams/sequence-plan-a-mailing.png)

### Behaviour — Send an update

Each email is claimed before any work and checked again before it leaves.

![Behaviour — Send an update](diagrams/sequence-send-an-update.png)

### Behaviour — Stop a collection's emails

One click from the mail app or the page ends the subscription and deletes the address.

![Behaviour — Stop a collection's emails](diagrams/sequence-stop-a-collections-emails.png)
