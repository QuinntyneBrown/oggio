# Write and validate an event file

## Overview

Operators can write a transfer file by hand or edit an [export](../export-events/README.md). Offline validation checks whether the file represents Oggio events. A separate [preview](../preview-an-import/README.md) checks whether the destination accepts each source and how the events compare with stored listings.

## Description

`og events validate --input events.json` reads a single UTF-8 JSON document. The example uses a fictional source. Its URL passes structural validation and carries no permission to publish. The operator uses an approved source URL and actual observation times for a live transfer.

```json
{
  "schemaVersion": 1,
  "feeds": [
    {
      "Source": "https://example.org/events",
      "Format": null,
      "CheckedAt": "2026-12-14T15:00:00Z",
      "Listings": [
        {
          "Title": "Winter walks",
          "Venue": "Lake Park",
          "Start": "2026-12-19T10:00:00-05:00",
          "End": "2026-12-19T11:00:00-05:00",
          "Latitude": 43.65,
          "Longitude": -79.38,
          "Url": "https://example.org/events/walks",
          "Price": 0,
          "MinAge": 4,
          "MaxAge": 120,
          "Interests": []
        }
      ]
    }
  ]
}
```

**Version 1 field reference.** Names are case-sensitive. Every field in the example is required. Each feed block describes one source check. Separate blocks for the same URL retain the dates of separate observations.

| Field | Representation and meaning |
|---|---|
| `schemaVersion`, `feeds` | Integer `1` and array of feed blocks. An empty array is valid. |
| `Source`, `Format` | Absolute public HTTPS source URL and registry format string or `null`. The destination resolves approval independently. |
| `CheckedAt`, optional `GeneratedAt` | Actual source check and optional publisher generation instant. Each timestamp uses ISO 8601 with `Z` or an explicit numeric offset. |
| `Listings` | Array of occurrences. Each has its own start and end, even for a repeating programme. |
| `Title`, `Venue`, `Url` | Nonblank strings of at most 240 characters for title and venue, plus a public HTTPS event URL. |
| `Start`, `End` | Offset timestamps. Elapsed time in UTC exceeds zero and is at most 24 hours. |
| `Latitude`, `Longitude` | Finite numbers in [−90, 90] and [−180, 180]. |
| `Price`, `MinAge`, `MaxAge`, `Interests` | Nonnegative decimal or `null` for unknown cost, inclusive integer age bounds between 0 and 120 in ascending order, and an array of strings. |

Optional facts follow the serialized [Listing](../../../../backend/src/Oggio.Domain/Listing.cs) and [SupervisionPolicy](../../../../backend/src/Oggio.Domain/SupervisionPolicy.cs) types. Nullable fields default to `null`, flags to `false` and `Sources` to 1. The reader accepts only the listed fields and the declared members of nested records.

