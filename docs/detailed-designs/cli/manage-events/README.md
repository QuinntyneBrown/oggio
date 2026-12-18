# Create and remove events from og

## Overview

Operators can fill and tidy the catalogue from the command line: create one event with a picture, remove one, and add events to or remove them from a collection, in the local or the production database ([issue 669](https://github.com/QuinntyneBrown/oggio/issues/669)). Before this, creating an event meant writing an import file, and a collection could be changed only by exporting the whole book, editing it and sending it back. Oggio Admin's Add event (`L2-369`) cannot be used from a script or with the operator's Entra sign-in.

## Description

```text
og events create --production --input event.json --dry-run
og events create --production --input event.json --generate-image --confirm
og events create --local --input event.json --image-file poster.jpg --alt "Children at a winter market"
og events remove --production --event 3f9c…,a41d… --dry-run
og events remove --production --event 3f9c… --confirm
og collections events add    --production --collection winter-weekends --event 3f9c…,a41d… --confirm
og collections events remove --production --collection winter-weekends --event 3f9c… --confirm
```

### Decisions

- **Created events belong to the source `https://www.oggio.ca/`.** `TransferPolicy.Sync` already approves it in both databases (`L2-261` criterion 5) and nothing ever fetches it, so refreshes never clear what is imported there. A created event is an imported listing, so `og events images`, collections and `og events export` find it without a change. Oggio Admin's own manual events live in a separate document that og does not read.
- **Create is an import of one listing.** `EventCommands.Create` stages the listing in a `StagedFile` and calls `ImportPlanner.Compare` and `TransferCommitter.Apply`, so validation, conflict handling, atomicity and the production procedure `dbo.ApplyEventImport` are those of `og events import` (`L2-257` to `L2-262`). There is no new table, procedure or migration.
- **No drafts.** An event listing has no draft state. `--dry-run` is the review step. `VerifiedAt` is set to now when the file leaves it out, because a collection offers only verified events.
- **Input is a file.** One listing in the import shape. About fifteen flags would repeat the file rules and drift from them.
- **Remove only drops imported listings.** A source rewrites its own events on every refresh, so removing one would last until then. og refuses such an event and says why. Suppressing source events needs a new record that every reader honours and is a separate issue.
- **Pictures stay.** Removing an event leaves its pictures in the catalogue, so creating it again finds them.
- **Collections change as drafts.** Membership uses the editor's rules (`CollectionEditor.Apply`) and one save over the version read, as `og collections update` does. Publishing stays a separate step.

### Create

1. The file holds the listing itself, a JSON object. og wraps it in an event file for the source `https://www.oggio.ca/` and `TransferReaderV1` checks it, so every rule of `og events validate` applies. Problems are printed by JSON path, relative to the listing, and the run exits 2 before a database is opened.
2. The event's ID is `Verification.EventId(listing)`: a hash of the normalised title, start and venue. An event that exists unchanged is reported "unchanged" and nothing is written. A different venue with the same title on the same day gives a warning on standard error.
3. `--dry-run` prints the ID and, for `--generate-image`, the prompt from `NanoBanana.Prompt` and the cost. No database write and no model call happens.
4. Otherwise `TransferCommitter.Apply` saves the listing. A picture then goes through `EventImages.Apply` with an `ImageRequest` for the new ID (`file` or `generated`), so checks, storage, provenance, the "Illustration" label and the cost report are those of `og events images`.
5. A failed picture leaves the event saved. og exits 5 and prints the `og events images set|generate --event <id>` line that finishes the job.

### Remove

1. For each ID, `EffectiveFeed.Blocks` shows where the event comes from. Only imported blocks can be removed. An ID with no event, or an event that only a source publishes, exits 2 and nothing is changed, for any of the IDs.
2. og looks for hand-picked collections that list the event and for featured sections that name it, and prints them. A featured section is left as it is: it is not shown while its event is gone.
3. `--dry-run` stops here. Otherwise og first checks every role it needs (`CollectionEditStore.May`), so that a missing role changes nothing. It removes the event from the collection drafts in one save (`CollectionCommands.DropEvents`), then removes the imported listings in one transaction (`EventRemoval.Apply`: `dbo.ApplyEventImport` in production, a guarded `UPDATE` locally). A scheduled collection is left as it is: it is not shown while the event is gone.

### Membership

`CollectionCommands.Membership` reads the book and the open events like `Update`, finds the collection by link, refuses a rule-based or scheduled collection, and builds a `CollectionEdit` from the stored draft with `EventIds` plus or minus the named IDs. `CollectionEditor.Apply` checks that every added event can be shown (published, not ended, described picture) and that the collection has at most 100 picked events. The result is saved by `CollectionEditStore.Save` over the version read, repeated up to three times if Oggio Admin saved in between. An event already in the collection, or absent, is reported "unchanged".

### Security

- Production uses the operator's Entra sign-in. Create needs `oggio_transfer_writer`, and a picture needs `oggio_image_writer` as well. Remove needs `oggio_transfer_writer` and `oggio_collection_writer`. Collection changes need `oggio_collection_writer`. No new role, view or procedure is added. See [Operator event transfers](../../../deployment.md#operator-event-transfers).
- A production write without `--confirm` exits 3. A missing role exits 3 before anything changes.
- Messages and summaries never quote the connection string or the Gemini key.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-370`](../../../specs/L2.md#l2-370-create-an-event-from-the-command-line) | `L1-038` | Create one event, with a picture from a file or generated, saved as published and safe to repeat. |
| [`L2-371`](../../../specs/L2.md#l2-371-remove-an-event-from-the-command-line) | `L1-038` | Remove an imported event and drop it from collections, refusing source events. |
| [`L2-372`](../../../specs/L2.md#l2-372-add-or-remove-events-in-a-collection-from-the-command-line) | `L1-038` | Add or remove events in a hand-picked collection with the editor's rules. |

## Diagrams

The sources are in [diagrams](diagrams/).

### System context

![System context — Create and remove events from og](diagrams/c4-context.png)

### Class structure

![Class structure — Create and remove events from og](diagrams/class-structure.png)

### Create an event

![Create an event — og events create](diagrams/sequence-create.png)

### Remove an event

![Remove an event — og events remove](diagrams/sequence-remove.png)
