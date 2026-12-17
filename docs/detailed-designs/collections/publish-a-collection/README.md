# Publish a collection

**Status:** In progress in [#555](https://github.com/QuinntyneBrown/oggio/issues/555). The bar with Discard and Save draft, the question before leaving and the loading, failed and missing states are built. So is publishing now or at a time, with the list of what is missing, the schedule job, "Cancel schedule", unpublishing and deleting. What unpublishing and deleting do to subscribers and to carousels on Today comes with those features.

## Overview

Families see a collection only after the team publishes it. Until then every change stays in the draft, and a published collection keeps its live version until the changes are published. This feature covers the bar that holds unsaved changes, saving a draft, publishing now or at a time, the job that publishes at that time, unpublishing, deleting, and the editor's loading and failure states.

**publish** — making the saved draft the live version that families see
**scheduled time** — moment, in Toronto time, at which a server job publishes a collection
**unpublish** — returning a published collection to a draft while keeping its subscribers
**delete** — removing a collection, its subscribers and its page for good

The editor and its saves are designed in [Manage collections](../manage-collections/README.md). What a published collection shows is designed in [Open a collection page](../open-a-collection-page/README.md).

## Description

### The bar

The bar sits at the foot of the editor, in the template of `Collection`. While the draft differs from the loaded copy it reads "Unsaved changes · the live page won’t change until you publish" on a published collection, or "Unsaved changes · it stays a draft until you publish" on any other. It offers "Discard", "Save draft" and "Publish", which reads "Publish changes" once the collection is published. A draft with nothing unsaved keeps the bar with "Draft · it stays a draft until you publish" and "Publish" only. A published collection whose saved draft differs from its live version keeps it too, with "Unpublished changes" and "Publish changes" only, or the saved changes could not be published without typing something. `CollectionDetail.Unpublished` says so. While a time is set the bar reads "Scheduled" and when it goes live, so the time can be moved, or the page published early, in the same dialog (L2-330 criterion 1). Each button keeps its label. The three share a row from 375 px and wrap on a smaller phone.

"Save draft" sends the `PUT` of [Manage collections](../manage-collections/README.md) and announces "Draft saved". `Live` does not change, and the editor reopens with the saved draft (L2-330 criterion 2). "Discard" returns the editor to the last saved version. `keepCollectionChanges`, a `canDeactivate` guard shaped like the carousel editor's `keepChanges`, asks "Discard your changes?" before the admin leaves a dirty editor or signs out (L2-330 criterion 8).

### Publishing

"Publish" opens `CollectionPublish`, the dialog. It asks "Publish {name}?", or "Publish your changes?" once the collection is published. It states the address and the number of events and, with subscribers, that they get the next update as normal. It offers "Now" or "At a date and time" in Toronto time, with "Publish now" or "Schedule", and "Cancel" (L2-330 criterion 3). The date and time start at tomorrow, 07:00, or at the time already set. A refused time keeps the dialog open with its reason under the field.

`publishProblems` in `collection-words.ts` runs in the browser before anything is sent. It needs a name, a tagline, a hero with alt text, a rule without a problem, the words or event of every section, and at least one section that shows something. A failure publishes nothing. Each field shows its error, a summary "Fix {n} things before publishing" links to each one, and focus moves to the summary (L2-330 criterion 4). A link opens the tab and the section that hold the field, then goes to it. From then on the list is worked out again from the draft, so each line goes as its gap is filled.

`PublishCheck` repeats these rules on the server and answers with the first problem, named by its field as for a save. The editor lists them all already, so it meets one only when something changed meanwhile.

`POST api/admin/collections/{id}/publish` carries the current draft, the loaded `Version` and the time, if any, so one request saves and publishes. Its body, `PublishRequest`, is the one of a save with `GoesLiveAt`, a date and time on Toronto's clock such as `2026-06-15T07:00`. The server turns it into a moment, so a browser in another time zone changes nothing. An hour that the clocks skip in March is read an hour later. `AdminCollections.Save` repeats the checks of a save and `PublishCheck`, then writes the collections document once. The history gains a line for the changes, if any, and "published it". Publishing a page that families already see changes nothing. The body may be 64 KiB, as for a save (L2-093).

- **Now** copies the draft into `Live`, sets `PublishedAt` and keeps the slug for good, so an address that was replaced redirects to the new one. The page is live within 1 minute, the longest time a public answer may be cached. The editor shows "Published · oggio.ca/c/{slug}" with "View page" (L2-330 criterion 5).
- **At a date and time** sets `GoesLiveAt`. A time less than 5 minutes ahead answers "Choose a time at least 5 minutes from now.", and one more than 365 days ahead answers "Choose a time within a year." Nothing changes then. Otherwise the status reads "Goes live {Mon 15 Jun}, {07:00}" and "Scheduled for {Mon 15 Jun}, {07:00}" is announced (L2-330 criterion 6). The history gains "scheduled it for {Mon 15 Jun, 07:00}".

Changes to a published collection can wait for a time too. `GoesLiveAt` is then set beside `Live`, the status stays "Published" and the page does not change until the time comes. Saving a draft that matches the live version clears the time, because nothing is left to wait for.

A scheduled collection publishes its latest saved draft. While a time is set, every save runs `PublishCheck` as well, so the job never meets a draft without a name, tagline, hero, alt text or a working rule. The publish summary and "Fix {n} things before publishing" appear on such a save. The job does not wait for events: a collection whose events all end before its time goes live with the page of L2-333 criterion 5.

### The schedule job

`CollectionSchedule` is a hosted service that runs every 30 seconds, whether or not anyone is signed in. It publishes each collection whose `GoesLiveAt` has passed, appends a `CollectionChange` by "Schedule" and clears `GoesLiveAt`. The document's `Version` lets only one replica write, and the other finds the collection already published. A scheduled collection therefore goes live within 1 minute of its time (L2-330 criterion 7). "More actions" offers "Cancel schedule", which clears `GoesLiveAt` and returns the collection to a draft. It is sent with the version that was opened, so it answers 409 once the job has published. The job runs only where `Collections__Enabled` is set.

### Unpublishing and deleting

"More actions" on a published collection offers "Unpublish" and "Delete collection" (L2-330 criteria 9 and 10). Any other collection offers "Delete collection" only, with "Cancel schedule" while a time is set. `CollectionRetire` asks first, and starts on the button that changes nothing. Both requests carry the version that was opened and answer 409 when it is old.

- `POST api/admin/collections/{id}/unpublish` clears `Live`, `PublishedAt` and `GoesLiveAt`. The page answers 404, carousels on Today stop using the collection and its subscribers stay on the list without emails. Its addresses stay its own, so publishing it again brings the same page back. The editor keeps what was typed and announces "Unpublished".
- `DELETE api/admin/collections/{id}?version={version}` removes the `StoredCollection`. The slugs it was ever published at stay in `Slugs` with no owner, so those links are never used again. `UnpublishedSlug`, which families never had, is let go. A hero uploaded for a collection is deleted unless another one uses it. The cover of an event stays, because it belongs to the event. The admin returns to Collections, which announces "{name} deleted".
- A delete then removes the collection's `CollectionSubscriptions`, with their `CollectionSends`, its `CollectionMembers` and its `CollectionMailings`. The hourly sweep removes any that a failure left.

### Failures and loading

A save, publish, unpublish or delete that fails, or gets no answer, leaves every value on screen with "Couldn’t save. Try again." and "Try again" (L2-330 criterion 11). While the editor loads it shows placeholders of the same layout. A failed load reads "Couldn’t load this collection" with "Try again". A collection that no longer exists reads "This collection doesn’t exist any more" with a link back to Collections (L2-330 criterion 12).

| Endpoint | Purpose |
|---|---|
| `POST api/admin/collections/{id}/publish` | Saves the draft and publishes it now or at a time |
| `POST api/admin/collections/{id}/unschedule` | Cancels a scheduled time and keeps the draft |
| `POST api/admin/collections/{id}/unpublish` | Returns a published collection to a draft |
| `DELETE api/admin/collections/{id}?version={version}` | Deletes the collection and its subscribers |

| Outcome | Result |
|---|---|
| Published or scheduled | 200 with the detail and the new `Version` |
| Something to fix before publishing, or a time out of range | 400 with the first problem and its field |
| Another admin saved first | 409 with their name and the time |
| Unpublished | 200 with the detail |
| Deleted | 204 |
| The collection was deleted before | 404 |

**Proposed design elements** — `CollectionPublish`, `publishProblems`, `PublishCheck`, `keepCollectionChanges`, `CollectionSchedule`, `PublishRequest`, `CollectionRetire`, and the `Save`, `Unschedule`, `Unpublish` and `Delete` methods of `AdminCollections`.

| Mock | States |
|---|---|
| Collection editor | [unsaved](../../../mocks/pages/admin-collection/unsaved.html) · [unpublished](../../../mocks/pages/admin-collection/unpublished.html) · [invalid](../../../mocks/pages/admin-collection/invalid.html) · [stale](../../../mocks/pages/admin-collection/stale.html) · [scheduled](../../../mocks/pages/admin-collection/scheduled.html) · [changes-scheduled](../../../mocks/pages/admin-collection/changes-scheduled.html) · [menu](../../../mocks/pages/admin-collection/menu.html) · [new](../../../mocks/pages/admin-collection/new.html) · [loading](../../../mocks/pages/admin-collection/loading.html) · [error](../../../mocks/pages/admin-collection/error.html) · [missing](../../../mocks/pages/admin-collection/missing.html) |
| Publish a collection | [default](../../../mocks/dialogs/admin-publish-collection/default.html) · [schedule](../../../mocks/dialogs/admin-publish-collection/schedule.html) · [busy](../../../mocks/dialogs/admin-publish-collection/busy.html) · [invalid](../../../mocks/dialogs/admin-publish-collection/invalid.html) · [changes](../../../mocks/dialogs/admin-publish-collection/changes.html) |
| Unpublish a collection | [default](../../../mocks/dialogs/admin-unpublish-collection/default.html) · [busy](../../../mocks/dialogs/admin-unpublish-collection/busy.html) |
| Delete a collection | [default](../../../mocks/dialogs/admin-delete-collection/default.html) · [busy](../../../mocks/dialogs/admin-delete-collection/busy.html) |
| Messages | [success](../../../mocks/notifications/admin-collection-notice/success.html) · [changes](../../../mocks/notifications/admin-collection-notice/changes.html) · [info](../../../mocks/notifications/admin-collection-notice/info.html) · [saved](../../../mocks/notifications/admin-collection-notice/saved.html) · [unpublished](../../../mocks/notifications/admin-collection-notice/unpublished.html) · [unscheduled](../../../mocks/notifications/admin-collection-notice/unscheduled.html) · [deleted](../../../mocks/notifications/admin-collection-notice/deleted.html) · [danger](../../../mocks/notifications/admin-collection-notice/danger.html) |

**Design system** — [Collection editor](../../../design-system/components/collection-editor.html) · [Dialog](../../../design-system/components/dialog.html) · [Toast](../../../design-system/components/toast.html) · [Collection row](../../../design-system/components/collection-row.html)

**Implementation references** — [AdminCarousels.cs](../../../../backend/src/Oggio.Api/Admin/AdminCarousels.cs) · [AdminDocument.cs](../../../../backend/src/Oggio.Infrastructure/AdminDocument.cs) · [carousel-confirm.ts](../../../../frontend/projects/admin/src/app/carousel-confirm.ts) · [carousel-actions.ts](../../../../frontend/projects/admin/src/app/carousel-actions.ts) · [carousel-editor-guard.ts](../../../../frontend/projects/admin/src/app/carousel-editor-guard.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-330`](../../../specs/L2.md#l2-330-save-publish-schedule-and-retire) | `L1-037` | Changes shall stay in a draft until they are published, now or at a scheduled time, and a collection shall be unpublished or deleted only after a confirmation. |

<details>
<summary>L2-330: Save, publish, schedule and retire · Partial</summary>

Mocks: [unsaved](../../../mocks/pages/admin-collection/unsaved.html), [saved but not published](../../../mocks/pages/admin-collection/unpublished.html), [missing details](../../../mocks/pages/admin-collection/invalid.html), [someone else saved](../../../mocks/pages/admin-collection/stale.html), [scheduled](../../../mocks/pages/admin-collection/scheduled.html), [changes scheduled](../../../mocks/pages/admin-collection/changes-scheduled.html), [More actions](../../../mocks/pages/admin-collection/menu.html), [publish](../../../mocks/dialogs/admin-publish-collection/default.html), [schedule](../../../mocks/dialogs/admin-publish-collection/schedule.html), [publishing](../../../mocks/dialogs/admin-publish-collection/busy.html), [a time in the past](../../../mocks/dialogs/admin-publish-collection/invalid.html), [unpublish](../../../mocks/dialogs/admin-unpublish-collection/default.html), [delete](../../../mocks/dialogs/admin-delete-collection/default.html), [messages](../../../mocks/notifications/admin-collection-notice/success.html).

**Acceptance Criteria:**
1. Given any change, when it is made, then a bar reads "Unsaved changes · the live page won’t change until you publish" on a published collection, or "Unsaved changes · it stays a draft until you publish" on any other. It offers "Discard", "Save draft" and "Publish" ("Publish changes" once it is published). Given a draft with nothing unsaved, the bar reads "Draft · it stays a draft until you publish" and offers "Publish" only. Given a published collection whose saved changes are not published yet, it reads "Unpublished changes · the live page won’t change until you publish" and offers "Publish changes" only. Given a set time, the bar reads "Scheduled · it goes live {Mon 15 Jun}, {07:00}", or "your changes go live" on a published collection, and offers "Publish" to move the time or publish now. With unsaved changes it reads "Unsaved changes · what you save goes live {Mon 15 Jun}, {07:00}".
2. Given "Save draft", when the server accepts it, then "Draft saved" is announced. A published collection keeps its live version until changes are published, and its editor reopens with the saved changes.
3. Given "Publish", when it is activated, then a dialog asks "Publish {name}?" ("Publish your changes?" once it is published). It says "The page goes live at oggio.ca/c/{slug} with {n} events." and, with subscribers, "{n} subscribers get the next update as normal." It offers "Now" or "At a date and time" in Toronto time, with "Publish now" or "Schedule", and "Cancel". The date and time start at tomorrow, 07:00, or at the time already set.
4. Given a missing name, tagline, hero or alt text, a rule with an error, a section that lacks its words or its event, or no section that shows anything, when "Publish" is activated, then nothing is published. Each field shows its error, a summary "Fix {n} things before publishing" links to each of them, opening its tab and section, and focus moves to the summary (L2-088). Each line goes as its gap is filled. An email signup alone does not count as a section that shows something. The same applies to "Save draft" while a time is set, because the latest saved draft goes live by itself.
5. Given "Publish now", when the server accepts it, then the page is live within 1 minute and "Published · oggio.ca/c/{slug}" shows with "View page".
6. Given "Schedule", when the time is less than 5 minutes ahead or more than 365 days, then "Choose a time at least 5 minutes from now." or "Choose a time within a year." shows and nothing changes. Given no date or no time, then "Choose a date." or "Choose a time." shows. Otherwise the status reads "Goes live {Mon 15 Jun}, {07:00}", or stays "Published" when only changes wait, and "Scheduled for {Mon 15 Jun}, {07:00}" is announced.
7. Given a scheduled time, when it arrives, then a server job publishes the collection within 1 minute, whether or not anyone is signed in. "More actions" offers "Cancel schedule", which returns it to a draft, or leaves the changes of a published collection unpublished, and announces "Schedule cancelled". Anything typed stays.
8. Given "Discard", when it is activated, then the editor returns to the last saved version. Given unsaved changes, when the admin leaves the page or signs out, then "Discard your changes?" asks first (L2-144 criterion 8).
9. Given "More actions", when it is opened on a published collection, then it offers "Unpublish" and "Delete collection". "Unpublish {name}?" says "Its page will say this collection isn’t available, and carousels on Today stop using it. Its {n} subscribers stay on the list but get nothing until you publish it again." Without subscribers the question leaves them out. "Unpublish" makes it a draft, drops a set time, keeps its address and announces "Unpublished". Anything typed stays.
10. Given "Delete collection", when it is opened, then "Delete {name}?" says "Its page and link stop working for good, and the link is never used again. Carousels on Today stop using it, and its {n} subscribers are removed with their addresses. This can’t be undone." On a collection that is not published, "More actions" offers "Delete collection" too, and the question says "Its details, sections and history are removed. This can’t be undone." "Delete collection" returns to Collections and announces "{name} deleted". Every address it was ever published at stays retired. One that families never had can be used again.
11. Given a save, publish, unpublish or delete fails, when the server answers with an error or not at all, then every value stays on screen and "Couldn’t save. Try again." shows with "Try again".
12. Given the editor is loading, fails to load or the collection no longer exists, when it renders, then it shows placeholders of the same layout, "Couldn’t load this collection" with "Try again", or "This collection doesn’t exist any more" with a link back to Collections.

</details>

## Diagrams

### System context

The team decides when a collection goes live. Families see only what has been published.

![System context](diagrams/c4-context.png)

### Containers

The API publishes on request. A hosted service in the same container publishes at a scheduled time.

![Containers](diagrams/c4-container.png)

### Components

The editor lists what is missing, and `PublishCheck` repeats the rules on the server. Every change is one write of the versioned document.

![Components](diagrams/c4-component.png)

### Class structure

A collection carries its draft, its live version and its scheduled time.

![Class structure](diagrams/class-structure.png)

### Behaviour — Publish now or at a time

One request saves the draft and publishes it, or sets the time.

![Behaviour — Publish now or at a time](diagrams/sequence-publish-now-or-at-a-time.png)

### Behaviour — Publish at the scheduled time

The job needs no session. Only one replica's write succeeds.

![Behaviour — Publish at the scheduled time](diagrams/sequence-publish-at-the-scheduled-time.png)

### Behaviour — Delete a collection

Deleting retires the slugs and removes every subscriber's address in one transaction.

![Behaviour — Delete a collection](diagrams/sequence-delete-a-collection.png)
