# Generate a collection's hero

## Overview

Every collection needs a hero of at least 2400 × 1000 px with alt text before it can be published (`L2-327`). `og collections hero generate` makes one with Nano Banana Pro, Google's Gemini image model, from the collection's name, tagline and description, and saves it to the collection's draft in the local or the production database. The team then reviews it in Oggio Admin and publishes. Nothing reaches families until they do. Tracked in [issue 632](https://github.com/QuinntyneBrown/oggio/issues/632).

## Description

```text
og collections hero generate --production --collection winter-weekends --dry-run
og collections hero generate --production --collection winter-weekends --confirm \
  [--name "Winter weekends"] [--tagline "Warm ideas for cold days"] \
  [--description "Indoor play, skating and markets for families in January."] \
  [--keep-in-view top|middle|bottom] [--prompt-template "A watercolour of {name}: {tagline}"]
```

**Preflight.** `CliHost` matches the longest command whose words begin the line and hands `collections hero generate` to `CollectionHero`. Every flag is settled before configuration is read or a database opens: exactly one target, a collection, Keep in view, the lengths the editor allows for the name (60), tagline (100) and description (600), and a template that names `{name}`. A production change needs `--confirm`, and generation without `--dry-run` needs `GEMINI_API_KEY`; without it og exits 3 before reading anything (`L2-357`).

**Finding the collection.** `CollectionHeroStore.Read` returns the `collections` admin document, deserialised as the API's `CollectionBook`, and its version. `--collection` matches a draft slug or a published slug. A link no collection has is a usage error.

**The prompt.** `NanoBanana.HeroPrompt` fills the default template or `--prompt-template` with `{name}`, `{tagline}` and `{description}`. Each comes from its flag when given, else from the draft; the flags never change the collection. Values are collapsed to one line, double quotes become single quotes and each is cut to the editor's limit. The prompt always ends with the restrictions of the event prompt (no identifiable real people, logos, brand marks, signage, readable text or watermarks, no imitation of official artwork), asks for a 21:9 landscape that keeps its subject away from the top and bottom edges, so that every Keep in view crop holds it, and asks for one sentence of alt text.

**Generating.** `NanoBanana` posts to `gemini-3-pro-image-preview` with `aspectRatio` 21:9 and `imageSize` 2K, which answers about 3168 × 1344 px, above the hero minimum without upscaling. The event commands stay on `gemini-2.5-flash-image`, whose largest picture is under 2400 px wide. Parts the model marks as thoughts are ignored. The key travels only in `x-goog-api-key`. A dry run never calls the model and reports US$0.134, the list price of one 2K picture.

**Checking.** `HeroCrop.Encode` applies the upload's hero rules through `PhotoEncoder`: landscape JPEG or PNG, at least 2400 × 1000 px, at most 24 megapixels, decoded and encoded again. A PNG over 8 MiB is first encoded as a JPEG at quality 92 so that a large lossless answer still fits the 8 MiB limit of photos. A broken rule changes nothing and exits 4.

**Saving.** The photo is added as an Admin photo and listed under the book's `Uploads`, as an upload from the editor is, so the editor's clean-up removes it a day after nothing uses it. The draft's hero becomes the photo with the model's sentence as alt text, or "Illustration for {name}", and Keep in view (`middle` by default). The collection's version goes up by one and its history gains "generated the hero image with Nano Banana" by "og". `Generated` records the model, the prompt and the time against the photo's ID. `Live` is untouched, so the published page keeps its hero until the team publishes. A scheduled collection publishes its draft on its own, so og refuses one with exit 3 until it is unscheduled. `CollectionHeroStore.Save` adds the photo and writes the document in one transaction, only over the version og read. If Oggio Admin saved in between, og reads again and sets the hero on the newer copy, up to three times. An editor with the collection open then gets the editor's usual conflict on save (`L2-330`).

**Reporting.** With `--json`, standard output holds one summary:

```json
{
  "operation": "collections hero generate",
  "target": "production",
  "outcome": "completed",
  "counts": {
    "collection": "winter-weekends", "result": "added", "image": "9b1c…", "alt": "Children skating on a frozen pond at dusk",
    "focus": "middle", "prompt": "A wide, warm, photographic hero picture …", "estimatedCostUsd": null
  },
  "elapsedMs": 21890
}
```

| Exit | Meaning |
|---|---|
| `0` | Hero added or, in a preview, planned. |
| `2` | Usage error or unknown collection. |
| `3` | Missing confirmation, missing or refused key, insufficient role, or a scheduled collection. |
| `4` | A picture that breaks a rule, a model or storage failure, a concurrency failure, cancellation or an unknown outcome. |

## Security

The prompt holds only public collection text: no subscriber, address or household. The key is read from the environment and never written to a message, a file or the collection. Production uses the operator's Microsoft Entra identity and the role `oggio_collection_writer`, a member of `oggio_transfer_reader` so that the target check passes. Migration `20261217190000_CollectionHeroCommands` adds the view `dbo.CollectionBook` (the collections document's data and version only), `dbo.AddCollectionHero` (JPEG or PNG up to 8 MiB) and `dbo.SaveCollectionHero`, which saves only over the expected version and only if the slugs, every published version and the set of collections are unchanged, so the role cannot publish, rename an address or remove a collection. [transfer-roles.sql](../../../../infra/transfer-roles.sql) grants these and nothing else. Neither transfer role nor `oggio_image_writer` can read collections.

