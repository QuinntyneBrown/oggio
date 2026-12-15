# Select interests

## Overview

An interest is a shared catalog label that links a person to activities. A household can select several interests for each partner or child.

## Description

The proposed catalog replaces the existing 17 entries with the 15 specified labels in source order. `Wizard` shows nine `Chip` controls and expands the last six on demand or when a restored selection falls in that group.

`Onboarding.Save` validates every entry against `Catalog.Interests`. A draft retains pressed states on failure. Retired labels require a new choice on edit. Discovery and setup use the same catalog version.

| Mock | States |
|---|---|
| Setup · Partner’s interests | [default](../../../mocks/pages/setup-partner-interests/default.html) · [more](../../../mocks/pages/setup-partner-interests/more.html) · [loading](../../../mocks/pages/setup-partner-interests/loading.html) · [error](../../../mocks/pages/setup-partner-interests/error.html) · [invalid](../../../mocks/pages/setup-partner-interests/invalid.html) · [submitting](../../../mocks/pages/setup-partner-interests/submitting.html) |
| Setup · Child’s interests | [default](../../../mocks/pages/setup-child-interests/default.html) · [loading](../../../mocks/pages/setup-child-interests/loading.html) · [error](../../../mocks/pages/setup-child-interests/error.html) · [invalid](../../../mocks/pages/setup-child-interests/invalid.html) · [submitting](../../../mocks/pages/setup-child-interests/submitting.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [chip.ts](../../../../frontend/projects/components/src/lib/chip/chip.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Catalog.cs](../../../../backend/src/Oggio.Domain/Catalog.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-015`](../../../specs/L2.md#l2-015-interests) | `L1-003` | The interest catalog is exactly: Animals, Nature walks, Painting, Dancing, Live music, Swimming, Dinosaurs, Lego, Football, Cooking, Cycling, Theatre, Science, Books, Markets. |

<details>
<summary>L2-015: Interests · Gap in the spec baseline</summary>

The interest catalog is exactly: Animals, Nature walks, Painting, Dancing, Live music, Swimming, Dinosaurs, Lego, Football, Cooking, Cycling, Theatre, Science, Books, Markets.

1. Given an interests question, when it renders, then the first 9 interests appear as toggle chips with `aria-pressed`, plus a "More…" control that reveals the other 6 and moves focus to the first of them.
2. Given an interest beyond the first 9 was chosen earlier, when the question renders, then that chip is visible without activating "More…".
3. Given no chip is pressed, when "Continue" is activated, then the API returns 400 "Choose an option."
4. Given a value not in the catalog, when submitted, then the API returns 400 "Choose an option."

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
