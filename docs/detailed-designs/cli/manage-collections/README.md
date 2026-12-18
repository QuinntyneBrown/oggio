# Manage collections from og

## Overview

Collections ([issue 555](https://github.com/QuinntyneBrown/oggio/issues/555)) are themed sets of events with their own page, hero image and email updates. A collection's page leaves out events without a picture, and a collection cannot be published without a hero. `og collections` lets an operator read, export and update collections, publish or schedule them, set a hero from a file and fill in the pictures of a collection's events, in the local or the production database. Generating a hero is covered in [Generate a collection's hero](../generate-collection-hero/README.md) (`L2-357`). Tracked in [issue 563](https://github.com/QuinntyneBrown/oggio/issues/563).

## Description

```text
og collections list    --production [--json]
og collections show    --production --collection winter-weekends
og collections export  --production --output collections.json
og collections update  --production --input collections.json --dry-run
og collections update  --production --input collections.json --confirm [--publish | --schedule 2027-01-09T07:00]
og collections hero set --production --collection winter-weekends --file hero.jpg --alt "Children skating at dusk" --confirm
og collections images generate --production --collection winter-weekends --events --missing-only --limit 20 --dry-run
og collections images fetch    --production --all --events --missing-only --confirm
```

### Decisions

- **Through the database, not the Admin API.** Oggio Admin signs editors in with Google and a cookie, which a command line cannot hold. `og` already writes the collections document through procedures for the hero (`L2-357`), so every collection command does the same, under `oggio_collection_writer` and the operator's Microsoft Entra identity (`L2-362`).
- **One set of editor rules.** The rules that `AdminCollections.Save` applies (field lengths, links, rules, hand-picked events, sections, the publish check, schedule times and history lines) move from `Oggio.Api` to `Oggio.Application.Collections.CollectionEditor`. Oggio Admin and `og` both call it, so a change that the editor refuses is refused by `og` with the same message (`L2-359` criterion 2). The Admin endpoints and their tests do not change.
- **One way to count events.** `og` builds the same `CollectionEvents` that Oggio Admin uses, over database readers for feeds (`TransferReader`), described pictures (`dbo.ImageCatalogue`) and scores (`dbo.CollectionScores`), so the counts of `list` match the editor's (`L2-358` criterion 6).
- **Generated pictures stay drafts.** `update` never publishes unless `--publish` or `--schedule` is given with `--confirm`, and `hero set` and `hero generate` refuse a scheduled collection. A picture that nobody has looked at cannot reach families without a person choosing to publish.

### Read and export

`CollectionCommands.List`, `Show` and `Export` read the book once through `CollectionHeroStore.Read` and the open events once through `CollectionEvents.Read`. For each collection they work out `Shown` (events families could see now) and `NoPicture` (events that match but have no described picture). For hand-picked events `NoPicture` counts picked events that are open but have no described picture, which the editor hides without counting. The status is `draft`, `scheduled {time}`, `published` or `published, changes waiting` (the editor's `Unpublished` flag).

The export is written by `OutputFile`, which never replaces a file. Its shape is the editor's `CollectionDetails` plus the collection's `id`, so a file can be edited and sent back:

```json
{
  "version": 1,
  "collections": [{
    "id": "8f0c…", "version": 7, "name": "Winter weekends", "tagline": "Warm ideas for cold days",
    "intro": "Indoor play, skating and markets for families in January.", "slug": "winter-weekends",
    "hero": { "photoId": "2b1e…", "alt": "Children skating at dusk", "focus": "middle" },
    "events": { "mode": "rule", "rule": "activity is skating and date this month", "eventIds": [] },
    "sections": [{ "kind": "carousel", "title": "This weekend", "source": "self", "limit": 12 }],
    "status": "published", "goesLiveAt": null, "shown": 14, "noPicture": 3, "hasHero": true
  }]
}
```

Subscribers, email choices, mailings and history are never read into the export (`L2-358` criterion 5).

### Update

`CollectionUpdateFile.Read` checks the file before anything opens: JSON, version 1, known fields only, 1 to 100 collections, each with an `id` and `version`, no ID twice. Each problem is reported by JSON path, as the image manifest does.

`CollectionCommands.Update` reads the book and the open events, then for each entry:

1. finds the collection by `id` (unknown: exit 2);
2. compares `version` with the stored one; an older copy stops the run with the last history line's actor and time, as the editor's 409 does (exit 2);
3. calls `CollectionEditor.Apply` with the stored collection, the entry as `CollectionDetails`, the open events, the actor `og` and the clock. It returns the new `StoredCollection`, or throws `CollectionFieldException` with the editor's field and message;
4. with `--publish` or `--schedule`, calls `CollectionEditor.Publish` or `Schedule`, which run the publish check and add "published it" or "scheduled it for {time}".

A hero must be a photo already in the hero library: the current hero, a key of `Uploads`, or a described cover of an event. Email choices are carried over unchanged. Every change is made on one copy of the book and saved in one write by `CollectionEditStore.Save`, only over the document version that was read. If Oggio Admin saved in between, og reads again and repeats every step on the newer copy, up to three times (`L2-359` criterion 8). A dry run stops before the save and reports what would change.

### Pictures

`og collections hero set` encodes the file with `HeroCrop.Encode`, the rules of an upload, and saves it as `CollectionHero` saves a generated one, with "set the hero image from a file" and no `Generated` record.

`og collections images fetch|generate --events --missing-only` selects collections (one by `--collection`, or `--all` published and scheduled, with `--include-drafts` for drafts), works out each one's events without a described picture, removes duplicates and passes them, soonest first, to `EventImages.Apply` as explicit event requests. Storage, checks, provenance, the Nano Banana key, `--limit` and costs are those of `og events images` (`L2-345` to `L2-350`). Afterwards og counts `NoPicture` again and reports it beside the count before; a dry run counts what would remain if every planned picture were added.

### Membership

`og collections events add|remove --collection <link> --event <id>[,<id>…]` changes which events a hand-picked collection lists without an export file. It builds the edit from the stored draft and applies it with `CollectionEditor.Apply`, saved over the version read, as `update` does. Rule-based and scheduled collections are refused. See [Create and remove events from og](../manage-events/README.md#membership) and `L2-372`.

### Security

- Production uses the operator's Entra sign-in and `oggio_collection_writer`, which reads `dbo.CollectionBook`, `dbo.ImageCatalogue` and `dbo.CollectionScores` and feeds as a transfer reader, and writes only through `dbo.AddCollectionHero` and `dbo.SaveCollectionEdits`.
- `dbo.SaveCollectionEdits` saves only over the version og read and refuses a document that adds or removes a collection or gives a released link to another collection. It cannot touch `CollectionSubscriptions`, `CollectionSends`, `CollectionMailings` or other Admin documents.
- `images --events` writes event pictures through `dbo.AddEventImage` and `dbo.SaveEventImages`, so it also needs `oggio_image_writer`.
- Messages and summaries never quote a subscriber, an address, the connection string or the Gemini key.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-352`](../../../specs/L2.md#l2-352-collections-from-the-command-line) | `L1-038` | Collections from the command line. |
| [`L2-358`](../../../specs/L2.md#l2-358-read-and-export-collections) | `L1-038` | `list`, `show` and `export` show each collection's link, status, event counts and hero, never a subscriber. |
| [`L2-359`](../../../specs/L2.md#l2-359-update-publish-and-schedule-collections) | `L1-038` | `update` applies the editor's rules and history, refuses a stale copy, and publishes or schedules only with `--confirm`. |
| [`L2-361`](../../../specs/L2.md#l2-361-pictures-for-a-collection) | `L1-038` | `hero set` uploads a hero; `images --events` fills in member events' pictures through the event commands. |
| [`L2-362`](../../../specs/L2.md#l2-362-production-access-for-collection-commands) | `L1-038` | Production access through one role, three views and two procedures. |

## Diagrams

The sources are in [diagrams](diagrams/).

### System context

og works on the selected database with the operator's identity. Families see changes only after a publish.

![System context — Manage collections from og](diagrams/c4-context.png)

### Class structure

The editor's rules live in one place that Oggio Admin and og share.

![Class structure — Manage collections from og](diagrams/class-structure.png)

### Update and publish

The file is checked first, then each collection goes through the editor's rules on one copy of the book, saved once.

![Update and publish — Manage collections from og](diagrams/sequence-update.png)

### Give a collection pictures

Member events go through the event image commands; the counts before and after come from the same code as the editor.

![Give a collection pictures — Manage collections from og](diagrams/sequence-collection-pictures.png)
