# Navigate setup questions

## Overview

A journey is an ordered set of questions that apply to one household. The visitor can revisit an answer without keeping details about people who leave the household.

## Description

`Onboarding.Path` builds the order on the server. The design replaces separate partner and kids flags with `home`. The selected branch expands partner questions and indexed child groups before faith, location, cars, travel and commitments.

`Onboarding.Save` prunes obsolete keys and sets `ResumeKey` to the immediate successor. The client discards drafts for removed people. A planned section summary supplies upcoming labels and total count because `View` currently returns only reachable steps.

`StepLayout` uses the visible index and total for progress. Below 992 px it shows at least 6% and stays below completion. Wider screens show the numbered panel. Back moves within the saved path or returns from name to Welcome.

| Mock | States |
|---|---|
| Setup · Who’s at home | [default](../../../mocks/pages/setup-home/default.html) · [loading](../../../mocks/pages/setup-home/loading.html) · [error](../../../mocks/pages/setup-home/error.html) · [invalid](../../../mocks/pages/setup-home/invalid.html) · [submitting](../../../mocks/pages/setup-home/submitting.html) |
| Setup · Another child | [default](../../../mocks/pages/setup-child-more/default.html) · [limit](../../../mocks/pages/setup-child-more/limit.html) · [loading](../../../mocks/pages/setup-child-more/loading.html) · [error](../../../mocks/pages/setup-child-more/error.html) · [submitting](../../../mocks/pages/setup-child-more/submitting.html) |
| Setup · First name | [default](../../../mocks/pages/setup-name/default.html) |
| Setup · Partner’s name | [default](../../../mocks/pages/setup-partner-name/default.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [SaveStepHandler.cs](../../../../backend/src/Oggio.Application/Households/SaveStep/SaveStepHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs) · [step-layout.ts](../../../../frontend/projects/components/src/lib/step-layout/step-layout.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-005`](../../../specs/L2.md#l2-005-question-path) | `L1-002` | Question path |
| [`L2-007`](../../../specs/L2.md#l2-007-revisiting-answers) | `L1-002` | Given a completed setup, when the visitor changes `name`, then the next question shown is `home`, pre-filled with the earlier answer. |
| [`L2-009`](../../../specs/L2.md#l2-009-progress-and-back) | `L1-002` | Given any question below LG, when it renders, then a progress bar shows (index + 1) ÷ (visible questions + 1), at least 6%, never 100%, and exposes its value to assistive technology. |

<details>
<summary>L2-005: Question path · Partial in the spec baseline</summary>

Questions appear one per screen in this order, showing only those that apply:

| Order | Key | Question | Shown when |
|---|---|---|---|
| 1 | `name` | "First, who's this for?" (first name) | always |
| 2 | `home` | "Who's at home?" | always |
| 3–5 | `partner-name`, `partner-age`, `partner-interests` | "What’s your partner’s first name?", "How old is {name}?", "What does {name} love?" | home includes a partner |
| 6–9 (repeats) | `child{i}-name`, `child{i}-age`, `child{i}-interests`, `child{i}-more` | "What’s your child’s first name?" ("your next child’s" for i > 1), "How old is {name}?", "What does {name} love?", "Add another child?" | home includes kids |
| next | `faith` | "Does your family follow a faith?" | always |
| next | `location` | "Where do you live?" | always |
| next | `cars` | "How do you get about?" | always |
| next | `travel` | "Furthest you'll drive" / "Furthest you'll travel" | always |
| last | `commitments` | "Anything you do every week?" | always |

1. Given `home = "Just me"`, when the visitor finishes `home`, then the next question is `faith` and no partner or child questions appear.
2. Given `home = "Me and a partner"`, when the visitor finishes `home`, then the next three questions are `partner-name`, `partner-age` and `partner-interests`, followed by `faith`.
3. Given `home = "Me, a partner and kids"`, when the visitor finishes the partner questions, then `child1-name` follows.
4. Given `child1-more = "No"`, when it is saved, then `faith` follows.
5. Given the final question `commitments` is saved, when the response arrives, then `next` is `null` and the app shows Today.

</details>

<details>
<summary>L2-007: Revisiting answers · Implemented in the spec baseline</summary>

1. Given a completed setup, when the visitor changes `name`, then the next question shown is `home`, pre-filled with the earlier answer.
2. Given saved partner answers, when `home` changes to "Me and my kids", then every `partner-*` answer is deleted on the server.
3. Given two children, when `child1-more` changes to "No", then every `child2-*` answer is deleted.
4. Given a location request is pending, when the visitor leaves the `location` step, then a late reply is ignored and not saved.

</details>

<details>
<summary>L2-009: Progress and Back · Partial in the spec baseline</summary>

1. Given any question below LG, when it renders, then a progress bar shows (index + 1) ÷ (visible questions + 1), at least 6%, never 100%, and exposes its value to assistive technology.
2. Given LG or wider, when a question renders, then a left panel (38% width, max 520 px) shows the wordmark, "Setting up your household", a numbered list of the visible sections with done, current and upcoming states, and the note "Your answers save as you go. Close the tab and you'll come back to this question.". The header shows "{n} of {total}".
3. Given any question except `name`, when the visitor activates Back (accessible name "Back to the previous question"), then the previous visible question shows with its saved answer.
4. Given the `name` question, when Back is activated, then Welcome shows.

</details>

## Diagrams

### System context

The visitor sees only questions that apply to the current household.

![System context — Navigate setup questions](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Navigate setup questions](diagrams/c4-container.png)

### Components

`Onboarding` recalculates the path after an edit. `StepLayout` uses the returned order for Back.

![Components — Navigate setup questions](diagrams/c4-component.png)

### Class structure

The saved branch determines both the path and the set of answers that survive an edit.

![Class structure — Navigate setup questions](diagrams/class-structure.png)

### Behaviour — Rebuild the path

Removing a branch removes its answers before the server returns the next question.

![Behaviour — Rebuild the path — Navigate setup questions](diagrams/sequence-rebuild-the-path.png)

### Behaviour — Move back

Back uses the previous visible step even when optional branches disappear.

![Behaviour — Move back — Navigate setup questions](diagrams/sequence-move-back.png)
