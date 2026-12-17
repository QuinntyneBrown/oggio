# Export account data

## Overview

A signed-in family can ask for everything Oggio holds about its account in one file. The design draws one button, "Download my data", and one message, "Getting your file ready. We’ll email it to you within an hour." The file is therefore not downloaded on My Account: Oggio builds it, emails a link to the Google address, and serves the file from a page that opens only for the account it belongs to. This is the family's copy of its data, and the counterpart of [Delete an account](../delete-an-account/README.md).

**export** — one request for one file, with a status of pending, ready, failed, used or expired
**link token** — 256 random bits in the email link's fragment, of which only the SHA-256 is stored
**pending** — an export that was requested and has not yet been emailed

A household with no account has no export; its "Your data" section on Household only deletes (L2-066).

## Description

`DataPanel` renders the section. `request()` calls `ExportApi.request`, which posts `POST /api/account/export` with no body. The button goes busy and keeps focus by using `aria-disabled`, not `disabled`. A 202 shows the design's message and the pending status line; a 200 with `alreadyPending` shows "We’re already getting your file ready. Check your email within the hour."; a 429 says the family has asked a few times today; any other failure shows "Couldn’t start your download. Please try again." (L2-211). `GET /api/account` carries the export status, so the section needs no extra call (L2-213 criterion 9).

`ExportStore.Request` queues work by inserting one pending `ExportRow`, unless one is pending or ready (then it answers `alreadyPending`) or three were requested in 24 hours (429). Every minute `ExportJob` checks for pending work and reserves one of the 20 slots available to exports in the shared 100-per-minute mail budget. It calls `ExportBuilder.Build`, which reads only the account's own rows through an allow-list of fields and writes one JSON document: `about`, `version`, `exportedAt`, `account`, `household`, `plans`, `saved`, `sitterBookings`, `picks`, `contacts`, `preferences` and `devices`. `contacts` holds the people saved for [sharing events](../../share/share-an-event/README.md). `saved` and `sitterBookings` are the household's saved events and sitter dates (L2-247). It holds no session value, token, hash, push endpoint, address or other household (L2-212). The file is stored encrypted at rest with the token's hash. `ExportEmail` writes a transactional email on [the card every email shares](../../account/schedule-the-morning-email/README.md#the-card), as the [Data Email](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=aQ8ubYwBrzPzDynCHkE7CT) draws it. `SmtpMailSender` sends it from `account@oggio.ca` to the Google address, with no tracking and no part of the file. After three failures within 45 minutes the export is "failed" and My Account shows "We couldn’t send your file." with "Try again" (L2-215).

The link opens `/account/export#t=…`. The server applies `no-store`, `no-referrer` and `noindex` even when serving the shared application shell. `ExportDownload` strips the fragment immediately. A visitor who needs to sign in sees “Sign in to download”. Only leaving for Google saves the token in this tab’s session storage. The page removes the entry on return and rejects it after ten minutes. File details never consume the link.

The download button posts the token in the body to `/api/account/export/download`. `ExportStore` checks the hash, account, status and expiry, then claims the file for one request. `ExportController` waits for the entire attachment, including the compression trailer, to finish before marking the link used and deleting the encrypted file and hash. An interrupted write releases the claim for retry. A wrong-owner, expired, used or unknown link gets the same 404 and “This link has expired” message (L2-214).

The endpoints run only for the session's account, refuse cross-site requests, and are rate limited; logs hold the time, a hash of the account, a size and a result (L2-220).

[Acceptance tests and isolated SMTP measurements](../../../test-plans/export-download/inbox.md) cover the request, the contents of two families’ files, retry and cleanup. The request, delivery and download use a process-local salted account hash in the audit log.

