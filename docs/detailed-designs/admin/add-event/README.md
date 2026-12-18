# Add an event

## Overview

[Issue 666](https://github.com/QuinntyneBrown/oggio/issues/666) implements [L2-369](../../../specs/L2.md#l2-369-add-an-event-manually) under L1-025. Editors and owners start from [Events](../../../mocks/pages/admin-add-event/default.html) or resume a private draft.

## Description

The guarded Angular editor uses a client-generated UUID for the lifetime of a draft, including retries. It draws a local preview, offers matches from the catalogue and recognises a listing link by exact URL. No request goes to a supplied address. The server resolves a Canadian place to coordinates and a time zone. Weekly occurrences keep their local time through changes of offset. Reject nonexistent times, backward ranges and recurrences beyond a year.

Under /api/admin/manual-events, list draft summaries and editor choices, read or PUT a draft by UUID, attach an upload or selected generation and explicitly publish. Require the Admin session and write header. AdminDocuments stores private fields and server-owned image metadata. A draft photo is served only to admins. Accept only IDs already attached to that draft. Reuse PhotoUpload, GeneratedImages and the existing public illustration label. Save alt text and cover choices separately from origin and model. A failed operation leaves the form and earlier pictures intact.

Publish validates required values, links, gallery and detail limits. One database save writes the operator snapshot, event details, catalogue edits and publication receipt. Keep imported blocks intact and use the standard title, time and venue identity. Refuse an exact collision. Replaying the same UUID returns the original public path. Recurrences share stored bytes so deletion must check other galleries. Invalidate the local event indexes after commit. Freshness rules for recommendations still apply. Other replicas see changed revisions on their normal polling cycle.

## Requirements

| L2-369 | Verification |
|---|---|
| 1–2 | Anonymous refusal, keyboard entry, optional prefill, duplicate link and preview |
| 3–4 | Mixed pictures, failed upload, private draft round trip and alt validation |
| 5 | Repeated publication, weekly occurrences, family link, new form |

## Diagrams

![c4-context](diagrams/c4-context.png) · [Source](diagrams/c4-context.puml)

![c4-container](diagrams/c4-container.png) · [Source](diagrams/c4-container.puml)

![c4-component](diagrams/c4-component.png) · [Source](diagrams/c4-component.puml)

![class-structure](diagrams/class-structure.png) · [Source](diagrams/class-structure.puml)

![sequence-draft](diagrams/sequence-draft.png) · [Source](diagrams/sequence-draft.puml)

![sequence-publish](diagrams/sequence-publish.png) · [Source](diagrams/sequence-publish.puml)
