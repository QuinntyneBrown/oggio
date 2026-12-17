# Add pictures to events

## Overview

`og events images` gives events pictures from the command line, one event at a time or in batches, in the local or the production database. A picture comes from a file, from the event's own listing on the web, or from Nano Banana (Google's Gemini image model) when the operator has set `GEMINI_API_KEY`. Each picture passes the checks of Oggio Admin's Event Images, is stored as an Admin photo, and shows in the gallery with where it came from. Nothing new reaches families except through Event Images: cards, event pages and carousels already read covers from there.

## Description

```text
og events images set      --local --event <id> --file poster.jpg --alt "Children at a winter market" [--cover]
og events images fetch    --production --missing-only --limit 50 --dry-run
og events images generate --production --event <id> --confirm [--prompt-template "A watercolour of {title}"]
og events images apply    --production --input images.json --confirm
og events images remove   --production --event <id> --image <image id> --confirm
```

**Preflight.** `CliHost` matches the longest command whose words begin the line, so `events images set` is found before `events import`. `EventImages` settles every flag before it reads configuration or opens a database (`L2-345`): exactly one target; for `fetch` and `generate` exactly one of `--event` and `--missing-only`; `--limit` from 1 to 500 and only with `--missing-only`; a batch generation needs `--limit`; a prompt template needs `{title}`; alt text has 1 to 140 characters. `apply` reads the whole manifest with `ImageManifest` and lists every problem by JSON path before any database opens (`L2-347`). A production change needs `--confirm`. Generation without `--dry-run` needs `GEMINI_API_KEY`; without it og exits 3 before reading anything (`L2-349`).

**Target.** `TargetResolver` opens the chosen database with the same rules as transfers, adding a probe of the catalogue: `AdminDocuments` and `AdminPhotos` locally, the view `dbo.ImageCatalogue` in production. An operator without the image writer role fails the probe and gets exit 3 before anything is read (`L2-351`).

**Selecting events.** `ImageStore.Events` reads the feeds in one snapshot, as an export does, and keys every listing that has not ended by `Verification.EventId`, the ID Oggio Admin uses. `ImageStore.Read` takes the catalogue and its version. An event's current pictures are those in the catalogue's edits; an event never edited has none, except the Welcome pick's original photo. `--missing-only` takes the events without a described cover, soonest first, up to `--limit` (50 for `fetch`).

**Preparing each picture.**

| Source | How og gets it | Width at least | Alt text | Shown as uploaded by |
|---|---|---:|---|---|
| `file` | Reads the file, at most 8 MiB | 1600 px | `--alt` or the manifest's `alt` | og · from a file |
| `listing` | `ListingImages` reads robots.txt, then the listing page (2 MiB), then the first of `og:image`, `twitter:image` and JSON-LD `image`, then the picture (8 MiB) | 1024 px | `og:image:alt`, or "{title}, from the organiser’s listing" | og · from {host} |
| `generated` | `NanoBanana` posts the prompt to `gemini-2.5-flash-image` with the key in `x-goog-api-key`, asking for a 16:9 picture and one sentence of alt text | 1024 px | The model's sentence, or "Illustration for {title}" | og · AI-generated with gemini-2.5-flash-image |

`PhotoEncoder` is the code Event Images uploads now use too: it accepts an upright landscape JPEG or PNG of at most 8 MiB and 24 megapixels, decodes every pixel and encodes them again, so metadata and the original bytes are gone (`L2-346`). The 1024 px floor for web pictures is the owner's "web size" choice: generating at that size costs about US$0.039 a picture, against about US$0.134 for 2K. The hash of the original bytes is kept; a picture whose hash is already on the event is reported unchanged and not added again.

`ListingImages` reads only the listing's own page and the one picture it names, over public HTTPS, with Oggio's user agent. It follows redirects itself, at most three, each to a public https address that robots.txt allows, and keeps to robots.txt on each host and to its crawl delay up to 10 seconds. Anything missing or refused is a skip with a reason, never a failure of the run (`L2-348`). The prompt for Nano Banana holds only the event's title, venue and category, and always ends with the rules: no identifiable real people, logos, brand marks, signage, readable text or watermarks, and no imitation of an organisation's artwork (`L2-349`). A dry run never calls the model; it reports the number of pictures and their estimated cost. A refused key stops generation, skips the remaining events and saves what was already made.

**Saving.** A picture becomes the cover when the event has no described cover or when `--cover` is given; earlier pictures stay in the gallery. `ImageStore.Save` adds the photos and writes the merged catalogue in one transaction, conditional on the version og read (`L2-350`). If Oggio Admin saved in between, the update finds no row, the transaction rolls back, and og reads the catalogue again and merges again, up to three times. The merge only appends pictures and moves covers, so it cannot lose an editor's change. `remove` follows Event Images' deletion: the next described picture becomes the cover, the picture goes to the catalogue's deleted list for one minute, and Oggio Admin's next save purges its bytes. The Welcome pick's only described cover cannot be removed.

