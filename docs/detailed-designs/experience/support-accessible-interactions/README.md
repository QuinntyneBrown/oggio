# Support accessible interactions

## Overview

Keyboard and screen-reader users need the same controls, errors and feedback across the application. A modal temporarily owns focus until it closes.

## Description

Visible focus and control edges meet 3:1. Interactive targets measure at least 44 CSS pixels in both dimensions.

### Dialogs

`Dialog` (`dialog.ts`) wraps the native `<dialog>` element and serves both apps. The browser makes the page behind it inert, moves focus inside when it opens and returns focus to the opener when it closes. The component adds what the browser leaves out:

| Situation | Behaviour |
|---|---|
| Tab on the last control, Shift+Tab on the first | Focus continues from the other end. The browser alone would move to its own toolbar. |
| Escape on an idle dialog | The dialog stays up until the app records the change, then closes. The opener is out of reach in between. |
| Escape on a busy dialog | Nothing. `closedby="none"` turns it off. Browsers without `closedby` close on a second Escape, so the component shows the dialog again. |
| Work fails | The button was disabled while busy and lost focus. It gets focus back, ready for another try. |
| Opened again at once | A late `close` event from the earlier dialog is ignored. |

Two empty spans with `tabindex="0"` mark the ends of the panel. The browser moves focus between controls, including the parts of a time field, and the spans act only when focus reaches an end.

A confirmation opened from a dialog is a second native dialog on top of the first. Escape closes the top one and focus returns to the control that opened it.

Some actions remove the control that opened the dialog. The view then chooses the next position. In Admin, removing a member moves focus to the page title, and publishing a pick moves it to that choice in the list. `Menu` closes and focuses its own button before it reports a choice, so a dialog opened from a menu returns to that button.

### Focus rings

Every control shares one ring: 2 px of `--color-focus-ring`, 2 px outside the control. A hidden radio draws it on its card or chip. The ring moves where that position does not work:

| Control | Ring |
|---|---|
| Scrolling tabs, Admin phone tabs | Inside, because the strip or screen edge clips it |
| Skip link | Inside, because it opens over unknown colours |
| Calendar days | Inside. A chosen day uses its text colour, because violet is faint on ink. |
| Weekday chips | Outside and above the neighbouring chips |
| Time fields | Around the whole field, also while the clock button inside it has focus |
| Messages | The message's text colour |

`scroll-padding` keeps a focused control clear of the bars at the top and bottom of the screen. The Admin account panel closes when focus goes elsewhere.

The browser tests press Tab through each screen and take two pictures at each stop, with and without the ring. Each side of the ring has to change the picture by at least 3:1 along 90% of its length. This also catches a ring that is clipped or covered.

| Tested | Controls |
|---|---|
| Family app | Links, buttons, text and time fields, errors, cards, chips, slider, tabs, calendar days, switches of appearance, messages and dialogs |
| Admin | Skip link, navigation, filter tabs, rows and menus, photos, upload, staged pick, account panel, invitation and sign-in |

Both run in light and dark themes at 390 and 1280 px.

### Dialogs taller than the screen

Under zoom, a dialog's text can be taller than its body. A form scrolls as its fields take focus. Text alone has nothing to focus, so `Dialog` makes the body itself a Tab stop, named by the dialog's heading, and the arrow, Page and End keys scroll it. A `ResizeObserver` adds the stop only while the text does not fit.

### Target size

Every control takes a press across at least 44 × 44 px (`--target-comfortable`). Where the drawing is smaller, the extra area is unseen:

| Control | How it reaches 44 px |
|---|---|
| Buttons, tabs, chips, day cells, dismiss buttons | Drawn at that size |
| Text links | Padding, with an equal negative margin so the line stays the same height |
| Licence links under a pick | Padding without the negative margin, because two links can sit on neighbouring lines |
| Logo | A transparent layer above and below |
| Radios and checkboxes | The whole label, card or chip |

