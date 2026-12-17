# Navigate setup questions

## Overview

A journey is an ordered set of questions that apply to one household. The visitor can revisit an answer without keeping details about people who leave the household.

## Description

Setup is at most seven groups, one screen each: `about`, `partner`, `children`, `faith`, `location`, `driving` and `commitments`. A group is a set of related questions saved as one answer ([fill in a grouped form](../fill-in-a-grouped-form/README.md)). This replaces the earlier one-question-per-screen path of 16 or more keys, a decision reversed in the specification (L1-002).

`Onboarding.Path` builds the order on the server from the `home` answer inside `about`. "Just me" leaves five groups, a partner adds `partner`, and kids add `children`. `Onboarding.SaveGroup` prunes the groups that no longer apply and sets `ResumeKey` to the next group. Old keys such as `name` and `child1-age` redirect to the current unanswered group or Today. A saved group can still be revisited at its own address.

Changing the name keeps the next group's fields. Removing a partner or switching to a home without children clears the corresponding answers as part of the same save. A child removed from the middle of a list leaves the others in order. A retained child can be renamed in that edit. Its previous index identifies the saved answers. See the [stored rows](../../../../backend/tests/Oggio.Tests/SetupGroupTests.cs) and [live edits](../../../../frontend/e2e/live/resume.spec.ts).

Back leaves the current draft in the tab. When a visitor leaves Location, [Wizard](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) ignores late device and preview replies. The [location checks](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.spec.ts) verify that neither reply writes an answer.

[OnboardingShell](../../../../frontend/projects/components/src/lib/onboarding-shell/onboarding-shell.html) uses the same visible list for the heading, progress and Back. Below 992 px the fraction is n/m and the bar exposes 100 × n ÷ (m + 1), with a 6% minimum. From 992 px the left panel marks each finished step with a tick on ink and a hidden “(done)”, and the current one with a violet circle and `aria-current="step"`. Its last row holds the save reminder and the count.