**Reporting.** Each event gets one line on standard error. With `--json`, standard output holds one summary:

```json
{
  "operation": "images generate",
  "target": "production",
  "outcome": "completed",
  "counts": {
    "selected": 2, "added": 0, "removed": 0, "unchanged": 0, "planned": 2, "skipped": 0, "failed": 0,
    "estimatedCostUsd": 0.078,
    "events": [ { "event": "3f2a…", "result": "would generate", "image": null, "cover": true, "alt": null, "reason": null } ]
  },
  "elapsedMs": 412
}
```

| Exit | Meaning |
|---|---|
| `0` | Every event added, unchanged or, in a preview, planned. |
| `2` | Usage error, unknown event or invalid manifest. |
| `3` | Missing confirmation, missing or refused key, or insufficient role. |
| `4` | Storage, concurrency or cancellation failure, or unknown outcome. |
| `5` | Completed, with some events skipped or failed. |

## Security

The key is read from the environment and sent only in a request header; it is never written to a message, a file or the catalogue. Prompts carry public listing facts only, never anything about a household. Production uses the operator's Microsoft Entra identity and the role `oggio_image_writer`, a member of `oggio_transfer_reader` so it can read the feeds. Migration `20261217120000_EventImageCommands` adds the view `dbo.ImageCatalogue` (the catalogue's data and version only), `dbo.AddEventImage` (JPEG or PNG up to 8 MiB) and `dbo.SaveEventImages` (saves only over the expected version and only if the Welcome pick is unchanged). [transfer-roles.sql](../../../../infra/transfer-roles.sql) grants these and nothing else (`L2-351`). The owner applies the grants with `./infra/setup.ps1 -PermissionsOnly` after the release and adds operators to the role.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-345`](../../../specs/L2.md#l2-345-image-commands) | `L1-038` | Given no database configuration, when an operator runs `og --help` or `og events images --help`, then it lists `og events images set`, `fetch`, `generate`, `apply` and `remove` with examples, flags and exit codes. `set` adds a file to one event. `fetch` adds the picture each event's own listing publishes. `generate` makes one with Nano Banana. `apply` reads a manifest (L2-347). `remove` takes one picture off an event. |
| [`L2-346`](../../../specs/L2.md#l2-346-picture-checks-and-storage) | `L1-038` | Given a picture from any source, when og adds it, then it applies the rules of Event Images (L2-116) with the same code: a landscape, upright JPEG or PNG of at most 8 MiB and 24 megapixels, decoded and encoded again on the operator's computer so that no metadata, file name or original byte survives. A file must be at least 1600 px wide, as an upload is. A picture from a listing or from Nano Banana must be at least 1024 px wide (web size). |
| [`L2-347`](../../../specs/L2.md#l2-347-pictures-from-a-file-or-a-manifest) | `L1-038` | Given `og events images set --event <id> --file <path> --alt <text>`, when it runs, then the file becomes a picture of that event with that alt text. |
| [`L2-348`](../../../specs/L2.md#l2-348-pictures-from-the-events-listing) | `L1-038` | Given an event with a public https listing, when `fetch` runs, then og reads only that page and takes the first of `og:image`, `twitter:image` and a JSON-LD `image` (a URL, an ImageObject, a list, or inside `@graph`), resolved against the page and public https only. |
| [`L2-349`](../../../specs/L2.md#l2-349-pictures-generated-with-nano-banana) | `L1-038` | Given no `GEMINI_API_KEY`, when `generate` or a manifest with `generate` runs without `--dry-run`, then og exits 3 with "Generating needs a Nano Banana (Gemini) API key. Create one at aistudio.google.com and set GEMINI_API_KEY." before it opens a database. Every other command works without a key. |
| [`L2-350`](../../../specs/L2.md#l2-350-provenance-removal-and-concurrent-changes) | `L1-038` | Given any picture og adds, when it is saved, then the catalogue records its origin (`file`, `listing` or `generated`), a hash of its original bytes, and its source address or its model and prompt. Oggio Admin shows who added it ("og · from a file", "og · from {host}" or "og · AI-generated with {model}") where it shows an uploader. |
| [`L2-351`](../../../specs/L2.md#l2-351-production-access-for-pictures) | `L1-038` | Given production, when og adds or removes pictures, then it signs in with the operator's Microsoft Entra identity as for transfers (L2-261) and needs the role `oggio_image_writer`. Neither transfer role can preview or change pictures; og exits 3 for them. |

<details>
<summary>L2-345: Image commands · Implemented</summary>

1. Given no database configuration, when an operator runs `og --help` or `og events images --help`, then it lists `og events images set`, `fetch`, `generate`, `apply` and `remove` with examples, flags and exit codes. `set` adds a file to one event. `fetch` adds the picture each event's own listing publishes. `generate` makes one with Nano Banana. `apply` reads a manifest (L2-347). `remove` takes one picture off an event.
2. Given a command line, when it names both or neither of `--local` and `--production`, both or neither of `--event` and `--missing-only` for `fetch` or `generate`, `--limit` outside 1 to 500 or without `--missing-only`, `generate --missing-only` without `--limit`, a `--prompt-template` without `{title}` or longer than 1,000 characters, alt text outside 1 to 140 characters, a missing file, or `--dry-run` with `--confirm`, then og exits 2 before it opens a database or makes a request.
3. Given a production change without `--dry-run`, when `--confirm` is missing, then og exits 3 and changes nothing. Local changes need no confirmation, as for import (L2-257).
4. Given `--missing-only`, when og chooses events, then it takes every event that has not ended and has no described cover, soonest first, up to `--limit` (50 by default for `fetch`).
5. Given any run, when it ends, then standard error has one line for each event (added, unchanged, skipped, failed or what a preview would do, with the picture's ID, whether it is the cover, its alt text or the reason) and standard output has one sentence, or with `--json` one summary with the counts, each event's result and, for generation, the estimated cost. Exit 0 means every event was added or unchanged, 5 that some were skipped or failed, 3 a missing confirmation, key or permission, 4 a storage, concurrency or cancellation failure or an unknown outcome, and 2 a usage error, an unknown event or an invalid manifest.

</details>

<details>
<summary>L2-346: Picture checks and storage · Implemented</summary>

1. Given a picture from any source, when og adds it, then it applies the rules of Event Images (L2-116) with the same code: a landscape, upright JPEG or PNG of at most 8 MiB and 24 megapixels, decoded and encoded again on the operator's computer so that no metadata, file name or original byte survives. A file must be at least 1600 px wide, as an upload is. A picture from a listing or from Nano Banana must be at least 1024 px wide (web size).
2. Given a picture that passes, when it is saved, then it is an Admin photo served at `/api/admin/photos/{id}` and listed in the event's Event Images gallery, never a link to another site. It becomes the cover if the event has no described cover, or if `--cover` is given. Earlier pictures stay in the gallery.
3. Given a picture whose original bytes match one already on the event, when og runs again, then it reports the event unchanged and adds nothing.
4. Given `--dry-run`, when og runs, then it reads, checks and encodes each file or listing picture and reports what it would add, and writes nothing.
5. Given an event ID that no event has, when `--event` names it, then og exits 2. The ID is the one Oggio Admin and exports use.

</details>

<details>
<summary>L2-347: Pictures from a file or a manifest · Implemented</summary>

1. Given `og events images set --event <id> --file <path> --alt <text>`, when it runs, then the file becomes a picture of that event with that alt text.
2. Given `og events images apply --input images.json`, when the manifest is `{"version": 1, "images": [...]}` with 1 to 500 entries, then each entry names an `event` and exactly one of a `file` (relative to the manifest, with required `alt`) or a `source` of `listing` or `generate`, with optional `alt`, `cover` and, for `generate`, `prompt`. Each entry is handled as the matching command would handle it.
3. Given a manifest with any problem (not JSON, another version, an unknown field, a missing event or alt, both or neither of file and source, a missing file, alt over 140 characters, or a prompt without `{title}`), when it is read, then og lists each problem by JSON path, exits 2 and changes nothing.

</details>

<details>
<summary>L2-348: Pictures from the event's listing · Implemented</summary>

1. Given an event with a public https listing, when `fetch` runs, then og reads only that page and takes the first of `og:image`, `twitter:image` and a JSON-LD `image` (a URL, an ImageObject, a list, or inside `@graph`), resolved against the page and public https only.
2. Given each host, when og reads from it, then it first reads robots.txt and keeps to it and to its crawl delay (at most 10 seconds), sends Oggio's user agent, takes one page of at most 2 MiB and one picture of at most 8 MiB, follows at most three redirects and only to public https addresses that robots.txt allows, and never follows a listing to other pages.
3. Given a picture og takes, when it is saved, then its alt text is the page's `og:image:alt` or `twitter:image:alt` if it fits, or else "{title}, from the organiser’s listing". It records the picture's address, and Event Images shows "og · from {host}" as who added it.
4. Given no listing, a page or robots.txt that cannot be read, a robots.txt that forbids it, a page without a picture or a picture that is too large or not an image, when `fetch` runs, then og skips that event with the reason and carries on.

</details>

<details>
<summary>L2-349: Pictures generated with Nano Banana · Implemented</summary>

1. Given no `GEMINI_API_KEY`, when `generate` or a manifest with `generate` runs without `--dry-run`, then og exits 3 with "Generating needs a Nano Banana (Gemini) API key. Create one at aistudio.google.com and set GEMINI_API_KEY." before it opens a database. Every other command works without a key.
2. Given a key, when og generates, then it calls `gemini-2.5-flash-image` at `generativelanguage.googleapis.com` with the key only in the `x-goog-api-key` header. The key never appears in a message, a file, the catalogue or the summary.
3. Given an event, when og writes the prompt, then it uses only the event's title, venue and category, in the default template or in `--prompt-template` with `{title}`, `{venue}` and `{category}`. It always adds that the picture must show no identifiable real people, logos, brand marks, signage, readable text or watermarks, must not imitate any organisation's official artwork, must be landscape 16:9, and must come with one sentence of alt text under 140 characters.
4. Given a picture, when it is saved, then its alt text is the model's sentence if it fits, or else "Illustration for {title}". It records the model and the prompt, and Event Images shows "og · AI-generated with gemini-2.5-flash-image" as who added it.
5. Given `--dry-run`, when `generate` runs, then og never calls the model and reports how many pictures it would generate and their estimated cost at US$0.039 each.
6. Given a refused key, when the model answers, then og generates nothing more, skips the remaining events, saves what it already made and exits 3. A rate limit, a missing picture or an error fails that event only.

</details>

<details>
<summary>L2-350: Provenance, removal and concurrent changes · Implemented</summary>

1. Given any picture og adds, when it is saved, then the catalogue records its origin (`file`, `listing` or `generated`), a hash of its original bytes, and its source address or its model and prompt. Oggio Admin shows who added it ("og · from a file", "og · from {host}" or "og · AI-generated with {model}") where it shows an uploader.
2. Given `og events images remove --event <id> --image <image id>`, when it runs, then the picture leaves the gallery as a deletion in Event Images does: the next described picture becomes the cover and the stored photo is purged after the minute for undo. The cover of the Welcome pick cannot be removed while it is the only described picture; og exits 3.
3. Given Oggio Admin saves the catalogue while og runs, when og saves, then it reads the catalogue again and merges its change into the new one, up to three times, so that neither change is lost. If every attempt meets a newer catalogue, og exits 4 and changes nothing.
4. Given the photos and the catalogue, when og saves, then it writes them in one transaction. A storage failure or cancellation before the commit leaves neither. If the commit's outcome is unknown, og says to run the command again with `--dry-run`, where saved pictures show as unchanged.

</details>

<details>
<summary>L2-351: Production access for pictures · Implemented</summary>

1. Given production, when og adds or removes pictures, then it signs in with the operator's Microsoft Entra identity as for transfers (L2-261) and needs the role `oggio_image_writer`. Neither transfer role can preview or change pictures; og exits 3 for them.
2. Given the image writer, when it uses the database, then it can read the feeds as a transfer reader, read the catalogue only through the view `dbo.ImageCatalogue`, and write only through `dbo.AddEventImage` (a JPEG or PNG up to 8 MiB) and `dbo.SaveEventImages`. It cannot read or delete photos, read other Admin documents or reach households.
3. Given `dbo.SaveEventImages`, when the catalogue changed since og read it or the new catalogue moves the Welcome pick, then it saves nothing.

</details>

## Diagrams

### System context

The operator's computer talks to the organiser's page and to Gemini only for `fetch` and `generate`. Editors see the result in Event Images.

![System context — Add pictures to events](diagrams/c4-context.png)

### Containers

og writes to the selected database alone, in one transaction.

![Containers — Add pictures to events](diagrams/c4-container.png)

### Components

The encoder is shared with Oggio Admin. The store hides the difference between SQLite tables and the production view and procedures.

![Components — Add pictures to events](diagrams/c4-component.png)

### Class structure

The catalogue model moved from the API to Infrastructure so that og and Oggio Admin read and write the same document. Provenance fields are optional, so pictures uploaded in Admin keep their shape.

![Class structure — Add pictures to events](diagrams/class-structure.png)

### Add pictures in a batch

Pictures are prepared first, then merged and saved once.

![Add pictures in a batch — Add pictures to events](diagrams/sequence-add-pictures.png)

### Save in production

The image writer adds photos and saves the catalogue through procedures, under one serializable transaction.

![Save in production — Add pictures to events](diagrams/sequence-production-save.png)
