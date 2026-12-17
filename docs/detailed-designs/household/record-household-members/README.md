# Record household members

## Overview

Each person has a first name. A partner or child also has an age and interests. The household composition determines which questions appear.

## Description

Members are recorded in three groups: `about` (first name and who is at home), `partner` (name, age, interests) and `children` (up to ten children, each with name, age and interests). `Wizard` presents four [choice cards](../../../design-system/components/choice-card.html). `SetupGroup` reuses the Household editor’s [person fields](../../../design-system/components/person-fields.html), including its [age stepper](../../../design-system/components/age-stepper.html). Existing partner and kids flags give the equivalent choice for households completed before the change. A pair that disagrees returns to `about`.

The API trims names, checks for a letter and rejects embedded whitespace or more than 40 characters. `Onboarding.SaveGroup` validates the whole partner or children group against the same rules as a Household edit. A typed age is checked when its field loses focus and again on Continue: 18 to 120 for a partner, 0 to 17 for a child. A new child shows its age as "–" until one is set.

Children are repeatable cards: below XL an accordion with the new child open, from XL a list beside the open child’s fields. “Add another child” is disabled at ten, and the server rejects an eleventh. Continue needs every child to be named. Removing a child removes the card at once and is saved with the group.

For setup, `PUT /api/steps/about` saves both fields together. The next screen is `partner`, `children` or `faith`. The next screen after a partner is `children` if applicable, otherwise `faith`. An ordered `children` write replaces the old cards in a single transaction. Old individual answers remain readable. The current person group includes all its saved fields, even if an older cursor points to the middle of it. A setup save advances through setup. Editing from Household returns to Household.