The [four live walks](../../../../frontend/e2e/live/setup-navigation.spec.ts) change household composition and follow every applicable group in both directions. Back leaves the server alone. The prior group restores its draft or saved values, scrolls its answers to the top and focuses its heading. Back from About you opens Welcome. [Skipping a saved faith](../../../test-plans/household-setup.md#navigate-setup) writes a null choice that survives reload.

[Onboarding.SetupView](../../../../backend/src/Oggio.Domain/Onboarding.cs) supplies the same next group for opening, restoring and signing in. [setupRoute](../../../../frontend/projects/api/src/lib/household.ts) maps that group to the setup screen, returns to an unfinished Household edit when required, or opens Today. The [link checks](../../../../frontend/e2e/specs/setup-links.spec.ts) verify all four paths, progress and bookmarked addresses.

| Mock | States |
|---|---|
| Setup · About you | [default](../../../mocks/pages/setup-about/default.html) · [empty](../../../mocks/pages/setup-about/empty.html) · [invalid](../../../mocks/pages/setup-about/invalid.html) · [solo](../../../mocks/pages/setup-about/solo.html) · [with-partner](../../../mocks/pages/setup-about/with-partner.html) · [with-kids](../../../mocks/pages/setup-about/with-kids.html) · [removes](../../../mocks/pages/setup-about/removes.html) · [loading](../../../mocks/pages/setup-about/loading.html) · [error](../../../mocks/pages/setup-about/error.html) · [submitting](../../../mocks/pages/setup-about/submitting.html) |
| Setup · Children | [default](../../../mocks/pages/setup-children/default.html) · [empty](../../../mocks/pages/setup-children/empty.html) · [limit](../../../mocks/pages/setup-children/limit.html) · [invalid](../../../mocks/pages/setup-children/invalid.html) · [loading](../../../mocks/pages/setup-children/loading.html) · [error](../../../mocks/pages/setup-children/error.html) · [submitting](../../../mocks/pages/setup-children/submitting.html) |
| Setup · Partner | [default](../../../mocks/pages/setup-partner/default.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [EditGroupHandler.cs](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs) · [onboarding-shell.ts](../../../../frontend/projects/components/src/lib/onboarding-shell/onboarding-shell.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-005`](../../../specs/L2.md#l2-005-question-path) | `L1-002` | Given `home = "Just me"`, when the visitor finishes `about`, then the next group is `faith`, the aside lists five groups and the count reads "2/5" on `faith`. |
| [`L2-007`](../../../specs/L2.md#l2-007-revisiting-answers) | `L1-002` | Given a completed setup, when the visitor opens `/setup/about`, changes the name and activates "Continue", then the next group on the path is shown pre-filled with its earlier answers. |
| [`L2-009`](../../../specs/L2.md#l2-009-progress-and-back) | `L1-002` | Given any group below LG, when it renders, then a progress bar shows (index + 1) ÷ (visible groups + 1), at least 6%, never 100%, with the accessible name "Question {n} of {m}" and its value exposed to assistive technology, and the text "{n}/{m}" follows it. |

<details>
<summary>L2-005: Question path · Implemented</summary>

Setup is at most seven groups, one screen each. A group asks the questions that belong together and saves them as one answer (L2-230). Partner and Children show only when "Who's at home?" includes them. The design is the Magic Patterns design "Landing" (see the Decisions appendix).

| Order | Key | Screen heading | Asks together | Shown when |
|---|---|---|---|---|
| 1 | `about` | "First, who's this for?" | first name; who's at home | always |
| 2 | `partner` | "Tell us about your partner" | first name, age, interests | home includes a partner |
| 3 | `children` | "And the children?" | one card per child: first name, age, interests; "Add another child" | home includes kids |
| 4 | `faith` | "Does your family follow a faith?" | one faith, or none | always |
| 5 | `location` | "Where do you live?" | city or postal code, or device location | always |
| 6 | `driving` | "How do you get about?" | cars in the household; furthest travel in minutes | always |
| 7 | `commitments` | "Anything you do every week?" | the weekly plans | always |

The aside and the count name the groups as "About you", "Your partner", "Children", "Faith", "Where you live", "Getting about" and "Weekly plans".

1. Given `home = "Just me"`, when the visitor finishes `about`, then the next group is `faith`, the aside lists five groups and the count reads "2/5" on `faith`.
2. Given `home = "Me and a partner"`, when the visitor finishes `about`, then `partner` follows, then `faith`; no children group appears.
3. Given `home = "Me and my kids"`, when the visitor finishes `about`, then `children` follows, then `faith`; no partner group appears.
4. Given `home = "Me, a partner and kids"`, when the visitor finishes `about`, then `partner`, `children` and `faith` follow in that order.
5. Given the last group `commitments` is saved, when the response arrives, then `next` is `null` and the app shows Today.
6. Given a visitor opens `/setup/name`, `/setup/home`, `/setup/partner-name`, `/setup/child1-name`, `/setup/cars` or `/setup/travel` (the keys of the earlier one-question flow), when the page opens, then the app redirects to `/setup/{next}` (L2-006 criterion 3).

</details>

<details>
<summary>L2-007: Revisiting answers · Implemented</summary>

1. Given a completed setup, when the visitor opens `/setup/about`, changes the name and activates "Continue", then the next group on the path is shown pre-filled with its earlier answers.
2. Given saved partner answers, when `home` changes to "Me and my kids", then the `partner` answer is deleted on the server.
3. Given two saved children, when the visitor removes one card in `children` and activates "Continue", then only that child is deleted and the other keeps its answers and its place in the order.
4. Given saved children, when `home` changes to "Just me" or "Me and a partner", then every child answer is deleted on the server.
5. Given a location request is pending, when the visitor leaves the `location` group, then a late reply is ignored and not saved.
6. Given a partner or children have saved answers, when "Who’s at home?" is changed so that they leave, then the notice of L2-229 criterion 8 shows under the choices, starting "Continuing removes" instead of "Saving removes".

</details>

<details>
<summary>L2-009: Progress and Back · Implemented</summary>

1. Given any group below LG, when it renders, then a progress bar shows (index + 1) ÷ (visible groups + 1), at least 6%, never 100%, with the accessible name "Question {n} of {m}" and its value exposed to assistive technology, and the text "{n}/{m}" follows it.
2. Given LG or wider, when a group renders, then a left panel (38% width, max 520 px) shows the wordmark with the appearance switch at the other end of its row, then "Setting up your household" and a numbered list of the visible groups. A done group has a tick on an ink circle, the current group its number on a violet circle and an upcoming group its number in a thin ring. The last row of the panel holds the note "Your answers save as you go. Close the tab and you'll come back to this question." and, at its end, "{n} of {m}", where n is the number of the current group in that list and m the number of visible groups.
3. Given any group except `about`, when the visitor activates Back (accessible name "Back to the previous question"), then the previous visible group shows with its saved answers. Back saves nothing.
4. Given the `about` group, when Back is activated, then Welcome shows.
5. Given the visitor changes `home` so that a group appears or disappears, when the next group renders, then the list and the counts include only the groups that now apply.

</details>

## Diagrams

### System context

The visitor sees only questions that apply to the current household.

![System context — Navigate setup questions](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Navigate setup questions](diagrams/c4-container.png)

### Components

`Onboarding` recalculates the path after an edit. `OnboardingShell` uses the returned order for Back.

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
