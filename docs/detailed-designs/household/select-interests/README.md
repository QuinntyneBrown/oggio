# Select interests

## Overview

An interest is a shared catalog label that links a person to activities. A household can select several interests for each partner or child.

## Description

The catalog supplies 16 labels in source order. `PersonFields` shows all 16 chips at once, with “n picked” or “Pick any” as a polite count, for the partner and for each child. Nothing is hidden behind “More…”.

`Onboarding.SaveGroup` accepts a current label or a retired label already saved for that person. A retired selection appears as another pressed chip until removed. A sibling cannot acquire it. Failure keeps the current selection for retry. Continue accepts an empty list. Discovery and setup use the same catalog version.

| Mock | States |
|---|---|
| Setup · Partner | [default](../../../mocks/pages/setup-partner/default.html) · [empty](../../../mocks/pages/setup-partner/empty.html) · [invalid](../../../mocks/pages/setup-partner/invalid.html) · [loading](../../../mocks/pages/setup-partner/loading.html) · [error](../../../mocks/pages/setup-partner/error.html) · [submitting](../../../mocks/pages/setup-partner/submitting.html) |
| Setup · Children | [default](../../../mocks/pages/setup-children/default.html) · [empty](../../../mocks/pages/setup-children/empty.html) · [limit](../../../mocks/pages/setup-children/limit.html) · [invalid](../../../mocks/pages/setup-children/invalid.html) · [loading](../../../mocks/pages/setup-children/loading.html) · [error](../../../mocks/pages/setup-children/error.html) · [submitting](../../../mocks/pages/setup-children/submitting.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [chip.ts](../../../../frontend/projects/components/src/lib/chip/chip.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [EditGroupHandler.cs](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Catalog.cs](../../../../backend/src/Oggio.Domain/Catalog.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-015`](../../../specs/L2.md#l2-015-interests) | `L1-003` | Given a person's fields, when they render, then all 16 interests show as toggle chips with `aria-pressed`, wrapping across the width of the block, under the label "What {name} enjoys" ("What they enjoy" until a name is typed). A pressed chip has a check before its name. There is no "More…" control. |

<details>
<summary>L2-015: Interests · Partial in the spec baseline</summary>

The interest catalog is exactly: Animals, Nature walks, Painting, Dancing, Live music, Swimming, Dinosaurs, Lego, Football, Cooking, Cycling, Theatre, Science, Books, Markets, Films.

1. Given a person's fields, when they render, then all 16 interests show as toggle chips with `aria-pressed`, wrapping across the width of the block, under the label "What {name} enjoys" ("What they enjoy" until a name is typed). A pressed chip has a check before its name. There is no "More…" control.
2. Given interests are picked, when the chips change, then the text beside the label reads "{n} picked", and "Pick any" when none is picked. It is announced politely.
3. Given no chip is pressed, when "Continue" is activated, then the group saves with an empty list. Interests are optional, which reverses the earlier rule that each person needs one (see the Decisions appendix).
4. Given a value not in the catalog, when submitted, then the API returns 400 "Choose an option."
5. Given a saved interest that is no longer in the catalog, when the fields render, then it shows as one more pressed chip so the family can remove it.

</details>

## Diagrams

### System context

A visitor chooses interests from a shared vocabulary that also drives discovery.

![System context — Select interests](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — Select interests](diagrams/c4-container.png)

### Components

`Wizard` keeps the full selection while `Chip` reflects one visible option at a time.

![Components — Select interests](diagrams/c4-component.png)

### Class structure

The selected values form a set independent of the visible chip count.

![Class structure — Select interests](diagrams/class-structure.png)

### Behaviour — Toggle and submit interests

The displayed subset never drops a previously selected value.

![Behaviour — Toggle and submit interests — Select interests](diagrams/sequence-toggle-and-submit-interests.png)
