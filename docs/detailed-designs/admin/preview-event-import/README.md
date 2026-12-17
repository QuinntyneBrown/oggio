# Preview an event import

## Overview

An editor or owner reviews a [checked event file](../upload-event-file/README.md) before changing Oggio’s catalogue. A **row** is one array entry with its original one-based position. A **plan** records what would happen to each row in the selected calendar source. A **ready row** creates an event or updates an existing one.

The Brighton example contains 12 rows. Eight create events, one updates an event, one duplicates an earlier row and two need corrections. All nine ready rows remain eligible when the reviewer looks only at errors.

## Description

**Build the plan.** The proposed `AdminImportsController` sends `POST /{runId}/check` under `/api/admin/jobs/imports` to `UploadHandler`. After file checks, `PreviewPlanner` reads authorised source records and their versions from one consistent view. It validates every entry in source order and saves `ImportPlan` with a version, source, destination and ordered `PlannedRow` records. Checking writes no catalogue data.

`ImportFormat` supplies the same rules to the [Format sheet](../../../mocks/dialogs/admin-import-format/default.html) and `RowValidator`. The validator rejects a non-object as a single bad row. For an object it collects all independent failures as field, reason and correction. Unknown properties have no effect on validation or comparison.

| JSON field | Type and check |
|---|---|
| `title` | Required nonblank string, at most 120 characters. |
| `venue`, `organiser` | Required nonblank strings. |
| `start`, `end` | Required ISO date-time strings with offsets. Compare instants. End follows start. |
| `ageMin`, `ageMax` | Required JSON numbers. Minimum lies in 0–18 inclusive. Maximum lies between the minimum and 99 inclusive. |
| `price` | Required nonnegative JSON number per child. Zero means free. The string `"free"` fails. |
| `category` | Required catalogue string. The mock lists Nature, Animals, Arts & crafts, Books, Museums, Music, Theatre, Film, Sport, Swimming and Festivals. |
| `url` | Required absolute HTTPS listing URL. |
| `externalId`, `area` | Optional nonblank strings when present. |
| `image` | Optional absolute HTTPS URL. |

The [example file](../../../mocks/assets/imports/oggio-events-template.json) uses an explicit Brighton offset. The mock describes prices in pounds. **Production currency and local price representation** — `<TO SUPPLY>` per the [mock assumptions](../../../mocks/README.md#open-questions-and-assumptions). Preview never fetches a listing or image. It renders text even when a value resembles markup.

**Match identities.** `PreviewPlanner` indexes valid rows by trimmed case-insensitive title and start instant truncated to the UTC minute. For example, `10:00:40+01:00` and `09:00:01Z` share a minute. Venue plays no part. The existing [Verification.Key](../../../../backend/src/Oggio.Domain/Verification.cs) serves discovery and includes venue. The proposed Admin key stays separate.

Each lookup includes the authorised source. `externalId` identifies a record only inside that source. The planner compares recognised typed values independent of JSON field order. It retains the matched target and its version for [confirmation](../confirm-event-import/README.md).

| Evidence | Disposition and note |
|---|---|
| Invalid fields or non-object | Rejected with corrections. Reserve neither ID nor minute key. |
| Ambiguous targets or ID and minute identifying different records | Rejected with the identity conflict. No target changes. |
| Repeat of an earlier valid title and minute or batch ID | Duplicate. Point to the first valid row. Row 5 repeats row 1 in the walkthrough. |
| Same-source ID with identical content | Duplicate. Name the catalogue match. |
| Same-source ID with changed content and a single consistent target | Update. Row 2 matches `print-14`. A draft change to a live event creates a private revision. |
| Same-source title and minute without a matching ID | Duplicate. Keep the catalogue reference. |
| No match | New. An ID found only in another source gives no authority over that event. |

**Browse the preview.** `ImportPreview` requests `GET /{runId}/preview?status=…&q=…&page=…` through `ImportsApi`. The server returns the filename, destination, plan version, whole-file counts, match count and up to ten rows in original order. The [Import table](../../../design-system/components/import-table.html) names each column with `scope="col"`. Each row carries its number, title, start, venue, status and notes. Below 992 px the card repeats each column label beside its value. The page keeps every field error reachable in the row.

All, Ready, Duplicates and Errors intersect with title or row number search before paging. Ready includes New and Update. A query change resets the page to one. An empty view offers “Clear filters”. The confirmation label still uses the whole plan. Zero ready rows disables confirmation. “Choose a different file” calls `POST /{runId}/cancel` to discard the pending plan and returns to fresh selection.

The sample uses the same presentation with local fixture data and no confirmation command. A corrected file starts again at row 1. A [retry of remaining rows](../revisit-event-imports/README.md) retains the original numbers.

**Walkthrough** — [Whole file](../../../mocks/pages/admin-import/preview.html) · [Ready](../../../mocks/pages/admin-import/ready.html) · [Duplicates](../../../mocks/pages/admin-import/duplicates.html) · [Errors](../../../mocks/pages/admin-import/errors.html) · [Rows 11–12](../../../mocks/pages/admin-import/preview-next.html) · [No matches](../../../mocks/pages/admin-import/preview-empty.html) · [None ready](../../../mocks/pages/admin-import/none-ready.html) · [Sample](../../../mocks/pages/admin-import/sample.html) · [Sample page two](../../../mocks/pages/admin-import/sample-next.html) · [Live preview](../../../mocks/pages/admin-import/preview-live.html) · [Live page two](../../../mocks/pages/admin-import/live-next.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-269`](../../../specs/L2.md#l2-269-preview-and-validate-every-row) | `L1-030` | Given parsed entries, when preview opens, then show the filename, destination, totals and one-based original row, title, start, venue, status and notes per entry. A non-object or invalid entry is rejected with every failing field and a correction. Other rows remain reviewable.<br><br>Given a row, when validated, then require nonblank title (up to 120 characters), venue and organiser, ISO date-times with offsets for start and end (end later), numeric ageMin from 0–18 and ageMax from ageMin–99, nonnegative numeric price per child, catalogue category and HTTPS listing url. Optional externalId and area are nonblank strings when present and optional image is HTTPS.<br><br>Given more than ten rows, when filtering All, Ready, Duplicates or Errors, searching by title or row number, or paging ten at a time, then keep original numbering and whole-file totals. Reset to page one after filter changes. An empty result offers clearing. Choosing another file discards the preview. |
| [`L2-270`](../../../specs/L2.md#l2-270-detect-duplicates-and-updates) | `L1-030` | Given valid rows, when a trimmed case-insensitive title and UTC start minute repeat in the file, then keep the first valid row and skip subsequent matches, naming the original row. Invalid rows never reserve a key.<br><br>Given an externalId with changed content, when it matches an authorised event in the same source, then identify the change as an update before confirmation. A draft update to a live event must stage a separate revision for review. Skip repeated IDs in the batch. Reject conflicting identities or ambiguous targets. Never update another source by ID.<br><br>Given a title and start already in the same source without a matching ID, or an identical replay of an ID and its content, when previewing, then show a skipped catalogue duplicate. Recheck identities at commit and require a fresh preview if the plan changed. |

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