| Mock | States |
|---|---|
| Setup · About you | [default](../../../mocks/pages/setup-about/default.html) · [empty](../../../mocks/pages/setup-about/empty.html) · [invalid](../../../mocks/pages/setup-about/invalid.html) · [solo](../../../mocks/pages/setup-about/solo.html) · [with-partner](../../../mocks/pages/setup-about/with-partner.html) · [with-kids](../../../mocks/pages/setup-about/with-kids.html) · [removes](../../../mocks/pages/setup-about/removes.html) · [loading](../../../mocks/pages/setup-about/loading.html) · [error](../../../mocks/pages/setup-about/error.html) · [submitting](../../../mocks/pages/setup-about/submitting.html) |
| Setup · Partner | [default](../../../mocks/pages/setup-partner/default.html) · [empty](../../../mocks/pages/setup-partner/empty.html) · [invalid](../../../mocks/pages/setup-partner/invalid.html) · [loading](../../../mocks/pages/setup-partner/loading.html) · [error](../../../mocks/pages/setup-partner/error.html) · [submitting](../../../mocks/pages/setup-partner/submitting.html) |
| Setup · Children | [default](../../../mocks/pages/setup-children/default.html) · [empty](../../../mocks/pages/setup-children/empty.html) · [limit](../../../mocks/pages/setup-children/limit.html) · [invalid](../../../mocks/pages/setup-children/invalid.html) · [loading](../../../mocks/pages/setup-children/loading.html) · [error](../../../mocks/pages/setup-children/error.html) · [submitting](../../../mocks/pages/setup-children/submitting.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [EditGroupHandler.cs](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-012`](../../../specs/L2.md#l2-012-first-name) | `L1-003` | Given the `about` group, when it renders, then it shows the heading "First, who's this for?", the lead "We'll use your name and who's at home to shape every pick.", a field labelled "Your first name" with placeholder "e.g. Maya" and `autocomplete="given-name"`, at most 24 rem wide like every first name field, then "Who's at home?" (L2-013). |
| [`L2-013`](../../../specs/L2.md#l2-013-whos-at-home) | `L1-003` | Given the `about` group, when it renders, then below the name field a group named by the legend "Who's at home?" offers exactly one of "Just me", "Me and a partner", "Me and my kids" and "Me, a partner and kids", presented as a radio group of cards. It is one column of 56 px rows at XS and two columns of taller cards from SM; from SM each card shows an icon (one person, two people, a baby, a house) and a tick circle at its top right. The chosen card has a 2 px ink edge, a filled tick and a violet icon. |
| [`L2-014`](../../../specs/L2.md#l2-014-ages) | `L1-003` | Given an age control, when it renders, then it is labelled "How old is {name}?", or "How old is your partner?" or "How old is this child?" until a name is typed, the buttons are named "One year younger" and "One year older", and the field has `inputmode="numeric"`, `pattern="[0-9]*"` and a limit of 3 characters. An unset age shows "–". |
| [`L2-016`](../../../specs/L2.md#l2-016-children) | `L1-003` | Given the `children` group, when it renders, then there is one card per child. At the top of each card is a button with `aria-expanded` that shows an initial in a circle, "{name}, {age}" (or "New child" when unnamed, and no age when 0) and the interests joined by commas, or "No interests yet", each on one line that ends in "…" when it is too long, with a chevron below XL. The open card holds that child's name, age and interests (L2-227) under a line and, when there is more than one child, a "Remove {name}" danger link ("Remove this child" when unnamed). |
| [`L2-227`](../../../specs/L2.md#l2-227-person-fields) | `L1-003` | Given the block, when it renders, then the first name field (label "First name", placeholder "e.g. Luca" for the partner and "e.g. Leo" for a child, `enterkeyhint="next"`) and the age stepper (L2-014) sit on one row where both fit and wrap onto two where they do not: on XS, and beside the list of children below about 1340 px. The interests (L2-015) follow, 24 px below. |

<details>
<summary>L2-012: First name · Implemented</summary>

1. Given the `about` group, when it renders, then it shows the heading "First, who's this for?", the lead "We'll use your name and who's at home to shape every pick.", a field labelled "Your first name" with placeholder "e.g. Maya" and `autocomplete="given-name"`, at most 24 rem wide like every first name field, then "Who's at home?" (L2-013).
2. Given a blank or whitespace-only name, when "Continue" is activated, then no request is sent and "Add your first name so we know what to call you." is shown under the field and announced (L2-224).
3. Given "Maya Rose", "1234" or a 41-character value, when it is submitted, then the API returns 400 "Enter just a first name."
4. Given "  Maya  ", when it is submitted, then "Maya" is stored.
5. Given the partner's name or any child's name is blank, when the group renders, then "Continue" is disabled (L2-224 criterion 2). The same checks as criterion 3 apply to every name.

</details>

<details>
<summary>L2-013: Who's at home · Partial in the spec baseline</summary>

1. Given the `about` group, when it renders, then below the name field a group named by the legend "Who's at home?" offers exactly one of "Just me", "Me and a partner", "Me and my kids" and "Me, a partner and kids", presented as a radio group of cards. It is one column of 56 px rows at XS and two columns of taller cards from SM; from SM each card shows an icon (one person, two people, a baby, a house) and a tick circle at its top right. The chosen card has a 2 px ink edge, a filled tick and a violet icon.
2. Given a new household, when the group renders, then no option is selected. Given an answered household, then the saved option is selected.
3. Given no option is selected, when "Continue" is activated, then no request is sent and "Choose who's at home." shows under the legend; if the request is sent regardless, the API returns 400 "Choose an option."
4. Given any value other than the four options, when submitted, then the API returns 400 "Choose an option."
5. Given an option, when it is activated by pointer, Space or an arrow key, then it is selected and its tick shows; the selection also decides which groups follow (L2-005).

</details>

<details>
<summary>L2-014: Ages · Implemented</summary>

An age is chosen with a stepper: a "−" button, a numeric field and a "+" button, 48 px tall.

1. Given an age control, when it renders, then it is labelled "How old is {name}?", or "How old is your partner?" or "How old is this child?" until a name is typed, the buttons are named "One year younger" and "One year older", and the field has `inputmode="numeric"`, `pattern="[0-9]*"` and a limit of 3 characters. An unset age shows "–".
2. Given the partner's age, when "+" is activated while unset, then it becomes 18; "−" never goes below 18 and "+" never above 120. Given a child's age, then "−" never goes below 0 and "+" never above 17.
3. Given digits are typed outside the range, when the field loses focus or "Continue" is activated, then the group shows "Enter an age from 18 to 120." (partner) or "Enter an age from 0 to 17." (child) under the control and nothing is sent. The value is not changed while typing, so "38" can be typed. An empty age is reported only when "Continue" is activated (L2-224). Pressing "−" or "+" while the field has focus keeps it there, so a message cannot move the button during the press.
4. Given 17, 121, "abc" or a blank value for the partner, or -1, 18 or a blank value for a child, when it reaches the API, then the API returns 400 "Enter an age from 18 to 120." or "Enter an age from 0 to 17.".
5. Given a new child, when the card opens, then the age is 0, shown as "–", and means a child under one. It is accepted. A new partner's age is unset and "Continue" stays disabled until it is set.

</details>

<details>
<summary>L2-016: Children · Partial in the spec baseline</summary>

1. Given the `children` group, when it renders, then there is one card per child. At the top of each card is a button with `aria-expanded` that shows an initial in a circle, "{name}, {age}" (or "New child" when unnamed, and no age when 0) and the interests joined by commas, or "No interests yet", each on one line that ends in "…" when it is too long, with a chevron below XL. The open card holds that child's name, age and interests (L2-227) under a line and, when there is more than one child, a "Remove {name}" danger link ("Remove this child" when unnamed).
2. Given a new household, when the group renders, then one blank card is open. Given saved children, then the last child's card is open, and activating the open card's summary closes it.
3. Given "Add another child" (a dashed button under the cards), when it is activated and there are fewer than 10 children, then a blank card is added, opened and its name field focused.
4. Given 10 children, when the group renders, then "Add another child" is disabled and the line "You can add up to 10 children." is shown under it. An eleventh child sent to the API is rejected with 400 "You can add up to 10 children."
5. Given "Remove {name}", when it is activated, then the card disappears at once without a confirmation, the first card opens, and nothing is saved until "Continue" (L2-007).
6. Given no child, or any child with a blank name, when the group renders, then "Continue" is disabled. Given named children, then a note shows beside it: "Added so far: Leo, 8 · Ada, 5".
7. Given XL, when the group renders, then the cards form a list 15 rem wide on the left, the open child's fields sit in an outlined card beside it, the open child has an ink edge in the list, and the cards have no chevron and no inline form; with no card open the right side reads "Pick a child to change their answers."
8. Given the children are saved, when the group is read back, then they are in card order.

</details>

<details>
<summary>L2-227: Person fields · Implemented</summary>

Name, age and interests of one person are one block, used for the partner, for every child and for editing either from Household.

1. Given the block, when it renders, then the first name field (label "First name", placeholder "e.g. Luca" for the partner and "e.g. Leo" for a child, `enterkeyhint="next"`) and the age stepper (L2-014) sit on one row where both fit and wrap onto two where they do not: on XS, and beside the list of children below about 1340 px. The interests (L2-015) follow, 24 px below.
2. Given the name field, when it renders, then it is at least 15 rem wide and at most 24 rem wide on SM and above, and full width up to 24 rem on XS.
3. Given a person is named, when the block renders, then the age and the interests labels use the name; given none is typed yet, then they use "your partner", "this child" and "they".
4. Given the block is used in a child card, when the card renders, then the block has no heading of its own; the card's summary is the heading.
5. Given the partner group, when it renders, then the heading is "Tell us about your partner" and the lead "Picks should be fun for both of you, not just the kids.".
6. Given the children group, when it renders, then the heading is "And the children?" and the lead "Ages keep picks safe and suitable. Interests make them good."

</details>

## Diagrams

### System context

The visitor identifies the people whose ages and interests affect outings.

![System context — Record household members](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and the HTTP API.

![Containers — Record household members](diagrams/c4-container.png)

### Components

`Wizard` collects the answer for the active person. `Onboarding` validates the corresponding key.

![Components — Record household members](diagrams/c4-component.png)

### Class structure

The household shape controls the number of person-specific question groups.

![Class structure — Record household members](diagrams/class-structure.png)

### Behaviour — Choose a household shape

A single radio selection controls which people enter the path.

![Behaviour — Choose a household shape — Record household members](diagrams/sequence-choose-a-household-shape.png)

### Behaviour — Validate a family member

The server applies the age range for the current person and enforces the child cap.

![Behaviour — Validate a family member — Record household members](diagrams/sequence-validate-a-family-member.png)
