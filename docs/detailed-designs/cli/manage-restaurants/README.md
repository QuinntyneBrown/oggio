# Read restaurants from og

## Overview

Operators can list and show the restaurants of the local or the production database from the command line ([issue 675](https://github.com/QuinntyneBrown/oggio/issues/675), part of [issue 670](https://github.com/QuinntyneBrown/oggio/issues/670)). This is the read side of `og restaurants`. Create, update, export, status changes, removal and pictures follow in their own slices.

## Description

```text
og restaurants list --production
og restaurants list --local --area Centretown --cuisine Italian --status published --json
og restaurants show --production --restaurant pasta-corner
```

### Decisions

- **Same conventions as `og collections`.** `RestaurantCommands.Run` settles every flag before it reads configuration, opens the target with `TargetResolver.Open`, writes progress to standard error and ends with one `TransferReport` summary (a sentence, or one JSON object with `--json`).
- **Reads only.** The command opens the database read-only. Nothing in it can change a restaurant, so `--dry-run` and `--confirm` are not accepted.
- **Plain SQL over `DbConnection`.** The restaurants are three small tables, so the command reads `Restaurants`, `RestaurantPhotos` and `RestaurantSlugs` directly with a prefix for SQL Server (`dbo.`) and filters in memory, as the public API does. It never reads photo bytes.
- **Old links work.** `show` looks the link up in `RestaurantSlugs` when no restaurant uses it now ([L2-376](../../../specs/L2.md#l2-376-visibility-links-and-removal-of-restaurants) criterion 2).
- **A role of its own.** `oggio_restaurant_reader` has `SELECT` on the three tables and joins `oggio_transfer_reader` so the target check passes. It reaches no household, collection or event table.

### Security

- Production uses the operator's Entra sign-in. Without the role og prints that the role is missing and changes nothing.
- Messages never quote the connection string. An unexpected failure prints one fixed line and no stack trace.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-378`](../../../specs/L2.md#l2-378-list-and-show-restaurants-from-the-command-line) | `L1-039` | List restaurants with filters and show one by its link, locally or in production, without changing anything. |
