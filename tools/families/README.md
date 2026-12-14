# Search one calendar for many families

`households.tsv` contains 100 fictional Mississauga families. No household data is required. A different TSV with the same header can use other supported cities or postal areas, family sizes, constraints and interests.

Run from the repository root with the same local SQLite database for each command.

```sh
./ingest
./ingest --families tools/families/households.tsv > .oggio/shortlist.json
./ingest --families tools/families/households.tsv --days 14 --all > .oggio/eligible.json
```

Only the first command contacts calendar publishers. It checks the approved sources that are due. Searches read one merged calendar, use one clock for the entire batch and leave saved households alone. The command requires the local Development environment and SQLite. Keep downloaded reports private and follow the [calendar source terms](../../docs/sources.md).

## Input

Use one row per family, UTF-8 text, tabs between columns and no embedded tabs or newlines. Keep the header in the supplied order. A malformed row stops the batch with its line number.

| Field | Meaning |
| --- | --- |
| id | Unique identifier with up to 64 letters, digits, underscores, dots or hyphens. Start with an ASCII letter or digit. |
| home | Supported city or Canadian postal code. Postal codes resolve locally to an approximate area. |
| family, goal | Notes for the reader. The search does not use or return these fields. |
| adults | Positive number of accompanying adults. Check the organizer's supervision requirements. |
| ages | Comma-separated whole years, one per child from 0 through 17. Confirm any limits expressed in months. |
| mode, minutes | `walk` or `drive` and a one-way estimated travel limit of 1–240 minutes. Estimates use straight-line distance with a detour allowance. |
| days | `*` or comma-separated weekday abbreviations such as `Thu,Sat`. |
| earliest, latest | Inclusive local start times in 24-hour HH:mm format. These do not limit finish time. |
| admission | `free` requires a confirmed zero fee. `prefer-free` gives free events priority within the same interest. `any` allows unknown prices. |
| interests | Ordered comma-separated topics in the [catalog](../../backend/src/Oggio.Infrastructure/catalog.json) under Interests or SearchKeywords. |

## Results

The default horizon covers today through local day 13. Use `--days` to choose 1–30 calendar days. The current day requires a scheduled confirmation. Travel time, every child's age and the start window must fit. Only matching interests qualify. A family's first matching interest takes precedence, followed by its free preference and the regular ranking score.

The JSON includes each ID, local date range, time zone, eligible session count and up to three different activity titles. Use `--all` to include every qualifying occurrence in rank order. A family with no options still has a row. Times include the local UTC offset. Unknown prices and unlisted end times are null. The listing link is the place to check remaining space, exact age rules, weather and admission before leaving. A calendar recheck does not reserve seats or confirm ticket inventory.
