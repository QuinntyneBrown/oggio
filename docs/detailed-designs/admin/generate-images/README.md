# Generate images

## Overview

Wherever Oggio Admin takes an image upload, an editor or owner can describe a picture instead and have Nano Banana, Google's Gemini image model, make it. That is in two places: an event's Images tab and the Hero image sheet of a collection.

A **prompt** is the admin's description of the picture. An **option** is one picture the model made for it. A **draft** is an option the server keeps until the admin uses it. A **change** makes one option again from its own picture and a short instruction. A **generated picture** is a draft that an event or a collection now uses. Families see it labelled "Illustration".

The model is called only by Oggio's server. The API key never reaches a browser.

## Description

### The panel

`GenerateImage` (`generate-image.ts`) is one panel for both places. Its host gives it the kind (`event` or `hero`), a drafted prompt, the label of the main button, and a function that uses the picked option. The panel holds the prompt, up to two options, which one is picked and the instruction.

| State | What shows |
|---|---|
| Idle, no options | The prompt and "Generate". "Generate" is disabled while the prompt is empty. |
| Generating | The prompt is read-only. Two tiles pulse. "Generating two options… {n}s". |
| Options | One or two tiles, one picked. "Change something" with "Apply", the main button and "New options". |
| Changing | Only the picked tile pulses. "Changing option {n}… {n}s". The buttons are disabled. |
| Using | The main button shows that it is working. |
| Declined | "Nano Banana wouldn’t make this one" with what to try. Options already shown stay. |
| Failed | One line saying why: a limit, expired options or "Couldn’t generate an image. Try again." |

One request runs at a time. A counter of seconds runs while the model works. It sits outside the live region, so a screen reader hears "Generating two options…" once and not each second. When options arrive, focus moves to the first one. After a refusal with no options, focus moves to the prompt. With reduced motion, the tiles do not pulse.

The panel shows only where the session says `imageGeneration` is true. Without a key on the server, no "Generate" action renders and uploads work as before.

### An event

`Images` (`images.html`) offers the panel from four places: "Generate" in the heading, the tile at the end of the gallery, "Generate one" in an empty gallery and "No photo? Generate one" in the upload dialog. The prompt is drafted from the event's title and venue. Event pictures are 4:3.

"Add to event" posts the draft's ID to `POST /api/admin/events/{eventId}/images/generated`. The picture joins the gallery, the dialog closes and the picture is selected so that its alt text can be checked. Its alt text is the sentence the model wrote when that fits 1 to 140 characters. With alt text and no cover yet, it becomes the cover.

The gallery marks the picture "Generated". Its details say who generated it and when, that families see it labelled "Illustration", and the prompt.

### A hero

`HeroSheet` (`hero-sheet.ts`) has "Generate one" beside "Upload an image". It swaps the library for the panel at 21:9, under the title "Generate a hero image", with "Image library" to go back. The prompt is drafted from the collection's name.

"Use as hero" posts the draft's ID to `POST /api/admin/collections/heroes/generated`. The sheet returns to the library with the new picture first, chosen and marked "Generated". "Use this image" then sets it as the hero of the draft, as for any library image.

### On the server

`GeneratedImages` (`GeneratedImages.cs`) owns the model calls and the drafts. `NanoBanana` (`NanoBanana.cs`) is the client that `og` already used.

| Kind | Model | Shape | Checked as |
|---|---|---|---|
| `event` | `gemini-2.5-flash-image` | 4:3, 1184 × 864 | An upload at web size (`PhotoEncoder`, at least 1024 px wide) |
| `hero` | `gemini-3-pro-image-preview` | 21:9 at 2K, 3168 × 1344 | A hero upload (`HeroCrop`, at least 2400 × 1000) |

`Generate` validates the kind and the prompt, counts the request against the admin's limits, then sends two requests to the model at once. To the admin's prompt it adds the fixed rules: no identifiable people, logos, readable text or imitation of official artwork, the shape, and a request for one sentence of alt text. Each picture is decoded and encoded again exactly as an upload is, so no original byte or metadata is kept. One picture is enough to answer.

`Change` sends the draft's stored picture and the instruction to the same model. The new draft replaces the old one, and the old photo is removed.

Drafts live in the `image-drafts` admin document, with each draft's photo in `AdminPhotos` under the same ID. The document also holds when each admin asked for pictures. Both live in the database because the API runs on up to two replicas. A write that meets a newer version of the document is read again and retried, up to three times.

| Rule | Value |
|---|---|
| Requests a minute, each admin | 3 |
| Requests a day, each admin | 40 |
| A draft is kept for | 1 hour, then removed with its photo at the next request |
| The model has | 90 seconds |
| A draft's photo is readable by | The admin who made it |

Using a draft moves no bytes. `Take` removes the draft from the document without saving. The event's catalogue, or the collection book, then saves in the same database write, so the photo is never both a draft and in use, or neither. The event records the origin `generated`, the model, the prompt and a hash of the model's bytes, as `og` does. The collection book records the model and the prompt for the photo.

| Failure | Answer |
|---|---|
| No key | 503, "Image generation isn’t set up." |
| A rule broken in the request | 400 with the rule |
| A limit reached | 429 with `Retry-After`. No model is called. |
| The model sent no picture | 422, "Nano Banana wouldn’t make this one." |
| The key refused, a model limit, an error, no connection, over 90 seconds | 503, "Couldn’t generate an image. Try again." The cause is logged. |
| The draft is gone, another admin's or of the other kind | 409, "These options have expired. Generate again." |

The key is read from `Images:Gemini:ApiKey`. It travels only in the `x-goog-api-key` header, on an HTTP client that calls no other host. No message, log line, response or stored document holds it. In production it is a Key Vault reference, and `infra/setup.ps1` refuses it in plain text.