The target tests ask the browser what is at each point out from the middle of a control. An area covered by a neighbour, a bar or the screen's edge therefore does not count.

### Forms, choices and announcements

Each input has a label of its own. A placeholder is only an example. Errors follow one path:

| Step | Behaviour |
|---|---|
| Validation or the server refuses an answer | A message with `role="alert"` appears and is announced. The field gains `aria-invalid` and lists the message in `aria-describedby`, after any help text. |
| Focus | Saving disables the form, which drops focus. Setup moves it to the marked field, or back to Continue when the answer is a choice or slider. A device location request does the same: to the field when it fails, back to its button when it works. |
| The answer changes | The message and both attributes go, so no stale description remains. |
| A group of choices | The message describes the whole group. |
| The connection fails | The message belongs to the form. No field is marked, and focus returns to the button. |

`FormField` supplies the link for the control inside it. `PlanForm` marks the activity when it is blank and both times when the end is not after the start.

| Choice | Semantics | Keyboard |
|---|---|---|
| One required answer: home, another child, cars, who goes, weekday, Admin role, home page event | Native radios in a named `radiogroup` | One Tab stop. Arrow keys move and choose. |
| One optional answer: faith | The same, and choosing the chosen radio again clears it | Space clears or chooses. Skip is always offered. |
| Any number: interests | A named group of buttons with `aria-pressed` | Each chip is a Tab stop. Space or Enter toggles it. More… moves focus to the first interest it adds. |

Native radios cannot be cleared, and browsers differ on whether Space clicks a chosen one. `Chip` therefore handles Space itself when `clearable` is set.

Text accompanies every status colour. Each change is announced once:

| Change | Region |
|---|---|
| A page or list loads | A status message names what is loading. It sits outside the `aria-busy` placeholder, because a busy region holds its message back. |
| A form, dialog or upload is busy | `Footer` and `Dialog` keep an empty status region and fill it with "Please wait…". The dialog keeps its own, because the page behind it cannot be heard. |
| A request fails | One `role="alert"`. Retrying replaces it with the loading message and moves focus to the heading, so the same failure is announced again. |
| A search or filter finishes | `Announcement` reads the outcome after 500 ms without a change, so half-typed results are skipped. |
| A save, removal or Undo finishes | One toast. Each upload is added to a log once. |

Messages and toasts appear together with their region. Screen readers differ on reading those, so the [walkthrough](../../../test-plans/announcements.md) checks them by ear.

The current Playwright checks cover a subset of screens. The target suite exercises every required state in both themes with axe plus explicit focus, target-size and contrast checks.

| Mock | States |
|---|---|
| Setup · Who’s at home | [invalid](../../../mocks/pages/setup-home/invalid.html) |
| Setup · Partner’s interests | [more](../../../mocks/pages/setup-partner-interests/more.html) |
| Add or change a plan | [invalid](../../../mocks/dialogs/plan-editor/invalid.html) |
| Delete household | [busy](../../../mocks/dialogs/delete-household/busy.html) |
| Confidence explainer | [default](../../../mocks/dialogs/how-sure/default.html) |
| Today message | [success](../../../mocks/notifications/today-toast/success.html) |

