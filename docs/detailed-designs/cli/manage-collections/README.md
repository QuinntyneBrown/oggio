# Manage collections from og

## Overview

Collections ([issue 555](https://github.com/QuinntyneBrown/oggio/issues/555)) are themed sets of events with their own page, hero image and email updates. A collection's page leaves out events without a picture, and a collection cannot be published without a hero. `og collections` lets an operator read and update collections and give them pictures, reusing the event image commands. **Status: planned.** Nothing here is built until issue 555 supplies collections, their admin API (its slice 4), the editor's rules (slice 6) and the hero image pipeline (slice 7).

## Description

```text
og collections list    --production [--json]
og collections show    --production --collection <slug>
og collections export  --production --output collections.json
og collections update  --production --input collections.json --dry-run | --confirm [--publish | --schedule <time>]
og collections images generate --production --collection <slug> --hero --keep-in-view middle --dry-run
og collections images set      --production --collection <slug> --hero --file hero.jpg --alt "..." --confirm
og collections images generate --production --collection <slug> --events --missing-only --limit 20 --confirm
og collections images generate --production --all --missing-only --limit 10 --dry-run
```

**Reading.** `list`, `show` and `export` call the collections admin API with the operator's Admin editor or owner role. They show each collection's slug, name, status, rule or hand-picked events, event count, events left out for lack of a picture and whether it has a hero. No subscriber or address is ever read or shown (`L2-351`).

**Updating.** `update` sends what the collection editor sends, with the version it read. The API applies the editor's validation and history and answers 409 on a stale copy, which og reports without retrying. Saving makes a draft; `--publish` or `--schedule` with `--confirm` matches **Publish** and **Schedule** in Admin.

**Pictures.** `--hero` generates a picture of at least 2400 × 1000 px from the collection's name, tagline, introduction and public event facts, under the prompt rules of the event commands, and saves it with alt text and Keep in view as a draft change. `--events` finds the collection's events without a picture and runs them through [Add pictures to events](../attach-event-images/README.md), so storage, checks, provenance and costs are the same. The summary reports how many events were left out before and after.

**Open choices for issue 555.** Whether og calls the admin API over HTTP with a token or writes the collection document through procedures like the event images; and whether generated heroes may go live without an editor's review. `<TO SUPPLY>`

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-351`](../../../specs/L2.md#l2-351-collections-from-the-command-line) | `L1-038` | Given collections, when an operator runs `og collections list`, `show --collection <slug>` or `export --output collections.json`, then og shows or writes each collection's slug, name, status, how its events are chosen, its event count, how many of its events are left out for lack of a picture, and whether it has a hero. No subscriber or address ever appears. |

<details>
<summary>L2-351: Collections from the command line · Planned</summary>

1. Given collections, when an operator runs `og collections list`, `show --collection <slug>` or `export --output collections.json`, then og shows or writes each collection's slug, name, status, how its events are chosen, its event count, how many of its events are left out for lack of a picture, and whether it has a hero. No subscriber or address ever appears.
2. Given `og collections update --input collections.json`, when it runs, then it changes what the collection editor changes through the same validation, history and conflict rules (409 on a stale copy). Publishing or scheduling needs `--publish` or `--schedule <time>` together with `--confirm`.
3. Given `og collections images generate --collection <slug> --hero`, when it runs, then it generates a hero of at least 2400 × 1000 px from the collection's public text and events, with the rules of L2-348, alt text and Keep in view, and adds it to the hero library.
4. Given `--events --missing-only`, when it runs for a collection or for `--all`, then og gives the collection's events without a picture one through the event commands above, and reports how many events were left out for lack of a picture before and after.

</details>

## Diagrams

### System context

og works through the collections admin API, never around it.

![System context — Manage collections from og](diagrams/c4-context.png)

### Give a collection pictures

The hero is a draft change; member events go through the event image commands.

![Give a collection pictures — Manage collections from og](diagrams/sequence-collection-pictures.png)
