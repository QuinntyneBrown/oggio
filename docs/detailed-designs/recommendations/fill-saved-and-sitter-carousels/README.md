# Fill the saved-event and sitter carousels

## Overview

Two rows of Today read what a household has done, not only what it answered. "Because you saved Meet the lambs" lists today's events like the household's most recent saved event. "Just the two of you", with the note "Because you booked a sitter last Friday", lists evening events for two adults after a recent sitter booking. Both are personal carousels (L2-141) with new signals, `SomethingYouSaved` and `ANightOut`.

[Save event](../../../mocks/pages/today/default.html) is separate from adding a one-off plan or visiting the publisher. It requires a real pick with an occurrence ID. The optional [Sitter date](../../../mocks/pages/plans/default.html) field on Plans records a date the household used a sitter. Oggio never books anyone. Suggestions may use these inputs only for this household. Omit a personal row when evidence is absent. The weekend row is independent.

## Description

### Write and erase

The browser sends exactly one of `{"listingId":"…"}` and `{"date":"2026-06-05"}` to `POST /api/household/records`. A single route keeps the kind and content out of access logs. The handler derives identity from the cookie, requires completed setup and checks an unexpired catalogue occurrence or an ISO date from today back through day 59 at home. Reject unknown, duplicate or mixed fields. Missing household returns 401, invalid data 400 and unavailable listing 404. On a conflict or network error the user can retry. A successful write or duplicate returns 204 with no content. During a request keep focus and prevent double entry. The save acknowledgement lasts on the current pick only. Clear a date only after success. Show the validation error by the input. No browser storage, GET list or change to setup, plan state or ranking.

The existing versioned household JSON contains newest-first arrays `Saved` and `SitterBookings` with empty defaults. Use `TodayPlan.EventIdOf` for the occurrence and UTC for both timestamps. Equal IDs or dates keep their original timestamps. Beyond each cap discard the earliest write. `Household.ActiveBookings(today)` excludes day 60 immediately, including on export. The four-hour housekeeping sweep removes expired dates with a version guard even when the household never returns. A single delete of the family row erases both arrays along with answers and plans. Export joins by ID to retrieve public facts. Account deletion and restored-backup replay use the same row boundary. No new table, grants or tokens are needed.

### Selection

**Records.** `SavedEvent` holds the household, the listing key and the time saved. `SitterBooking` holds the household, a local date and the time it was recorded. A household holds at most 50 saved events (a 51st replaces the oldest) and 20 sitter bookings (removed 60 days after their date). Neither holds text of the event, a sitter's name, a price or a child. Both belong to the household, so an anonymous household and a household attached to an account hold them the same way, and signing in or out never moves one (L2-247 criterion 3).

**SomethingYouSaved.** `SavedEvents.Pick` takes the saved events newest first and tries at most 5. A saved event is usable when its listing is still in the catalogue, has not ended and carries at least one interest tag (L2-060). The first usable save with 3 or more qualifying events that share an interest tag, other than the saved event itself, is used. The carousel is titled "Because you saved {saved}" with the saved event's own title, is standard size, has no note and orders its events by `RankedOuting.Score` (L2-244).

**ANightOut.** `SitterDates.Latest` returns the most recent booking dated in the 14 days before today. The household must have a partner and at least one child. The note reads "Because you booked a sitter {when}": "yesterday" for one day ago, "last Friday" for two to fourteen days ago. The events start at 17:00 or later today and have an age range that starts at 16 or more. They pass the exclusion rules of L2-044 except the two about children, because the children are not going (L2-044 criterion 7). A booking dated today or later does not start the row; that is an open question because it is when the row would help most (L2-245 criterion 3).

Both rows are left out with no message when fewer than 3 events qualify. `CarouselTemplate` gains `{saved}` and `{when}`, replaced only with the values above. The admin editor requires `{saved}` in the title of the first signal and `{when}` in the note of the second, and previews both with `CarouselPreviewFamily`, which gains a made-up saved event and a made-up sitter date.

**Privacy.** Only `SavedEvents` and `SitterDates` read the records, only for the household of the cookie. No API returns a list of them. The response carries the filled title and note, never the record. A booking date shows when the children are with someone else, so it is treated like the household's plans: not in logs, traces, telemetry or Admin (L2-142 criteria 6 and 7, L2-094); `LoggingTests` gains a case with a saved event and a sitter booking. Both are in the export as `saved` and `sitterBookings` (L2-212), are deleted with the household (L2-071) and with the account (L2-218), and are in the PRIVACY.md statements (L2-223).

**Delivery.** The household inputs use the existing ghost button, date picker and labelled field. The date picker imports only the shared control styles. No token or schema change. The two personal signals remain pending along with export and account lifecycle checks.