**Implementation references** — [form-field.ts](../../../../frontend/projects/components/src/lib/form-field/form-field.ts) · [plan-form.ts](../../../../frontend/projects/components/src/lib/plan-form/plan-form.ts) · [dialog.ts](../../../../frontend/projects/components/src/lib/dialog/dialog.ts) · [dialog.html](../../../../frontend/projects/components/src/lib/dialog/dialog.html) · [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [playwright.config.ts](../../../../frontend/playwright.config.ts)

**Acceptance tests** — [dialog-focus.spec.ts](../../../../frontend/e2e/specs/dialog-focus.spec.ts) · [admin-dialog-focus.spec.ts](../../../../frontend/e2e/specs/admin-dialog-focus.spec.ts) · [focus-ring.spec.ts](../../../../frontend/e2e/specs/focus-ring.spec.ts) · [admin-focus-ring.spec.ts](../../../../frontend/e2e/specs/admin-focus-ring.spec.ts) · [target-size.spec.ts](../../../../frontend/e2e/specs/target-size.spec.ts) · [admin-target-size.spec.ts](../../../../frontend/e2e/specs/admin-target-size.spec.ts) · [announcements.spec.ts](../../../../frontend/e2e/specs/announcements.spec.ts) · [admin-announcements.spec.ts](../../../../frontend/e2e/specs/admin-announcements.spec.ts) · [choices.spec.ts](../../../../frontend/e2e/specs/choices.spec.ts) · [field-errors.spec.ts](../../../../frontend/e2e/specs/field-errors.spec.ts) · [dialog-reopen.spec.ts](../../../../frontend/e2e/specs/dialog-reopen.spec.ts)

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
<summary>L2-087: Focus and dialogs · Implemented</summary>

1. Given any dialog opens, when it renders, then focus moves into it, Tab cycles within it, and closing returns focus to the opener, or to the result or the page title if the opener is gone. The opener works again as soon as it can be reached.
2. Given a dialog that is not busy, when Escape is pressed, then only the top dialog closes. A busy dialog stays open however often Escape is pressed. If its work fails, the control that started it has focus again.
3. Given any interactive element, when focused by keyboard, then a visible focus indicator with at least 3:1 contrast is shown on every side. Bars, messages, open panels and neighbouring controls do not cover it.

</details>

<details>
<summary>L2-088: Forms and announcements · Implemented</summary>

1. Given any input, when rendered, then it has a programmatic label. Errors are linked by `aria-describedby` to the field they concern and announced. Help text stays linked beside them. Changing the answer clears the error and its link. A failure that no field can fix is announced without marking a field.
2. Given single-choice options in a question or form, when rendered, then they are radios in a radio group named by the question, with the current choice checked. Multi-choice chips use independent `aria-pressed` states. Returning to a question restores the same states.
3. Given messages and loading changes, when they occur, then they are announced through a live region, once each. A repeated failure is announced again. A search is announced when typing pauses. A region never sits inside another region, a busy element or the page behind an open dialog.

</details>

<details>
<summary>L2-089: Targets, contrast and colour · Implemented</summary>

1. Given any interactive target, when measured, then the area that takes its press is at least 44 × 44 CSS px. This includes text links and may extend past what is drawn. No neighbour, fixed bar or edge covers that area from 320 px up.
2. Given text in either theme, when measured, then it meets 4.5:1, or 3:1 for large text.
3. Given confidence, verification or error states, when shown, then each is conveyed by text as well as colour. Calendar days are too small for words, so they use a different number of dots and a key in words. A missing price reads "Check price" and never looks free.

</details>

## Diagrams

### System context

Keyboard and assistive technology users receive feedback during errors, loading and modal interactions.

![System context — Support accessible interactions](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, browser services and the build and test tools.

![Containers — Support accessible interactions](diagrams/c4-container.png)

### Components

`Dialog` manages focus while `Wizard` associates field errors with their inputs. `Playwright` checks both.

![Components — Support accessible interactions](diagrams/c4-component.png)

### Class structure

Modal focus ownership and live announcements serve separate accessibility needs.

![Class structure — Support accessible interactions](diagrams/class-structure.png)

### Behaviour — Manage modal focus

Tab stays inside, Escape closes an idle dialog, and focus returns to the opener.

![Behaviour — Manage modal focus — Support accessible interactions](diagrams/sequence-manage-modal-focus.png)

### Behaviour — Announce invalid input

An invalid field stays linked to its corrective message.

![Behaviour — Announce invalid input — Support accessible interactions](diagrams/sequence-announce-invalid-input.png)

### Behaviour — Exercise both themes

Automated scans run after each state settles. Separate assertions cover focus and geometry.

![Behaviour — Exercise both themes — Support accessible interactions](diagrams/sequence-exercise-both-themes.png)