### For families

The public data of an event page marks a generated photo with `illustration: true`, and a collection page marks its hero the same way. Nothing else about how the picture was made is public. A generated event cover that is used as a hero is recorded as generated when the collection is saved, so it keeps its label.

`og-illustration-label` is a small chip reading "Illustration". `og-photo-gallery` puts it at the top left of the photo that shows, and `og-collection-hero` at the top left of the hero, in line with the page's content and clear of the name. It is text, so it is read once after the alt text.

Cards, link previews and emails carry no label.

**Implementation references** — [generate-image.ts](../../../../frontend/projects/admin/src/app/generate-image.ts) · [images.html](../../../../frontend/projects/admin/src/app/images.html) · [hero-sheet.ts](../../../../frontend/projects/admin/src/app/hero-sheet.ts) · [admin-api.ts](../../../../frontend/projects/admin/src/app/admin-api.ts) · [GeneratedImages.cs](../../../../backend/src/Oggio.Api/Admin/GeneratedImages.cs) · [AdminGeneratedImagesController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminGeneratedImagesController.cs) · [NanoBanana.cs](../../../../backend/src/Oggio.Infrastructure/Images/NanoBanana.cs) · [AdminCollections.cs](../../../../backend/src/Oggio.Api/Admin/AdminCollections.cs) · [illustration-label.ts](../../../../frontend/projects/components/src/lib/illustration-label/illustration-label.ts)

**Acceptance tests** — [admin-generate.spec.ts](../../../../frontend/e2e/specs/admin-generate.spec.ts) · [illustration-label.spec.ts](../../../../frontend/e2e/specs/illustration-label.spec.ts) · [AdminGeneratedImagesTests.cs](../../../../backend/tests/Oggio.Tests/AdminGeneratedImagesTests.cs) · [EventDetailTests.cs](../../../../backend/tests/Oggio.Tests/EventDetailTests.cs) · [CollectionPageTests.cs](../../../../backend/tests/Oggio.Tests/CollectionPageTests.cs)

**Design** — [Generate images with Nano Banana](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=riET3UdptJYR2XMk9PiSst) on the Oggio Admin canvas · [Event page, generated photo](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=hjMiCnCNjtb65w7mUpSbUm) · [Collection page, generated hero](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=kXArY2FH6KsZtjgKa5oEGb)

**Mocks** — [Drafted prompt](../../../mocks/dialogs/admin-generate-image/default.html) · [Working](../../../mocks/dialogs/admin-generate-image/busy.html) · [Two options](../../../mocks/dialogs/admin-generate-image/results.html) · [Declined](../../../mocks/dialogs/admin-generate-image/invalid.html) · [A generated photo](../../../mocks/pages/admin-event-images/generated.html) · [Generate a hero](../../../mocks/dialogs/admin-collection-hero/generate.html) · [Event page](../../../mocks/pages/event/illustration.html) · [Collection page](../../../mocks/pages/collection/illustration.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-363`](../../../specs/L2.md#l2-363-generate-an-image) | `L1-025` | Wherever Admin offers an image upload it shall offer "Generate": a prompt drafted for the admin, two options, a pick, a change by a short instruction, new options, and a clear message when the model declines or a request fails. |
| [`L2-364`](../../../specs/L2.md#l2-364-generated-images-for-an-event) | `L1-025` | Event Images shall offer generation from the heading, the gallery, the empty gallery and the upload dialog, add the picked option as any upload, and show that it was generated and with which prompt. |
| [`L2-365`](../../../specs/L2.md#l2-365-a-generated-hero-for-a-collection) | `L1-037` | The Hero image sheet shall offer "Generate one", keep the picked option as a hero upload that passes the hero rules, and mark generated heroes in the library. |
| [`L2-366`](../../../specs/L2.md#l2-366-image-generation-on-the-server) | `L1-025`, `L1-021` | The server shall hold the key, call the model, add the fixed rules to every prompt, keep each picture as a draft of its maker, limit each admin, and never reveal the key. |
| [`L2-367`](../../../specs/L2.md#l2-367-generated-pictures-are-labelled-for-families) | `L1-034`, `L1-037` | A generated photo on an event's page and a generated hero on a collection's page shall carry the label "Illustration". Nothing else about how it was made shall be public. |
| [`L2-088`](../../../specs/L2.md#l2-088-forms-and-announcements) | `L1-020` | Controls shall have names and results shall be announced. |

## Diagrams

### System context

Oggio's server is the only part that talks to Google. The admin and families never do.

![System context — Generate images](diagrams/c4-context.png)

### Containers

The key stays in the API. Drafts and their photos are in the database, so both replicas see them.

![Containers — Generate images](diagrams/c4-container.png)

### Components

`GenerateImage` is shared by Event Images and the Hero image sheet. `GeneratedImages` is the only caller of `NanoBanana` in the API.

![Components — Generate images](diagrams/c4-component.png)

### Class structure

A draft carries what the event or the collection will record: the model, the prompt and the hash.

![Class structure — Generate images](diagrams/class-structure.png)

### Behaviour — Generate two options

The request is counted before any model is called. Each picture is checked and encoded again before it is offered.

![Behaviour — Generate two options](diagrams/sequence-generate-two-options.png)

### Behaviour — Change one option

Only the picked option is made again. The other stays as it was.

![Behaviour — Change one option](diagrams/sequence-change-one-option.png)

### Behaviour — Use an option

The draft leaves the book in the same write that gives the photo to the event or the collection.

![Behaviour — Use an option](diagrams/sequence-use-an-option.png)

### Behaviour — Label a generated picture for families

Only the fact that the picture is an illustration leaves the server.

![Behaviour — Label a generated picture](diagrams/sequence-label-a-generated-picture.png)
