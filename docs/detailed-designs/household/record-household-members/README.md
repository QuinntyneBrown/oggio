# Record household members

## Overview

Each person has a first name. A partner or child also has an age and interests. The household composition determines which questions appear.

## Description

`Wizard` collects one value at a time. The proposed home radio group maps the four household shapes to partner and child branches. Existing partner and kids flags determine the equivalent choice for previously completed answers. An incomplete pair returns to home.

`Onboarding.Save` trims names, checks for a letter and rejects embedded whitespace or more than 40 characters. The first blank name receives an inline prompt. Later blank names disable Continue. Numeric input accepts zero for a child.

The child loop repeats after an affirmative answer. The proposed tenth iteration offers only No and rejects a forged Yes. The last child reaches faith after name, age and interests.

| Mock | States |
|---|---|
| Setup · First name | [default](../../../mocks/pages/setup-name/default.html) · [empty](../../../mocks/pages/setup-name/empty.html) · [loading](../../../mocks/pages/setup-name/loading.html) · [error](../../../mocks/pages/setup-name/error.html) · [invalid](../../../mocks/pages/setup-name/invalid.html) · [submitting](../../../mocks/pages/setup-name/submitting.html) |
| Setup · Who’s at home | [default](../../../mocks/pages/setup-home/default.html) · [loading](../../../mocks/pages/setup-home/loading.html) · [error](../../../mocks/pages/setup-home/error.html) · [invalid](../../../mocks/pages/setup-home/invalid.html) · [submitting](../../../mocks/pages/setup-home/submitting.html) |
| Setup · Partner’s name | [default](../../../mocks/pages/setup-partner-name/default.html) · [empty](../../../mocks/pages/setup-partner-name/empty.html) · [loading](../../../mocks/pages/setup-partner-name/loading.html) · [error](../../../mocks/pages/setup-partner-name/error.html) · [invalid](../../../mocks/pages/setup-partner-name/invalid.html) · [submitting](../../../mocks/pages/setup-partner-name/submitting.html) |
| Setup · Partner’s age | [default](../../../mocks/pages/setup-partner-age/default.html) · [loading](../../../mocks/pages/setup-partner-age/loading.html) · [error](../../../mocks/pages/setup-partner-age/error.html) · [invalid](../../../mocks/pages/setup-partner-age/invalid.html) · [submitting](../../../mocks/pages/setup-partner-age/submitting.html) |
| Setup · Child’s name | [default](../../../mocks/pages/setup-child-name/default.html) · [next](../../../mocks/pages/setup-child-name/next.html) · [empty](../../../mocks/pages/setup-child-name/empty.html) · [loading](../../../mocks/pages/setup-child-name/loading.html) · [error](../../../mocks/pages/setup-child-name/error.html) · [invalid](../../../mocks/pages/setup-child-name/invalid.html) · [submitting](../../../mocks/pages/setup-child-name/submitting.html) |
| Setup · Child’s age | [default](../../../mocks/pages/setup-child-age/default.html) · [loading](../../../mocks/pages/setup-child-age/loading.html) · [error](../../../mocks/pages/setup-child-age/error.html) · [invalid](../../../mocks/pages/setup-child-age/invalid.html) · [submitting](../../../mocks/pages/setup-child-age/submitting.html) |
| Setup · Another child | [default](../../../mocks/pages/setup-child-more/default.html) · [limit](../../../mocks/pages/setup-child-more/limit.html) · [loading](../../../mocks/pages/setup-child-more/loading.html) · [error](../../../mocks/pages/setup-child-more/error.html) · [submitting](../../../mocks/pages/setup-child-more/submitting.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-012`](../../../specs/L2.md#l2-012-first-name) | `L1-003` | Given the `name` question, when it renders, then it shows the heading "First, who's this for?", the lead "We'll use your name and who's at home to shape every pick.", a field labelled "Your first name" with placeholder "e.g. Maya" and `autocomplete="given-name"`. |
| [`L2-013`](../../../specs/L2.md#l2-013-whos-at-home) | `L1-003` | Given the `home` question, when it renders, then exactly one of "Just me", "Me and a partner", "Me and my kids" and "Me, a partner and kids" can be selected, presented as a radio group. It is one column at XS and two columns from SM. |
| [`L2-014`](../../../specs/L2.md#l2-014-ages) | `L1-003` | Given `partner-age`, when 17, 121, "abc" or a blank value is submitted, then the API returns 400 "Enter an age from 18 to 120." |
| [`L2-016`](../../../specs/L2.md#l2-016-children) | `L1-003` | Given `child{i}-more = "Yes"` and i < 10, when saved, then `child{i+1}-name` follows. |

<details>
<summary>L2-012: First name · Partial in the spec baseline</summary>

1. Given the `name` question, when it renders, then it shows the heading "First, who's this for?", the lead "We'll use your name and who's at home to shape every pick.", a field labelled "Your first name" with placeholder "e.g. Maya" and `autocomplete="given-name"`.
2. Given a blank or whitespace-only name, when "Continue" is activated, then no request is sent and "Add your first name so we know what to call you." is shown and announced.
3. Given "Maya Rose", "1234" or a 41-character value, when it is submitted, then the API returns 400 "Enter just a first name."
4. Given "  Maya  ", when it is submitted, then "Maya" is stored.
5. Given the partner or a child name question is blank, when it renders, then "Continue" is disabled.

</details>

<details>
<summary>L2-013: Who&#x27;s at home · Gap in the spec baseline</summary>

1. Given the `home` question, when it renders, then exactly one of "Just me", "Me and a partner", "Me and my kids" and "Me, a partner and kids" can be selected, presented as a radio group. It is one column at XS and two columns from SM.
2. Given no option is selected, when "Continue" is activated, then the API returns 400 "Choose an option."
3. Given any value other than the four options, when submitted, then the API returns 400 "Choose an option."

</details>

<details>
<summary>L2-014: Ages · Implemented in the spec baseline</summary>

1. Given `partner-age`, when 17, 121, "abc" or a blank value is submitted, then the API returns 400 "Enter an age from 18 to 120."
2. Given `child{i}-age`, when -1, 18 or a blank value is submitted, then the API returns 400 "Enter an age from 0 to 17."
3. Given an age field, when it renders, then it uses `inputmode="numeric"`.
4. Given 0 for a child, when submitted, then it is accepted.

</details>

<details>
<summary>L2-016: Children · Partial in the spec baseline</summary>

1. Given `child{i}-more = "Yes"` and i < 10, when saved, then `child{i+1}-name` follows.
2. Given 10 children, when `child10-more` renders, then only "No" is offered, and "Yes" is rejected with 400 "Choose an option."
3. Given a household with kids, when `faith` is reached, then at least one child has a name, an age and at least one interest.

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