**Mocks** — [Your data](../../../mocks/pages/account/default.html) · [Requesting](../../../mocks/pages/account/export-requesting.html) · [Pending](../../../mocks/pages/account/export-pending.html) · [Failed](../../../mocks/pages/account/export-failed.html) · [Message](../../../mocks/notifications/account-toast/download.html) · [Already preparing](../../../mocks/notifications/account-toast/download-pending.html) · [Couldn’t start](../../../mocks/notifications/account-toast/download-failed.html) · [Export email](../../../mocks/notifications/export-email/default.html) · [Download page](../../../mocks/pages/export-download/default.html) · [Signed out](../../../mocks/pages/export-download/signed-out.html) · [Downloading](../../../mocks/pages/export-download/downloading.html) · [Done](../../../mocks/pages/export-download/done.html) · [Expired](../../../mocks/pages/export-download/error.html). The pending and failed states, two messages, the email and the page are derived, not drawn in Magic Patterns.

**Design system** — [Data panel](../../../design-system/components/data-panel.html) · [Toast](../../../design-system/components/toast.html) · [Email preview](../../../design-system/components/email-preview.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-210`](../../../specs/L2.md#l2-210-your-data-section) | `L1-028`, `L1-015` | The section shall hold the download action, a rule and the delete action, in the design's words, and shall be absent for a household with no account. |
| [`L2-211`](../../../specs/L2.md#l2-211-download-my-data) | `L1-028` | Activating the button shall show a busy state, then the message that a file will be emailed within an hour, or a message that says why not. |
| [`L2-212`](../../../specs/L2.md#l2-212-what-the-export-file-holds) | `L1-028`, `L1-021` | The export shall be one JSON file of the account's own data, with an `about` section, and shall hold no secret, hash, token or other account's data. |
| [`L2-213`](../../../specs/L2.md#l2-213-requesting-the-export-and-its-job) | `L1-028`, `L1-021` | POST shall queue one export at a time, allow three a day, build the file in a job, retry three times, and send a 256-bit single-use link valid 7 days. |
| [`L2-214`](../../../specs/L2.md#l2-214-the-export-email-and-the-download-page) | `L1-028`, `L1-021` | The email shall carry only the link; the link shall open a page that downloads only for the signed-in account, and every failure shall read as expired. |
| [`L2-215`](../../../specs/L2.md#l2-215-export-while-it-is-pending-or-has-failed) | `L1-028` | The section shall show a status line while an export is pending and an alert with Try again after a failed one. |
| [`L2-220`](../../../specs/L2.md#l2-220-export-and-deletion-security-and-privacy) | `L1-028`, `L1-021` | The endpoints shall be limited to the caller's account, refuse cross-site requests, be rate limited and carry no personal data in logs. |
| [`L2-221`](../../../specs/L2.md#l2-221-your-data-layout-and-accessibility) | `L1-028`, `L1-019`, `L1-020` | The section and the download page shall reflow from XS to XL, have 44 px targets and pass axe in both themes. |
| [`L2-222`](../../../specs/L2.md#l2-222-export-and-deletion-performance) | `L1-028`, `L1-022` | The request shall answer at p95 within 300 ms, the file shall build in 5 seconds and the section shall add at most 2 KB. |
| [`L2-223`](../../../specs/L2.md#l2-223-the-privacy-notice-covers-accounts) | `L1-028`, `L1-015`, `L1-021` | PRIVACY.md shall say what the export holds and how it is delivered, marked as planned until the feature ships. |

Open assumptions: one JSON file with no second summary file; link valid 7 days, used once, downloads only when signed in as the account; one pending export and three a day.

## Diagrams

### System context

The mail provider is the only outside party; it receives the Google email and the message, never the file.

![System context](diagrams/c4-context.png)

### Containers

The job and the API share the database; the file lives there, encrypted, until it is used, expires or the account is deleted.

![Containers](diagrams/c4-container.png)

### Components

The builder reads through an allow-list; the service owns the one-at-a-time and three-a-day rules and the redemption checks.

![Components](diagrams/c4-component.png)

### Class structure

An export record holds the status, the token's hash and the encrypted file, and never the token.

![Class structure](diagrams/class-structure.png)

### Behaviour — Request the export

The request only queues; the email follows from the job.

![Behaviour — Request the export](diagrams/sequence-request-the-export.png)

### Behaviour — Download from the email link

Opening the page leaves the link available. A failed transfer offers a retry. An invalid link reads as expired.

![Behaviour — Download from the email link](diagrams/sequence-download-from-the-email-link.png)
