# Tag listings with interests

## Overview

An interest tag connects an event title to the same choices a household sees during setup.

## Description

`Verification.Check` reads `Catalog.Interests` and its keyword dictionary. It matches the label or a keyword without regard to case, emitting each matching label once. Rechecks also refresh tags on an unchanged feed.

The target catalog covers all 16 choices. Books includes both spellings of storytime. Swimming includes splash and Leisure Swim. Leisure Skate receives a tag only through a catalog mapping. The remaining editorial keyword choices are `<TO SUPPLY>`.

**Implementation references** — [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs) · [Verification.cs](../../../../backend/src/Oggio.Domain/Verification.cs) · [Catalog.cs](../../../../backend/src/Oggio.Domain/Catalog.cs) · [FeedStore.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/FeedStore.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-060`](../../../specs/L2.md#l2-060-interest-tagging) | `L1-012` | Given each of the 16 interests, when the catalog is loaded, then each has a keyword list, including at least: Books = storytime and story time, Swimming = swim, splash and Leisure Swim, Live music = concert, Dancing = dance. |

<details>
<summary>L2-060: Interest tagging · Partial in the spec baseline</summary>

1. Given each of the 16 interests, when the catalog is loaded, then each has a keyword list, including at least: Books = storytime and story time, Swimming = swim, splash and Leisure Swim, Live music = concert, Dancing = dance.
2. Given a title containing a keyword (case ignored), when checked, then the listing is tagged with that interest.
3. Given a Toronto "Leisure Skate" listing, when tagged, then it receives no interest unless the catalog maps one.

</details>

## Diagrams

### System context

Calendar titles acquire the same interest labels families choose during setup.

![System context — Tag listings with interests](diagrams/c4-context.png)

### Containers

The feature spans the discovery job, the HTTP API and relational storage. Feed rows retain public observations.

![Containers — Tag listings with interests](diagrams/c4-container.png)

### Components

`Verification` reads labels from `Catalog` and attaches the matched subset before storage.

![Components — Tag listings with interests](diagrams/c4-component.png)

### Class structure

The catalog provides the keyword lists that verification applies to each title.

![Class structure — Tag listings with interests](diagrams/class-structure.png)

### Behaviour — Assign tags

One title can contribute multiple distinct interest labels.

![Behaviour — Assign tags — Tag listings with interests](diagrams/sequence-assign-tags.png)
