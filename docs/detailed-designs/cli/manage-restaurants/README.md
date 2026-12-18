# Read and change restaurants from og

## Overview

Operators can list and show the restaurants of the local or the production database from the command line ([issue 675](https://github.com/QuinntyneBrown/oggio/issues/675), part of [issue 670](https://github.com/QuinntyneBrown/oggio/issues/670)). This covers `og restaurants list` and `show`, and `publish`, `unpublish`, `close` and `remove`, `create` from a JSON file, and `export` and `update`. `images set` and `images remove` add and remove photos. Generated photos follow.

## Description

```text
og restaurants publish --production --restaurant pasta-corner --dry-run
og restaurants close --local --restaurant pasta-corner
og restaurants remove --production --restaurant pasta-corner --confirm
og restaurants list --production
og restaurants list --local --area Centretown --cuisine Italian --status published --json
og restaurants show --production --restaurant pasta-corner
```

### Decisions

- **Same conventions as `og collections`.** `RestaurantCommands.Run` settles every flag before it reads configuration, opens the target with `TargetResolver.Open`, writes progress to standard error and ends with one `TransferReport` summary (a sentence, or one JSON object with `--json`).
- **List and show read only.** They open the database read-only and accept no `--dry-run` or `--confirm`.
- **One restaurant at a time changes.** `publish`, `unpublish`, `close` and `remove` follow `og events remove`: `--dry-run` says what would change, a production change needs `--confirm` (exit 3 otherwise, before a database opens) and a local change is made at once. Publishing checks the same details as the admin API, so an incomplete restaurant exits 2 with the list.
- **Two procedures in production.** `dbo.SetRestaurantStatus` and `dbo.RemoveRestaurant` (a migration) are the only writes. The first also refuses to publish an incomplete restaurant, so a hand-run call cannot make an empty one public. `oggio_restaurant_writer` has `EXECUTE` on them and inherits the reader. og checks `HAS_PERMS_BY_NAME` before it changes anything, as `og collections` does. Locally the same SQL runs inside one transaction, and photos and links go first because SQLite does not follow cascades.
- **Plain SQL over `DbConnection`.** The restaurants are three small tables, so the command reads `Restaurants`, `RestaurantPhotos` and `RestaurantSlugs` directly with a prefix for SQL Server (`dbo.`) and filters in memory, as the public API does. It never reads photo bytes.
- **Old links work.** `show` looks the link up in `RestaurantSlugs` when no restaurant uses it now ([L2-376](../../../specs/L2.md#l2-376-visibility-links-and-removal-of-restaurants) criterion 2).
- **A role of its own.** `oggio_restaurant_reader` has `SELECT` on the three tables and joins `oggio_transfer_reader` so the target check passes. It reaches no household, collection or event table.

- **Create takes a file.** The file is a `RestaurantDetails` object, read with unknown fields refused, so a typo is never ignored. `RestaurantRules.Problems` and `Missing` are the admin API's own rules. The link is the file's `slug` or comes from the name; unlike the admin API og never adds a number, because running the command again must not create a second restaurant. `dbo.CreateRestaurant` inserts the draft and its link in one transaction and refuses a link that `RestaurantSlugs` has ever held. `--publish` then calls `dbo.SetRestaurantStatus`.

- **Export and update use the version in the file.** An export holds each restaurant's `UpdatedTicks` as its `version`. `update` refuses the whole run when any version, ID or link no longer matches, so a stale copy is never saved over newer work, and nothing is partly saved. `dbo.UpdateRestaurant` changes a row only `WHERE UpdatedTicks = @Expected`, so a change that lands while og runs is caught too, and og saves every change in one transaction. Links and status are not edited by a file.

- **Photos reuse the upload rules.** `images set` passes the file through `PhotoEncoder.Encode` at the upload width, as the admin upload does, so the checks are the same and the metadata is dropped. `dbo.AddRestaurantPhoto` stores the bytes in `AdminPhotos` and the photo in `RestaurantPhotos` in one transaction, makes the first photo the cover, and refuses an empty alt text or a type other than JPEG or PNG. `dbo.RemoveRestaurantPhoto` passes the cover on and leaves the bytes in the catalogue. Both stamp the restaurant, so an export taken earlier is stale. The command does not yet recognise a photo that was already added, so running `set` twice adds it twice; that and `images generate` are open ([L2-382](../../../specs/L2.md#l2-382-restaurant-photos-from-the-command-line) criteria 7 and 8).

### Security

- Production uses the operator's Entra sign-in. Without the role og prints that the role is missing and changes nothing.
- Messages never quote the connection string. An unexpected failure prints one fixed line and no stack trace.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-378`](../../../specs/L2.md#l2-378-list-and-show-restaurants-from-the-command-line) | `L1-039` | List restaurants with filters and show one by its link, locally or in production, without changing anything. |
| [`L2-379`](../../../specs/L2.md#l2-379-change-a-restaurants-status-or-remove-it-from-the-command-line) | `L1-039` | Publish, unpublish, close or remove one restaurant, with a preview, a confirmation and the writer role in production. |
| [`L2-380`](../../../specs/L2.md#l2-380-create-a-restaurant-from-the-command-line) | `L1-039` | Create one restaurant from a JSON file, as a draft or published, safe to repeat. |
| [`L2-381`](../../../specs/L2.md#l2-381-export-and-update-restaurants-from-the-command-line) | `L1-039` | Export every restaurant to JSON and save an edited copy, refusing one that is out of date. |
| [`L2-382`](../../../specs/L2.md#l2-382-restaurant-photos-from-the-command-line) | `L1-039` | Add a photo from a file, list photos and remove one, with the checks of every other photo. Generating photos is open. |
