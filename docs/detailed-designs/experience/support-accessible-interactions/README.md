# Support accessible interactions

## Overview

Keyboard and screen-reader users need the same controls, errors and feedback across the application. A modal temporarily owns focus until it closes.

## Description

The proposed `DialogFrame` remembers the opener, enters the dialog, contains Tab movement and restores focus. It ignores Escape during a locked deletion. Visible focus and control edges meet 3:1. Interactive targets measure at least 44 CSS pixels in both dimensions.

Inputs reference labels and linked errors. Radio groups represent one choice. Toggle chips expose pressed state. Persistent live regions announce busy, success and failure changes. Text accompanies every status colour.

The current Playwright checks cover a subset of screens. The target suite exercises every required state in both themes with axe plus explicit focus, target-size and contrast checks.

**Proposed design elements** — `DialogFrame`.

| Mock | States |
|---|---|
| Setup · Who’s at home | [invalid](../../../mocks/pages/setup-home/invalid.html) |
| Setup · Partner’s interests | [more](../../../mocks/pages/setup-partner-interests/more.html) |
| Add or change a plan | [invalid](../../../mocks/dialogs/plan-editor/invalid.html) |
| Delete household | [busy](../../../mocks/dialogs/delete-household/busy.html) |
| Confidence explainer | [default](../../../mocks/dialogs/how-sure/default.html) |
| Today message | [success](../../../mocks/notifications/today-toast/success.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [playwright.config.ts](../../../../frontend/playwright.config.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-086`](../../../specs/L2.md#l2-086-automated-accessibility-checks) | `L1-020` | Given each screen in each state (Welcome ×3, every question type including error, Today ×5, Ahead 7/30 and the dialog, Plans with list, empty, editor and confirm, Household with the delete dialog, Unavailable), when axe runs in light and dark themes, then there are zero violations. |
| [`L2-087`](../../../specs/L2.md#l2-087-focus-and-dialogs) | `L1-020` | Given any dialog opens, when it renders, then focus moves into it, Tab cycles within it, and closing returns focus to the opener. |
| [`L2-088`](../../../specs/L2.md#l2-088-forms-and-announcements) | `L1-020` | Given any input, when rendered, then it has a programmatic label. Errors are linked by `aria-describedby` and announced. |
| [`L2-089`](../../../specs/L2.md#l2-089-targets-contrast-and-colour) | `L1-020` | Given any interactive target, when measured, then it is at least 44 × 44 CSS px. |

<details>
<summary>L2-086: Automated accessibility checks · Partial in the spec baseline</summary>

1. Given each screen in each state (Welcome ×3, every question type including error, Today ×5, Ahead 7/30 and the dialog, Plans with list, empty, editor and confirm, Household with the delete dialog, Unavailable), when axe runs in light and dark themes, then there are zero violations.

</details>

<details>
<summary>L2-087: Focus and dialogs · Partial in the spec baseline</summary>

1. Given any dialog opens, when it renders, then focus moves into it, Tab cycles within it, and closing returns focus to the opener.
2. Given a dialog that is not busy, when Escape is pressed, then it closes.
3. Given any interactive element, when focused by keyboard, then a visible focus indicator with at least 3:1 contrast is shown.

</details>

<details>
<summary>L2-088: Forms and announcements · Partial in the spec baseline</summary>

1. Given any input, when rendered, then it has a programmatic label. Errors are linked by `aria-describedby` and announced.
2. Given single-choice options, when rendered, then they use radio semantics. Multi-choice chips use `aria-pressed`.
3. Given messages and loading changes, when they occur, then they are announced through a live region.

</details>

<details>
<summary>L2-089: Targets, contrast and colour · Partial in the spec baseline</summary>

1. Given any interactive target, when measured, then it is at least 44 × 44 CSS px.
2. Given text in either theme, when measured, then it meets 4.5:1, or 3:1 for large text.
3. Given confidence, verification or error states, when shown, then each is conveyed by text as well as colour.

</details>

## Diagrams

### System context

Keyboard and assistive technology users receive feedback during errors, loading and modal interactions.

![System context — Support accessible interactions](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, browser services and the build and test tools.

![Containers — Support accessible interactions](diagrams/c4-container.png)

### Components

`DialogFrame` manages focus while `Wizard` associates field errors with their inputs. `Playwright` checks both.

![Components — Support accessible interactions](diagrams/c4-component.png)

### Class structure

Modal focus ownership and live announcements serve separate accessibility needs.

![Class structure — Support accessible interactions](diagrams/class-structure.png)

### Behaviour — Manage modal focus

Escape closes an idle dialog and returns focus to its opener.

![Behaviour — Manage modal focus — Support accessible interactions](diagrams/sequence-manage-modal-focus.png)

### Behaviour — Announce invalid input

An invalid field stays linked to its corrective message.

![Behaviour — Announce invalid input — Support accessible interactions](diagrams/sequence-announce-invalid-input.png)

### Behaviour — Exercise both themes

Automated scans run after each state settles. Separate assertions cover focus and geometry.

![Behaviour — Exercise both themes — Support accessible interactions](diagrams/sequence-exercise-both-themes.png)