Publishing stays with the team: a generated hero is never live until an editor publishes the collection in Oggio Admin.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-357`](../../../specs/L2.md#l2-357-a-collections-hero-generated-with-nano-banana) | `L1-038` | Given no database configuration, when an operator runs `og --help` or `og collections hero generate --help`, then it lists `og collections hero generate` with examples, its flags and the exit codes. It generates a hero for one collection from the collection's name, tagline and description. |

<details>
<summary>L2-357: A collection's hero generated with Nano Banana · Implemented</summary>

1. Given no database configuration, when an operator runs `og --help` or `og collections hero generate --help`, then it lists `og collections hero generate` with examples, its flags and the exit codes. It generates a hero for one collection from the collection's name, tagline and description.
2. Given a command line, when it names both or neither of `--local` and `--production`, no `--collection`, `--keep-in-view` other than `top`, `middle` or `bottom`, a `--prompt-template` without `{name}` or longer than 1,000 characters, an empty `--name` or one over 60 characters, a `--tagline` over 100 characters, a `--description` over 600 characters, or `--dry-run` with `--confirm`, then og exits 2 before it opens a database or makes a request.
3. Given a production change without `--dry-run`, when `--confirm` is missing, then og exits 3 and changes nothing. Given no `GEMINI_API_KEY` and no `--dry-run`, then og exits 3 with the message of L2-349 before it opens a database.
4. Given `--collection`, when no collection has that link as its draft or published slug, then og exits 2 with "No collection has that link. Copy it from Oggio Admin › Collections." and changes nothing.
5. Given a collection, when og writes the prompt, then it uses only the collection's name, tagline and introduction, each taken from `--name`, `--tagline` and `--description` when given, or else from the draft. The flags change the prompt only, never the collection. A `--prompt-template` may use `{name}`, `{tagline}` and `{description}`. The prompt always ends with the rules of L2-349 and asks for a very wide 21:9 landscape with the subject away from the top and bottom edges, and one sentence of alt text under 140 characters.
6. Given a key, when og generates, then it calls `gemini-3-pro-image-preview` (Nano Banana Pro) at `generativelanguage.googleapis.com` for one 21:9 picture at 2K, with the key only in the `x-goog-api-key` header. The key never appears in a message, a file, the collection or the summary.
7. Given the picture, when og checks it, then it applies the hero rules of L2-327 with the same code as an upload: a landscape JPEG or PNG of at least 2400 × 1000 px and at most 24 megapixels, decoded and encoded again so that no metadata survives. A picture over 8 MiB is first encoded as a JPEG. A picture that breaks a rule, a refused key, a rate limit or a missing picture changes nothing: og says why and exits 4, or 3 for a refused key.
8. Given a picture that passes, when og saves it, then it becomes an Admin photo and the hero of the collection's draft, with the model's sentence as alt text if it fits, or else "Illustration for {name}", and `--keep-in-view` (`middle` by default) as the edge to keep. The collection's version goes up by one and its history gains "generated the hero image with Nano Banana" by "og". The collection records the model and the prompt for the photo. The hero joins the hero library, and the published page keeps its hero until the team publishes. Given a collection scheduled to go live, og exits 3 with "This collection is scheduled to go live. Unschedule it in Oggio Admin first, so that the new hero is reviewed before families see it." and changes nothing.
9. Given `--dry-run`, when the command runs, then og finds the collection, never calls the model, writes nothing and reports the prompt and the estimated cost of US$0.134.
10. Given Oggio Admin saves collections while og runs, when og saves, then it reads them again and sets the hero on the newer copy, up to three times, so that the editor's change is kept. If every attempt meets a newer copy, og exits 4 and changes nothing. An editor who still has the collection open gets the conflict of any other save (L2-330).
11. Given production, when og generates a hero, then it signs in with the operator's Microsoft Entra identity and needs the role `oggio_collection_writer`. It reads collections only through the view `dbo.CollectionBook` and writes only through `dbo.AddCollectionHero` (a JPEG or PNG up to 8 MiB) and `dbo.SaveCollectionHero`, which saves only over the version og read and only if no slug, published version or collection was added, changed or removed. Neither transfer role nor the image writer can do this; og exits 3 for them.
12. Given any run, when it ends, then standard error has one line for the collection (what was added or would be generated, the photo's ID, Keep in view and the alt text) and standard output has one sentence, or with `--json` one summary with the collection, the result, the photo's ID, the alt text, Keep in view, the prompt and, for a preview, the estimated cost. Exit 0 means the hero was added or, in a preview, planned.

</details>

## Diagrams

### System context

The operator's computer talks to Gemini for the picture and to the selected database. Editors publish.

![System context — Generate a collection's hero](diagrams/c4-context.png)

### Containers

og writes the photo and the collections document in one transaction. The API serves the draft hero to the editor and, after publishing, to families.

![Containers — Generate a collection's hero](diagrams/c4-container.png)

### Components

The model client and the encoder are shared with the event commands and the editor's upload. The store hides the difference between SQLite tables and the production view and procedures.

![Components — Generate a collection's hero](diagrams/c4-component.png)

### Class structure

og reads and writes the same `CollectionBook` as Oggio Admin. `Generated` is new and optional, so collections saved by the editor keep their shape.

![Class structure — Generate a collection's hero](diagrams/class-structure.png)

### Generate a hero

Flags, confirmation and the key are checked first; the model is called once; the save retries over a newer copy.

![Generate a hero — Generate a collection's hero](diagrams/sequence-generate-hero.png)

### Save in production

The collection writer adds the photo and saves the document through procedures, under one serializable transaction.

![Save in production — Generate a collection's hero](diagrams/sequence-production-save.png)