**Implementation references** — [RecordChoiceHandler](../../../../backend/src/Oggio.Application/Households/RecordChoice/RecordChoiceHandler.cs) · [TodayPick](../../../../frontend/projects/today/src/lib/today-pick/today-pick.ts) · [SitterDate](../../../../frontend/projects/commitments/src/lib/sitter-date/sitter-date.ts) · [Household.cs](../../../../backend/src/Oggio.Domain/Household.cs) · [InterestMatcher.cs](../../../../backend/src/Oggio.Domain/InterestMatcher.cs) · [RankedOuting.cs](../../../../backend/src/Oggio.Domain/RankedOuting.cs) · [LoggingTests.cs](../../../../backend/tests/Oggio.Tests/LoggingTests.cs)

**Acceptance tests** — [Write, retention and erasure](../../../../backend/tests/Oggio.Tests/HouseholdRecordsTests.cs) · [Browser states](../../../../frontend/e2e/specs/household-records.spec.ts) · [Local API journey](../../../../frontend/e2e/live/household.spec.ts)

**Mocks** — [Saving](../../../mocks/pages/today/saving.html) · [Saved](../../../mocks/pages/today/saved.html) · [Retry](../../../mocks/pages/today/save-failed.html) · [Invalid date](../../../mocks/pages/plans/sitter-invalid.html) · [Recording](../../../mocks/pages/plans/sitter-recording.html) · [Recorded](../../../mocks/pages/plans/sitter-recorded.html) · [Retry date](../../../mocks/pages/plans/sitter-failed.html) · [Today](../../../mocks/pages/today/default.html) · [nothing saved or booked](../../../mocks/pages/today/no-saved.html) · [See all: saved](../../../mocks/pages/today-carousel/saved.html) · [See all: the two of you](../../../mocks/pages/today-carousel/two-of-you.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-244`](../../../specs/L2.md#l2-244-saved-event-carousel) | ``L1-027`` | Where a household has saved an event, one personal carousel shall list today's events like the most recent usable save, titled with it. |
| [`L2-245`](../../../specs/L2.md#l2-245-sitter-carousel) | ``L1-027`` | Where a household with a partner and a child booked a sitter in the last 14 days, one carousel of evening events for adults shall be offered, with a note that says why. |
| [`L2-247`](../../../specs/L2.md#l2-247-saved-events-and-sitter-dates) | ``L1-027`, `L1-015`, `L1-021`` | Saved events and sitter dates shall belong to the household, be read only by carousel code, be exported and be erased with the household; creation requires a deliberate action on Today or Plans. |

<details>
<summary>L2-244: Saved-event carousel · Gap in the spec baseline</summary>

1. Given the signal "Something you saved" with the title "Because you saved {saved}", when Today is built for a household with a saved event (L2-247), then one carousel is made, titled with that event's own title ("Because you saved Family jazz hour"), standard size, with no note, and the cards of L2-137.
2. Given several saved events, when the carousel is made, then the household's saved events are taken from the most recently saved, at most 5 of them are tried, and the first with at least 3 qualifying similar events is used. Only one carousel is made, so a household that saves many things never gets a row for each.
3. Given a saved event, when "similar" is decided, then an event is similar when it shares at least one interest tag with the saved event (L2-060). The saved event itself is never in its own carousel. A saved event with no interest tag is never used.
4. Given a saved event that has already ended, or whose listing is no longer in the catalogue, when the carousel is made, then it is not used.
5. Given the similar events, when they are filtered, then each passes every exclusion rule of L2-044 for the household and today, neither of today's picks is in the carousel (L2-140), and the order is the ranking score, highest first (L2-141 criterion 5). It may repeat an event that is in another carousel (L2-140 criterion 6).
6. Given a title longer than the carousel's one line, when it renders, then it is cut with an ellipsis and the region's accessible name and the "All {n}" link carry the full title.
7. Given the household has no saved event, or none qualifies, or fewer than 3 events are similar, when Today is built, then the carousel is left out with no message and no placeholder (L2-140 criterion 2). Today's mock for a household with nothing saved is [here](../../../mocks/pages/today/default.html).
8. Given "All {n}" or "See all {n}", when activated, then `/today/carousels/{slug}` shows the carousel as L2-138 says, with the filled title as its heading, and is private to the household (L2-142 criterion 8).
9. Given the admin application, when an editor adds the carousel, then they choose the signal "Something you saved" in a personal carousel, the title must contain `{saved}`, and the preview shows the sample family with a made-up saved event. Admin never shows any household's saved events (L2-142 criterion 6).
10. Given anonymous and signed-in households, when Today is built, then both get the carousel from their own saved events, because a saved event belongs to the household (L2-247 criterion 3).

</details>

<details>
<summary>L2-245: Sitter carousel · Gap in the spec baseline</summary>

1. Given the signal "A night out" with the title "Just the two of you" and the note "Because you booked a sitter {when}", when Today is built for a household with a partner, at least one child and a sitter booking (L2-247) dated in the last 14 days before today, then one carousel is made, standard size.
2. Given the note, when `{when}` is filled from the household's most recent booking in that window, then it reads "yesterday" for one day ago and "last {Weekday}" ("last Friday") for 2 to 14 days ago. It never gives a time, a sitter or a price, because none is stored.
3. Given the household has no partner, or no child, or no booking in the window, when Today is built, then the carousel is left out. A booking dated today or later does not start it (the design draws only a past booking; see the assumptions).
4. Given the carousel's events, when they are chosen, then each starts at 17:00 or later today, is for adults (its age range starts at 16 or more), and passes every exclusion rule of L2-044 for the household and today except the two about children (a child outside the age range, a child required), because the children are not going. Travel, today's plans and weekly plans still apply, and neither pick is repeated.
5. Given the cards, when they render, then they are the cards of L2-137, ordered by the ranking score (L2-045), highest first, and a household's own children are never named in the title or note.
6. Given fewer than 3 qualifying events, when Today is built, then the carousel is left out (L2-140 criterion 2).
7. Given "All {n}", when activated, then `/today/carousels/{slug}` opens as L2-138 says, its heading is "Just the two of you" and its note is the filled note, and the page is private to the household.
8. Given the response and anything logged, when a sitter booking made the carousel appear, then the response holds only the filled note, never the booking or its date, and no log, trace or telemetry holds the note, the date or that a booking exists (L2-142 criteria 7 and 8). The booking's date shows when the household's children are with someone else; it is as private as the household's plans.
9. Given the admin application, when an editor adds the carousel, then they choose the signal "A night out" in a personal carousel, the note must contain `{when}`, and the preview shows the sample family with a made-up booking. Admin never shows any household's bookings.
10. Given anonymous and signed-in households, when Today is built, then both get the carousel from their own bookings (L2-247 criterion 3).

</details>

<details>
<summary>L2-247: Saved events and sitter dates · Gap in the spec baseline</summary>

1. Given a saved event, when it is stored, then it holds the household, the listing ID and the time it was saved, and nothing of the listing's text: the title, venue and time are read from the catalogue when the carousel is built (L2-244). A household holds at most 50; a 51st replaces the oldest.
2. Given a sitter booking, when it is stored, then it holds the household and a local date (and the time it was recorded) and nothing else: no sitter's name, no contact, no price, no child. A household holds at most 20, and a booking is removed 60 days after its date.
3. Given a household that is anonymous (L1-015) or attached to an account (L1-028), when it holds either record, then the record belongs to the household and is read the same way. Saving and booking never need an account, and signing in, signing out or attaching an account never moves, copies or loses one.
4. Given the two records, when they are read, then only the server's carousel code reads them, only for the household of the cookie, and no API returns a list of them to the browser. The export (L2-212) is the one place they are listed. Admin, logs, traces and telemetry never hold them (L2-142 criteria 6 and 7, L2-094).
5. Given the household's export, when it is built, then `saved` and `sitterBookings` hold them (L2-212 criterion 4), and both are empty lists for a household that has none.
6. Given "Delete everything" (L2-071), or "Delete account" (L2-218), when it succeeds, then every saved event and sitter booking of the household is gone in the same transaction. A restored backup runs the deletion again (L2-218 criterion 7).
7. Given a real pick on Today, when a family chooses "Save event", then it shows "Saving…" and "Event saved" or "Couldn’t save this event." and "Retry save". A listing visit or adding a plan never saves an event. In Plans, "Sitter date" accepts today or one of the preceding 59 household-local dates. "Record date" shows "Recording…", clears the field on "Date recorded." and keeps it for "Try again" on failure. Only an explicit action sends `POST /api/household/records` with exactly one `listingId` or `date`. A duplicate succeeds without changing the original time. Without qualifying data, omit the corresponding personal row (L2-244 or L2-245) without a placeholder. L2-246 is independent.
8. Given the PRIVACY.md statements (L2-223), when they are written for these records, then they say that Oggio keeps the events a family saved and the dates it recorded a sitter, uses them only to suggest events on Today, includes them in "Download my data" and erases them with the household. (Assumption.)

</details>

## Diagrams

### System context

A family can record a date or save a pick and sees its own rows. The team sees only the templates.

![System context — Fill the saved-event and sitter carousels](diagrams/c4-context.png)

### Containers

The records stay between the API and the database.

![Containers — Fill the saved-event and sitter carousels](diagrams/c4-container.png)

### Components

The write handler stores only validated fields. The carousel helpers use records from the current household.

![Components — Fill the saved-event and sitter carousels](diagrams/c4-component.png)

### Class structure

A household owns both arrays. Two selection helpers will use them to fill the rows.

![Class structure — Fill the saved-event and sitter carousels](diagrams/class-structure.png)

### Behaviour — Record or erase a choice

A repeated write keeps the original timestamp and a stale version cannot recreate an erased family.

![Write a choice and delete a household](diagrams/sequence-record-a-choice.png)

### Behaviour — Fill the saved-event and sitter rows

Each row is made for the household and holds no record.

![Behaviour — Fill the saved-event and sitter rows — Fill the saved-event and sitter carousels](diagrams/sequence-fill-the-saved-and-sitter-rows.png)
