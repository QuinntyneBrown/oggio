# Fill in a grouped form

## Overview

A setup group asks the questions that belong together on one screen and saves them as one answer. This design covers how a group is validated, how Continue and Back behave, how the layout adapts and how the screen is announced.

## Description

The setup pages share seven groups, `about`, `partner`, `children`, `faith`, `location`, `driving` and `commitments`. Each group is a set of form fields drawn with the design-system parts: [choice card](../../../design-system/components/choice-card.html), [age stepper](../../../design-system/components/age-stepper.html), [person fields](../../../design-system/components/person-fields.html) and [child card](../../../design-system/components/child-card.html). The [onboarding shell](../../../design-system/components/onboarding-shell.html) supplies the heading, the lead, progress, Back and the sticky action bar.

About you checks both answers on Continue. A partner needs a name and an age from 18 to 120. Children needs at least one named child and a name on each card. Faith needs a choice unless skipped. Location needs text or a known point and waits for a pending lookup. Driving and even an empty week can continue. Only a blurred age can show a message before submission.

A failed local check reopens an invalid child, links each message with `aria-describedby`, marks the answer `aria-invalid`, and focuses the first invalid control. No request leaves the page. [Server validation](../../../../backend/tests/Oggio.Tests/SetupGroupTests.cs) checks the whole group before writing. A keyed refusal opens the affected card, marks any other affected cards and focuses “Some answers need another look.” Each changed field clears its own error. The summary disappears when the last one clears. [Recovery checks](../../../test-plans/household-setup.md#correct-and-retry-a-group) cover the messages, focus order and preservation of other answers.

The [shell](../../../../frontend/projects/components/src/lib/onboarding-shell/onboarding-shell.scss) gives the answers their own scroll area. The header row and action bar stay in view, including at 320 px. At 768 px the margins grow from 20 to 40 px, and from there short forms sit in the centre. The list of steps replaces the progress bar at 992 px. Children and weekly plans put the selected form beside the list at 1200 px. The heading and the lead stop at 36rem while every group's answers can use 880 px. The [layout checks](../../../../frontend/e2e/specs/setup-layout.spec.ts) exercise both sides of each breakpoint.

The [footer](../../../../frontend/projects/components/src/lib/footer/footer.html) follows the fields. Tab reaches Skip before Continue at every width. On phones Continue appears above Skip. A polite, atomic status stays available before the first count. For a named partner the status includes the number of interests. For a named child it includes the age. [Person fields](../../../../frontend/projects/oggio/src/app/household/fields/person-fields.ts) announce only changes that the footer leaves out. Each card summary controls a separate panel. Closing the card removes the inputs from the tab order. [Keyboard checks](../../../../frontend/e2e/specs/setup-accessibility.spec.ts) and the [Windows walkthrough](../../../test-plans/announcements.md#grouped-setup) cover these transitions.

Privacy ends the header row of every group. The shell is in the component library and Privacy needs the household, so the app passes it in. [Setup's routes](../../../../frontend/projects/oggio/src/app/setup-group/setup.routes.ts) provide [`SETUP_ACTION`](../../../../frontend/projects/components/src/lib/onboarding-shell/setup-action.ts), the shell draws whatever it names, and the component [catalog](../../../../frontend/projects/components/README.md) provides a stand-in. [Privacy](../../../../frontend/projects/oggio/src/app/privacy/privacy.ts) says what is kept and can [delete it all](../../../test-plans/household-setup.md#review-privacy-and-delete-everything). It saves no answer, so it stays available during a save.

`Wizard` handles About you, Faith and Location. `SetupGroup` and the Household editor use the same fields for partners, children and driving. `Plans` handles the final group. The [person design](../../household/record-household-members/README.md) describes the transition from older saved answers.

| Mock | States |
|---|---|
| Setup · About you | [default](../../../mocks/pages/setup-about/default.html) · [empty](../../../mocks/pages/setup-about/empty.html) · [invalid](../../../mocks/pages/setup-about/invalid.html) · [solo](../../../mocks/pages/setup-about/solo.html) · [with-partner](../../../mocks/pages/setup-about/with-partner.html) · [with-kids](../../../mocks/pages/setup-about/with-kids.html) · [removes](../../../mocks/pages/setup-about/removes.html) · [loading](../../../mocks/pages/setup-about/loading.html) · [error](../../../mocks/pages/setup-about/error.html) · [submitting](../../../mocks/pages/setup-about/submitting.html) |
| Setup · Partner | [default](../../../mocks/pages/setup-partner/default.html) · [empty](../../../mocks/pages/setup-partner/empty.html) · [invalid](../../../mocks/pages/setup-partner/invalid.html) · [loading](../../../mocks/pages/setup-partner/loading.html) · [error](../../../mocks/pages/setup-partner/error.html) · [submitting](../../../mocks/pages/setup-partner/submitting.html) |
| Setup · Children | [default](../../../mocks/pages/setup-children/default.html) · [empty](../../../mocks/pages/setup-children/empty.html) · [limit](../../../mocks/pages/setup-children/limit.html) · [invalid](../../../mocks/pages/setup-children/invalid.html) · [loading](../../../mocks/pages/setup-children/loading.html) · [error](../../../mocks/pages/setup-children/error.html) · [submitting](../../../mocks/pages/setup-children/submitting.html) |
| Setup · Driving | [default](../../../mocks/pages/setup-driving/default.html) · [walk](../../../mocks/pages/setup-driving/walk.html) · [two](../../../mocks/pages/setup-driving/two.html) · [loading](../../../mocks/pages/setup-driving/loading.html) · [error](../../../mocks/pages/setup-driving/error.html) · [submitting](../../../mocks/pages/setup-driving/submitting.html) |

| Privacy dialog | [default](../../../mocks/dialogs/privacy/default.html) · [busy](../../../mocks/dialogs/privacy/busy.html) · [failed](../../../mocks/dialogs/privacy/failed.html) |

**Design elements** — Wizard, SetupGroup, Plans, HouseholdFields, PersonFields, OnboardingShell, Privacy, Footer and Alert.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-224`](../../../specs/L2.md#l2-224-group-validation-and-continue) | `L1-002` | Given the Continue button is disabled for a missing answer, when the group renders, then the rule is: `partner` needs a name and an age in range; `children` needs one child and a name on each; `faith` needs a choice (the visitor can use "Skip this question"); `location` needs text and no pending device lookup. `about`, `driving` and `commitments` are never disabled; `about` is checked when Continue is activated. |
| [`L2-225`](../../../specs/L2.md#l2-225-group-navigation-and-footer) | `L1-002` | Given any group, when it renders, then a footer separated by a hairline stays at the bottom of the screen with the main button "Continue" (the last group: L2-030) and nothing else unless this requirement says so. It does not say "No sign-in", because an account is optional (L1-028). |
| [`L2-226`](../../../specs/L2.md#l2-226-setup-layout-across-screen-sizes) | `L1-019` | Given XS and SM, when a group renders, then it is one column with a 20 px margin under a single header row: Back, the progress bar, "{n}/{m}" and Privacy. Back is the arrow alone and Privacy the shield alone, each in a 44 × 44 px target 12 px from the edge. The wordmark does not show, so the question starts in the top tenth of the screen. |
| [`L2-227`](../../../specs/L2.md#l2-227-person-fields) | `L1-003` | Given the block, when it renders, then the first name field (label "First name", placeholder "e.g. Luca" for the partner and "e.g. Leo" for a child, `enterkeyhint="next"`) and the age stepper (L2-014) sit on one row where both fit and wrap onto two where they do not: on XS, and beside the list of children below about 1340 px. The interests (L2-015) follow, 24 px below. |
| [`L2-231`](../../../specs/L2.md#l2-231-setup-accessibility) | `L1-020` | Given "Who's at home?", the cars and the faith choices, when they render, then each is a `radiogroup` (or native radios) with a visible legend or name, one tab stop, arrow keys moving the choice, and Space or a click selecting it. However quickly two keys or clicks follow each other, the last one is the answer. |

<details>
<summary>L2-224: Group validation and Continue · Implemented</summary>

A group is saved whole or not at all, so every answer in it is checked before and after the request.

1. Given the Continue button is disabled for a missing answer, when the group renders, then the rule is: `partner` needs a name and an age in range; `children` needs one child and a name on each; `faith` needs a choice (the visitor can use "Skip this question"); `location` needs text and no pending device lookup. `about`, `driving` and `commitments` are never disabled; `about` is checked when Continue is activated.
2. Given a required answer is missing or out of range when "Continue" is activated, when the group is checked in the browser, then no request is sent, the message sits under its field (name "Add your first name so we know what to call you.", who's at home "Choose who's at home.", an age as in L2-014), the field has `aria-invalid="true"` and `aria-describedby` pointing at it, the message is announced through `role="alert"`, and focus moves to the first invalid control.
3. Given the server rejects a group with 400 and a ProblemDetails `errors` map keyed by field (`name`, `home`, `partner.age`, `children[1].name`), when the response arrives, then each message shows under its field, a child card with an error opens, an alert "Some answers need another look." heads the form and receives focus, and nothing typed is lost.
4. Given a message is showing, when the visitor changes the field it belongs to, then that message clears and the alert goes when no message is left.
5. Given one answer in a group is invalid, when the request is handled, then none of the group is saved (L2-230 criterion 3).
6. Given every message, when it is read, then it is the plain sentence of the requirement that owns it (L2-012 to L2-016, L2-019) and no error shows before the visitor has tried to continue, except an age typed out of range once its field loses focus.

</details>

<details>
<summary>L2-225: Group navigation and footer · Implemented</summary>

1. Given any group, when it renders, then a footer separated by a hairline stays at the bottom of the screen with the main button "Continue" (the last group: L2-030) and nothing else unless this requirement says so. It does not say "No sign-in", because an account is optional (L1-028).
2. Given XS, when the footer renders, then the main button is full width, the skip button (if any) is full width under it, the note (if any) sits above the buttons, centred, and the footer keeps the device's bottom safe area.
3. Given MD or wider, when the footer renders, then the note is at the left, the skip button and the main button are at the right side by side (skip first), each at least 220 px wide.
4. Given the footer note, when it renders, then it shows only when it has something to say, as a polite live region: `partner` "{n} interests picked for {name}", `children` "Added so far: …" (L2-016 criterion 6), `commitments` "{n} plan saved" or "{n} plans saved".
5. Given the `faith` group, when it renders, then "Skip this question" (ghost) is offered beside "Continue"; activating it stores no faith and shows the next group.
6. Given a group arrives by Continue or Back, when it renders, then its heading takes focus and the page is at the top.
7. Given "Continue" is busy, when the save is in flight, then the label is "Saving…" and the button, the skip button and Back do not act.

</details>

<details>
<summary>L2-226: Setup layout across screen sizes · Implemented</summary>

1. Given XS and SM, when a group renders, then it is one column with a 20 px margin under a single header row: Back, the progress bar, "{n}/{m}" and Privacy. Back is the arrow alone and Privacy the shield alone, each in a 44 × 44 px target 12 px from the edge. The wordmark does not show, so the question starts in the top tenth of the screen.
2. Given MD, when a group renders, then the margins are 40 px, Back and Privacy show their words, and the heading is 40 px. From MD up, the content block is centred vertically in the space between the header and the footer when it is shorter than that space.
3. Given LG or wider, when a group renders, then the split view of L2-009 criterion 2 shows, the progress bar and its count leave the header, Privacy sits at the far right of it, and the right pane holds the content block at up to 880 px from a 56 px margin. The heading, the lead and other reading text stop at 36 rem. The answers take the whole block.
4. Given XL, when `children` renders, then its two-pane layout of L2-016 criterion 7 shows; given XL, when `commitments` renders, then its list and its form sit side by side (L2-025).
5. Given 320 px wide, when any group renders, then nothing scrolls sideways and no button or label is cut off.
6. Given a group is taller than the screen, when the visitor scrolls, then the header and the footer stay in place and only the content scrolls.
7. Given a group has a lead, when it renders, then the lead sits under the heading, 8 px below it and 12 px from MD, and the answers start 24 px below the lead and 36 px from MD. Every group has the same distances.
8. Given any group, when "Privacy" is activated, then the dialog "Your family’s privacy" says that anyone using this browser can see the answers, that a cookie connects the browser to them and that only a rough location is kept. It offers "Delete everything" (L2-071) and "Cancel". Closing it returns focus to "Privacy" and changes no answer.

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

<details>
<summary>L2-231: Setup accessibility · Implemented</summary>

1. Given "Who's at home?", the cars and the faith choices, when they render, then each is a `radiogroup` (or native radios) with a visible legend or name, one tab stop, arrow keys moving the choice, and Space or a click selecting it. However quickly two keys or clicks follow each other, the last one is the answer.
2. Given a child card summary, when it renders, then it is a button with `aria-expanded` and `aria-controls` for its form; the form of a closed card is not in the tab order.
3. Given the age stepper, when it renders, then its field has an accessible name from the label, its buttons have the names of L2-014, and the value is announced when it changes by a button.
4. Given the interest count and the footer note, when they change, then they are announced politely and not repeated.
5. Given a message of L2-224, when it shows, then it is read once and the field is `aria-invalid`.
6. Given the progress bar, when it is read, then it is a `progressbar` with `aria-valuemin`, `aria-valuemax` and `aria-valuenow`, and the aside list marks the current group `aria-current="step"` and each done group with the hidden text "(done)".
7. Given each control, when it is measured, then it is at least 44 × 44 px (the age buttons 44 × 48), and text and icons meet 4.5:1 and 3:1 in light and dark (L2-089).
8. Given a keyboard, when Tab is pressed through a group, then the order is Back, Privacy, the fields in reading order, "Add another child" or the skip button, and "Continue".
9. Given reduced motion, when a card opens or the slider moves, then nothing animates.
10. Given axe runs on every group in every state in light and dark at 360, 768 and 1280 px, then there are zero serious or critical violations.

</details>

## Diagrams

### System context

The visitor answers related questions together.

![System context — Fill in a grouped form](diagrams/c4-context.png)

### Containers

One request saves one group; the database row changes only when the whole group is valid.

![Containers — Fill in a grouped form](diagrams/c4-container.png)

### Components

`Wizard`, `SetupGroup` and `Plans` send grouped objects through `FamilyClient`. `OnboardingShell` shows progress, Back and the Privacy the app supplies.

![Components — Fill in a grouped form](diagrams/c4-component.png)

### Class structure

The browser and the server share one rule set per group.

![Class structure — Fill in a grouped form](diagrams/class-structure.png)

### Behaviour — Validate and continue

For people and driving, a local error stops the request. A server rejection returns field keys and leaves the saved household intact.

![Behaviour — Validate and continue — Fill in a grouped form](diagrams/sequence-validate-and-continue.png)
