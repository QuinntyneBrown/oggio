# Share an event

**Status:** In progress in [#532](https://github.com/QuinntyneBrown/oggio/issues/532). Saved contacts are built: [ShareController](../../../../backend/src/Oggio.Api/Controllers/ShareController.cs), [ShareContacts](../../../../backend/src/Oggio.Api/Share/ShareContacts.cs). So is sending: [ShareQueue](../../../../backend/src/Oggio.Api/Share/ShareQueue.cs), [ShareJob](../../../../backend/src/Oggio.Api/Share/ShareJob.cs), [ShareEmail](../../../../backend/src/Oggio.Api/Share/ShareEmail.cs), [ShareStops](../../../../backend/src/Oggio.Api/Share/ShareStops.cs). The Share page is planned.

## Overview

A signed-in family can email an event to people in the household and to anyone else it adds. Each person gets a separate email with the event, a link to its page on Oggio, and a link to oggio.ca. A film has no page of its own, so its email has only the second link. This feature covers the Share button, the Share page, saved contacts, the send queue, the email and the links that stop it.

**contact** — a person an account has saved an email for, either a household member or someone else
**member** — the household slot a family contact belongs to: `partner`, or a child's slot
**one-time person** — someone added without saving; the address goes only with that share
**stop** — a person's choice to get no more share emails, from one account or from every account
**address hash** — an HMAC-SHA-256 of the trimmed, lower-case email under the unsubscribe key

Signing in and returning to the page belong to [Sign in with Google](../../account/sign-in-with-google/README.md). The emails a family sends itself belong to [Schedule the morning email](../../account/schedule-the-morning-email/README.md).

## Description

### The page

`SharePage` opens at `/share/event/:id` or `/share/film/:id`. It makes two reads at once: the event, and the household's people with the saved contacts and who has stopped these emails. Saving a contact then refreshes only the second. Names and ages of family members come from the household each time, so a changed name never goes stale. Both addresses join the list of places sign-in may return to, and neither needs a household.

A pick shows **Share** only when its ID is one Oggio can look up again, so samples never offer it. "Back" and "Back to today" open the page Share came from.

`KeepOpener` is the router's reuse strategy. When Share opens, it sets that page aside instead of closing it, with its scroll, the place of each sideways row and the button that was pressed. Coming back to the same address, by "Back" or by the browser, puts it all back, so a search in Ahead is still there. Going anywhere else closes the waiting page. Nothing else is ever kept.

Someone who arrived from an address or from signing in goes to Today, or to Explore when there is no household.

`ShareList` holds the people and who is chosen for as long as the page is open. One editor is open at a time. The browser checks a name, email or note before asking the server, with the same words, because a one-time person is not saved and so has no earlier check. An unchanged request keeps its `Idempotency-Key` when it is tried again. Any change to it gets a new key.

On a phone the button is pinned above the tabs. The "removed" message, with its "Undo", sits above the button.

Each person is one wrapping row: the tick box, the initial, the name and address, then "Add email", "Change email" or "Edit". The button drops to its own line only where the name would have less than 8 rem. An open editor takes the full width under the row.

The preview beside the form is a small Angular copy of the email's layout. It follows the note as it is typed and is left out below LG.

### Contacts

`ShareContacts` holds one row per saved address and belongs to the account, so Explore can share without a household. A family row stores the member slot and no name. Any other row stores the name.

Saving the household moves or deletes family rows in the same transaction, with the same `PreviousIndices` mapping that keeps weekly plans on the right child. A moved address gets a new contact ID, so a page opened before the change is refused instead of reaching the wrong child. Saving a family address also renews the household's version. If the household is being edited at that moment, the second save is refused, so an address never outlives its person. "Delete everything" on Household deletes family rows and keeps other people. Deleting the account deletes every contact and queued share through `AccountDeletion`, which the offline restore also uses.

### Sending

The request names an event, contact IDs, any one-time people and the note. It cannot carry a title, time, price, picture or link, and an unexpected field is refused. `ShareEvents` finds the event in the stored listings by its full or 16-character ID, or the film by its number. `ShareEvents.LinkTo` is the only place that decides where **See the event** goes.

Names and notes pass `ShareText`, which refuses anything a mail app could turn into a link. It reads wide letters and invisible characters as a browser does.

`ShareQueue` writes one `Shares` row per person in one serializable transaction, after it counts the account's rows from the last 24 hours. The `Idempotency-Key` is unique for the account and the person's position, so a repeated request answers as the first one did and adds nothing.

`ShareJob` follows `ExportJob`: it claims a row with a conditional update before any work. Every five seconds it looks for waiting rows. For each one it checks the event, the account and then the stops again, builds the email and hands it over. Share emails take slots from the 20 that exports use, so the 80 slots the morning email uses first stay free. A clear temporary refusal is retried for up to 30 minutes. An unconfirmed delivery is never sent again. A row whose worker stopped halfway is ended as failed after five minutes. While sharing is off, the job only tidies up once an hour.

When a row finishes, the same update clears its name, address and note. The rest of the row is deleted after 30 days.

### The email

`ShareEmail` encodes every value and returns an HTML and a text part, drawn on [the card every email shares](../../account/schedule-the-morning-email/README.md#the-card). It keeps the light design in every mail app, because the person reading it may never have seen Oggio. `SmtpMailSender` gains a sender name so that the email reads "{first name} via Oggio". The picture is used only when its address is one of Oggio's own `/images/` files.

**See the event** opens the event's page. Its address ends with `?from=` and a signed first name, so that page can say who sent it. The address written under the button leaves that part out, because it is there to be read. A film has no page, so its email has neither.

### Stopping

Each email carries two signed links. The token holds the address hash, the account (for one sender), the kind and an expiry 90 days away. It has to stand alone because the address is erased once the email has gone. `GET` shows the question and changes nothing. `POST` writes a `ShareStops` row. A link from a sender whose account is gone has nothing left to stop.

A stop for every sender has no account and outlives them all. **Changing `Email__UnsubscribeKey` would forget every stop**, because the hashes would no longer match. The [operator guide](../../../deployment.md#sharing-and-admin-imports) says to keep the key for good.

### Availability

Sharing is on when `Share:Enabled`, email delivery and `Email:PostalAddress` are all set. `GET /api/share` answers `{"available":true}` or `{"available":false}`, and the web app asks once per visit. It answers 200 both ways, so a visit to Today leaves no failed request in the browser's log. Every other share address also answers 404 when it is off.

| Endpoint | Purpose |
|---|---|
| `GET /api/share` | Says whether sharing is available. No account needed. |
| `GET /api/share/{kind}/{id}` | The event. |
| `GET /api/share/people` | The family, the saved people and who has stopped these emails. |
| `PUT /api/share/family/{member}` | Saves an address, or removes it when empty. |
| `POST`, `PUT` and `DELETE /api/share/people` | Adds, changes or removes another person. |
| `POST /api/share` | Queues the emails. Needs an `Idempotency-Key`. |
| `GET /api/unsubscribe` | Says what a stop link is about. No account needed. |
| `POST /unsubscribe` | Applies it. A mail app's one-click button calls the same address. |

| Outcome | Result |
|---|---|
| Accepted | 202, then "Shared with {names}" |
| Invalid email, name or note | 400 ProblemDetails beside the field |
| The household changed at the same moment | 409, and the page reads the people again |
| Not signed in | 401, then sign-in and back to this event |
| Another account's contact, or sharing is off | 404 |
| Someone has stopped these emails | 409, and the row reads "Doesn’t want these emails" |
| The event has ended or left the listings | 410 |
| More than 50 emails in 24 hours | 429 with `Retry-After` |

### Order of work

The tables and their grants are released before any code reads them, because account deletion and export use them as soon as contacts exist. Contacts come next, then sending, then the page. The button reaches Today and Film first, then the carousels and Ahead, then Explore, where every event in an area file carries a short ID. That file stays under 1 MB (L2-284).

**Mocks** — [Share](../../../mocks/pages/share/default.html) · [No emails yet](../../../mocks/pages/share/empty.html) · [Adding someone](../../../mocks/pages/share/adding.html) · [Sending](../../../mocks/pages/share/sending.html) · [Sent](../../../mocks/pages/share/sent.html) · [Failed](../../../mocks/pages/share/error.html) · [The email](../../../mocks/notifications/share-email/default.html) · [A film](../../../mocks/notifications/share-email/no-link.html) · [Stop one sender](../../../mocks/pages/unsubscribe/share.html) · [Stop all](../../../mocks/pages/unsubscribe/share-all.html)

**Design system** — [Settings section](../../../design-system/components/settings-section.html) · [Checkbox](../../../design-system/components/checkbox.html) · [Form field](../../../design-system/components/form-field.html) · [Textarea](../../../design-system/components/textarea.html) · [Event card](../../../design-system/components/event-card.html) · [Email preview](../../../design-system/components/email-preview.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-285`](../../../specs/L2.md#l2-285-share-button) | `L1-033` | Every event surface shall offer "Share" beside the event's own link, keep the event through sign-in and hide the button when sharing is unavailable. |
| [`L2-286`](../../../specs/L2.md#l2-286-choose-family-members) | `L1-033` | The Share page shall list the rest of the household, save an optional email for each person and start with nobody chosen. |
| [`L2-287`](../../../specs/L2.md#l2-287-other-people) | `L1-033` | A family shall be able to add, change and remove other people, or add someone for one share only. |
| [`L2-288`](../../../specs/L2.md#l2-288-send-a-share) | `L1-033` | A share shall be sent once however often it is retried, and shall say who gets it, or why it was not sent. |
| [`L2-289`](../../../specs/L2.md#l2-289-the-share-email) | `L1-033` | Each person shall get their own HTML and text email, built from Oggio's record of the event, with the link to the event's page, which a film does not have, and always oggio.ca. |
| [`L2-290`](../../../specs/L2.md#l2-290-stop-share-emails) | `L1-033` | Anyone who gets a share email shall be able to stop one sender or all of Oggio without an account. |
| [`L2-291`](../../../specs/L2.md#l2-291-sharing-privacy-and-limits) | `L1-033` | Contacts shall be private to the account, limited in number, erased with it, and never logged or sent to a language model. |
| [`L2-292`](../../../specs/L2.md#l2-292-share-layout-and-accessibility) | `L1-033` | The page shall work from XS to XL, by keyboard and screen reader, in both themes. |

## Diagrams

### System context

The family chooses who to tell. Oggio hands one email per person to the mail provider.

![System context](diagrams/c4-context.png)

### Containers

The API queues each email in the database and a background job in the same container sends it.

![Containers](diagrams/c4-container.png)

### Components

Only the server reads the event's facts. The page never supplies them.

![Components](diagrams/c4-component.png)

### Class structure

Three tables hold contacts, queued emails and stops.

![Class structure](diagrams/class-structure.png)

### Behaviour — Send a share

The answer comes back once the emails are queued. The personal parts of each row go as soon as it finishes.

![Behaviour — Send a share](diagrams/sequence-send-a-share.png)

### Behaviour — Stop share emails

The link needs no account, and opening it changes nothing.

![Behaviour — Stop share emails](diagrams/sequence-stop-share-emails.png)