| Optional fields | Interpretation |
|---|---|
| `VerifiedAt`, `FirstSeen`, `PublisherUpdatedAt`, `RegisterBy` | Verification, first discovery, publisher revision and registration cutoff. Omitted verification remains unknown. Registration closes no later than the start. |
| `UnknownEnd`, `ChildRequired`, `HoursUncertain`, `DonationRequested` | Boolean facts about the schedule, attendance and cost. An estimated end still has an `End` value. |
| `Sources`, `BirthToMonths` | Source count and age limit in months. Catalogue merging recomputes independent host counts. |
| `ImagePath`, `Category`, `Audience`, `Provider`, `PublisherVenue` | Display strings. An image reference never triggers a file read or upload. To give an event a picture, use [og events images](../attach-event-images/README.md). |
| `VenueCalendarUrl`, `OrganizerUrl`, `Corroboration` | Public links and optional supporting evidence with `Page` and `PublisherTitle`. |
| `ProgrammeWindow`, `StartConflict` | Outer `Start` and `End`, or evidence `Page` and `OtherStart`. |
| `TicketQuote`, `Facility` | Positive `Minimum`, optional `Maximum` and `Extras`, or `Page`, `ConfirmedIndoor`, `Status` and optional `CheckedAt`. |
| `Supervision` | Public `Evidence` link and `Bands` array with `ThroughAge` and positive `ChildrenPerCaregiver`. |
| `DetailCheckedAt`, `AudienceUntil` | Proposed optional listing facts for [detail-page freshness](../show-imported-events/README.md#description). They preserve the last page observation and any earlier audience expiry without copying fetch state. |

**Reader.** The proposed `TransferReaderV1` uses `Utf8JsonReader` incrementally. It tracks decoded property names per open object, array indexes and expected types. Duplicate names, unknown members, trailing content, malformed values and unsupported versions fail validation. Property order has no meaning. A late header resolves staged listings before the reader accepts the file.

`ListingRules` shares the fact checks in [FeedStore.Decode](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs) and [Facts.PublicLink](../../../../backend/src/Oggio.Infrastructure/Discovery/Facts.cs). It checks nested records as well as the required fields. A single UTC clock reading bounds all source checks. Verification and detail observations cannot follow the enclosing check. The reader compares instants without consulting the workstation time zone. A stale timestamp alone is valid.

**Failure boundary.** The validator reports paths such as `$.feeds[0].Listings[0].End` with fixed reason codes. For an unknown member it reports the containing object and member ordinal. Diagnostics omit raw names from untrusted fields and all input values. A syntax error ends parsing when recovery is unsafe. Semantic failures accumulate counts through the last record. Neither case produces an importable result.

Standalone validation discards accepted items as it reads. Import stages the same validated facts by input position and seals the staging file only after end-of-input. No command dereferences a supplied URL. Edited files never execute code. A valid document returns 0, invalid content returns 2 and a file read failure returns 4.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-256`](../../../specs/L2.md#l2-256-portable-json-and-local-authoring) | `L1-029` | Given a version 1 export, when decoded as UTF-8 JSON, then the root contains `schemaVersion` equal to 1 and a `feeds` array. Each feed contains `Source`, `Format`, `CheckedAt`, optional `GeneratedAt` and `Listings` using Oggio's serialized listing facts. Timestamps use ISO 8601 with an explicit offset. Format records the source registry value or null for an unknown source. |
| [`L2-258`](../../../specs/L2.md#l2-258-validate-before-writing) | `L1-029` | Given a file, when `og events validate --input events.json` runs, then it checks the entire document offline using the same structural and listing rules as import and reports errors by JSON path without echoing input values. |

<details>
<summary>L2-256: Portable JSON and local authoring · Implemented</summary>

1. Given a version 1 export, when decoded as UTF-8 JSON, then the root contains `schemaVersion` equal to 1 and a `feeds` array. Each feed contains `Source`, `Format`, `CheckedAt`, optional `GeneratedAt` and `Listings` using Oggio's serialized listing facts. Timestamps use ISO 8601 with an explicit offset. Format records the source registry value or null for an unknown source.
2. Given an operator without database access, when following the documented minimal JSON example and field reference, then they can create or edit a file locally and validate it offline. Omitted verification data defaults to unverified.
3. Given a valid export, when imported into an empty eligible destination and exported again, then source identities, event facts, time instants and verification history match independently of ordering and whitespace.

</details>

<details>
<summary>L2-258: Validate before writing · Implemented</summary>

1. Given a file, when `og events validate --input events.json` runs, then it checks the entire document offline using the same structural and listing rules as import and reports errors by JSON path without echoing input values.
2. Given malformed JSON, duplicate property names, unsupported versions, unknown fields, missing required facts, invalid source or event HTTPS URLs, invalid offsets, future check times, verification after the check, invalid coordinates, negative prices, reversed ages or durations outside (0, 24 hours], when validated or imported, then the command rejects the entire file. Apply L2-057 and the existing snapshot validation rules.
3. Given URLs in a file, when validating or importing, then the tool never fetches them or executes file content.

</details>

## Diagrams

### System context

The file stays on the workstation throughout validation. The operator receives a result before choosing a database.

![System context — Write and validate an event file](diagrams/c4-context.png)

### Containers

Validation reads a local file and writes terminal output. It has no publisher or database dependency.

![Containers — Write and validate an event file](diagrams/c4-container.png)

### Components

The streaming reader checks JSON structure. The rule set checks typed facts and returns only safe error locations.

![Components — Write and validate an event file](diagrams/c4-component.png)

### Class structure

The validator retains paths and rule codes instead of copying failed values into its result.

![Class structure — Write and validate an event file](diagrams/class-structure.png)

### Validate a local file

The same rules check hand-authored files and exported events. Import proceeds only after a complete valid document.

![Validate a local file — Write and validate an event file](diagrams/sequence-validate.png)

### Reject an invalid document

A bad final listing invalidates earlier staged records. The error identifies the location without copying the rejected value.

![Reject an invalid document — Write and validate an event file](diagrams/sequence-reject.png)
