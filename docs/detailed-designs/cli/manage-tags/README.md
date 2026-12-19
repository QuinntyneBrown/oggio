# Manage tags from og

**Status:** Built. `rename` and `delete` were added in [#756](https://github.com/QuinntyneBrown/oggio/issues/756). Raised in [#724](https://github.com/QuinntyneBrown/oggio/issues/724).

## Overview

Operators can list, add and remove the tags of an event, a restaurant or a film from the command line, in the local or the production database. Exported files carry tags, so a copy of the data keeps them. Tags themselves are described in [Tag and find items](../../admin/tag-and-find-items/README.md).

**tag** — free text of 1 to 60 characters that staff put on an item
**item** — one event, restaurant or film, named by `--kind` and `--item`

## Description

```text
og tags list --production
og tags list --local --kind restaurant --item pasta-corner --json
og tags add --production --kind event --item 3f9c… --tag "Date Night,18+" --dry-run
og tags add --local --kind film --item 1184918 --tag "Rainy day"
og tags remove --production --kind restaurant --item pasta-corner --tag "18+" --confirm
og tags rename --production --from "Date night" --to "Date Night" --dry-run
og tags delete --local --tag "Expensive"
```

### Decisions

- **Same conventions as `og restaurants`.** `TagCommands.Run` settles every flag before it reads configuration, opens the target with `TargetResolver.Open`, writes progress to standard error and ends with one `TransferReport` summary.
- **The same rules as Admin.** A tag passes through `TagRules.Clean` and `TagRules.Problem`. A tag that breaks a rule exits 2 with the Admin API's message, and nothing is written.
- **An item must exist.** A restaurant is found by its link or its ID in `Restaurants`, a film by its number in the stored film feed, and an event by its ID among stored listings. An unknown item exits 2.
- **Safe to repeat.** `add` leaves a tag the item already carries, and `remove` ignores one it does not. The summary counts what changed.
- **One procedure in production.** `dbo.SetItemTags` (a migration) takes the kind, the item, the tags to add and the tags to remove, writes them in one transaction and bumps the `item-tags` revision, so every replica of the API sees the change within 30 seconds. `oggio_tag_writer` has `EXECUTE` on it, and `oggio_tag_reader` has `SELECT` on `ItemTags` and on the view `dbo.TaggableFilms`, which lists film numbers and titles. So that files carry tags, `oggio_transfer_reader` can also read `ItemTags`, and `oggio_transfer_writer` and `oggio_restaurant_writer` can run the procedure. A sign-in whose grants are older exports a file without tags and says so. og checks the role before it changes anything.
- **Rename and delete everywhere (L2-401).** `rename --from --to` and `delete --tag` act on every item at once, as Manage tags does. They share `ItemTagStore`'s rules: a rename to a tag in use merges the two and keeps the style of the target, and a delete forgets the style. In production they go through `dbo.RenameItemTag` and `dbo.DeleteItemTag` (a migration), which `oggio_tag_writer` may run; each moves or removes the rows and the style and bumps the `item-tags` revision in one transaction. A moved row keeps who first added it. A tag that no item carries exits 2.
- **List reads only.** It opens the database read-only and accepts no `--dry-run` or `--confirm`.
- **Restaurant files carry `tags`.** `og restaurants export` adds `tags` to each entry. `og restaurants update` replaces a restaurant's tags when its entry has the member and leaves them when it has not, so a file from before tags never erases them.
- **Event files carry `tags` at the top.** `og events export` adds a top-level `tags` array of `{ "event": id, "tags": [...] }` for the events in the file that have any. The array is left out when no event in the file has a tag, so such a file reads as before. An og from before tags refuses a file that has the array, as it refuses any member it does not know. `og events import` adds those tags to the events and takes none off, so the same file can be imported again. A file without `tags` changes none. The Admin import (L2-265) takes another kind of file, which has no tags, and does not write events yet, so it stores none.

### Security

- Production uses the operator's Entra sign-in. Without the role og prints that the role is missing and changes nothing.
- A production change needs `--confirm`, and is refused with exit 3 before a database opens.
- Tags are staff text. og prints them as text and never runs them.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-397`](../../../specs/L2.md#l2-397-tags-from-the-command-line) | `L1-040` | Operators shall list, add and remove tags with `og tags`, with a preview, a confirmation and a writer role in production, and exports and imports shall carry tags. |
| [`L2-401`](../../../specs/L2.md#l2-401-rename-and-delete-a-tag-from-the-command-line) | `L1-040` | Operators shall rename and delete a tag everywhere with `og tags`. |

## Diagrams

### Components

og writes tags through one stored procedure in production and the same SQL locally.

![Components](diagrams/c4-component.png)

### Class structure

The command reuses the rules the Admin API uses.

![Class structure](diagrams/class-structure.png)

### Behaviour — Add tags to an item

Nothing is written until the flags, the tags, the item and the role are all good.

![Behaviour — Add tags to an item](diagrams/sequence-add-tags.png)
