# Preview an event import

## Overview

An editor or owner reviews an [accepted event file](../upload-event-file/README.md) before changing Oggio’s catalogue. A **row** is one array entry with its original one-based position. A **plan** records what would happen to each row in the selected calendar source. Every row creates an event or updates one. No row is rejected.

The Brighton example contains 12 rows. One updates an event, one may be a duplicate and two carry notes. All 12 stay eligible when the reviewer looks only at notes.

## Description

**Build the plan.** The proposed `PreviewPlanner` reads source records and their versions from one consistent view. It reads every entry in source order and saves `ImportPlan` with a version, destination and ordered `PlannedRow` records. Checking writes no catalogue data.

`ImportFormat` supplies the recognised fields to the [Format sheet](../../../mocks/dialogs/admin-import-format/default.html) and the row reader. A missing or unreadable value becomes a note with its field name. It never removes the row. Unknown properties have no effect on comparison.

| JSON field | Expected value |
|---|---|
| `title` | Text. |
| `venue`, `organiser` | Text. |
| `start`, `end` | ISO date-time with an offset. End follows start. |
| `ageMin`, `ageMax` | Numbers. |
| `price` | Price per child. Zero means free. |
| `category` | A catalogue category. Other text is kept as written. |
| `url` | Listing link. |
| `externalId`, `area`, `image` | Optional. |

A row that lacks what families need to see it, such as a title or start time, arrives as a draft for completion, whatever destination was chosen. Only an HTTPS link is ever shown to families.

The [example file](../../../mocks/assets/imports/oggio-events-template.json) uses an explicit Brighton offset. The mock describes prices in pounds. **Production currency and local price representation** — `<TO SUPPLY>` per the [mock assumptions](../../../mocks/README.md#open-questions-and-assumptions). Preview never fetches a listing or image. It renders text even when a value resembles markup.

**Match identities.** `PreviewPlanner` indexes rows that have a title and start by trimmed case-insensitive title and start instant truncated to the UTC minute. For example, `10:00:40+01:00` and `09:00:01Z` share a minute. Venue plays no part. The existing [Verification.Key](../../../../backend/src/Oggio.Domain/Verification.cs) serves discovery and includes venue. The proposed Admin key stays separate.

`externalId` identifies an imported record. The planner compares recognised typed values independent of JSON field order. It retains the matched target and its version for [confirmation](../confirm-event-import/README.md).

| Evidence | Disposition and note |
|---|---|
| Missing or unreadable values | New draft. Note each field. |
| Same ID with changed content and one matching event | Update. Row 2 matches `print-14`. A draft change to a live event creates a private revision. |
| ID matching more than one event | New, with a note about the conflict. No existing event changes. |
| Repeat of an earlier title and minute or batch ID | New, marked as a possible duplicate of the first row. |
| Same ID with identical content, or same title and minute without a matching ID | New, marked as a possible duplicate of the catalogue event. |
| No match | New. |

**Browse the preview.** `ImportPreview` requests `GET /{runId}/preview?status=…&q=…&page=…` through `ImportsApi`. The server returns the filename, destination, plan version, whole-file counts, match count and up to ten rows in original order. The [Import table](../../../design-system/components/import-table.html) names each column with `scope="col"`. Each row carries its number, title, start, venue, status and notes. Below 992 px the card repeats each column label beside its value. The page keeps every field error reachable in the row.

All, Ready, Possible duplicates and With notes intersect with title or row number search before paging. Ready means a row without notes. A query change resets the page to one. An empty view offers “Clear filters”. The confirmation label still uses the whole plan. A file with no rows disables confirmation. “Choose a different file” calls `POST /{runId}/cancel` to discard the pending plan and returns to fresh selection.

The sample uses the same presentation with local fixture data and no confirmation command. A corrected file starts again at row 1. A [retry of remaining rows](../revisit-event-imports/README.md) retains the original numbers.

**Walkthrough** — [Whole file](../../../mocks/pages/admin-import/preview.html) · [Ready](../../../mocks/pages/admin-import/ready.html) · [Possible duplicates](../../../mocks/pages/admin-import/duplicates.html) · [With notes](../../../mocks/pages/admin-import/errors.html) · [Rows 11–12](../../../mocks/pages/admin-import/preview-next.html) · [No matches](../../../mocks/pages/admin-import/preview-empty.html) · [Sample](../../../mocks/pages/admin-import/sample.html) · [Sample page two](../../../mocks/pages/admin-import/sample-next.html) · [Live preview](../../../mocks/pages/admin-import/preview-live.html) · [Live page two](../../../mocks/pages/admin-import/live-next.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-269`](../../../specs/L2.md#l2-269-preview-every-row) | `L1-030` | Given accepted files, when preview opens, then show the filename, destination, totals and one-based original row, title, start, venue, status and notes per entry. No entry is rejected. A missing or unreadable value is noted on its row with the field name.<br><br>Given a row, when read, then recognise title, venue, organiser, start and end, ageMin, ageMax, price per child, category, url, externalId, area and image. Unrecognised values are kept as written. A row that lacks what families need to see it, such as a title or start time, arrives as a draft for completion, whatever destination was chosen.<br><br>Given more than ten rows, when filtering All, Ready, Possible duplicates or With notes, searching by title or row number, or paging ten at a time, then keep original numbering and whole-file totals. Reset to page one after filter changes. An empty result offers clearing. Choosing other files discards the preview. |
| [`L2-270`](../../../specs/L2.md#l2-270-detect-duplicates-and-updates) | `L1-030` | Given rows that share a trimmed case-insensitive title and UTC start minute, when previewed, then keep every row and mark later matches as possible duplicates, naming the first row.<br><br>Given an externalId with changed content, when it matches an imported event, then identify the change as an update before confirmation. A draft update to a live event must stage a separate revision for review. Where an ID matches more than one event, import the row as a new event and note it.<br><br>Given a title and start that already exist without a matching ID, or a repeat of an ID and its content, when previewing, then mark the row as a possible duplicate and still import it. Recheck identities at commit and require a fresh preview if the plan changed. |

## Diagrams

Oggio compares the file with its authorised source. Preview leaves external links unopened.

![System context — Preview an event import](diagrams/c4-context.png)

The API stores the complete plan so browser paging cannot alter the review totals.

![Containers — Preview an event import](diagrams/c4-container.png)

`RowValidator` supplies all field errors before `PreviewPlanner` considers duplicate keys.

![Components — Preview an event import](diagrams/c4-component.png)

Each planned row owns zero or more issues and retains its original number across filtered views.

![Class structure — Preview an event import](diagrams/class-structure.png)

Rows with errors reserve no key. The first valid match supplies the reference for subsequent duplicates.

![Validate entries and match identities — Preview an event import](diagrams/sequence-plan.png)

Searching changes the visible rows only. A replacement file discards the reviewed plan.

![Filter and page the preview — Preview an event import](diagrams/sequence-filter.png)
