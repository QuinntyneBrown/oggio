# Adapt layouts across viewports

## Overview

The same tasks remain reachable on a narrow phone, a tablet and a wide desktop. Available CSS width determines layout, including under zoom.

## Description

CSS media queries choose the layout. `ViewportRules` in the diagrams stands for those queries. They live beside each component and share five widths:

| Class | From | What changes |
|---|---|---|
| XS | 0 | One column, bottom tabs, pinned full-width question action |
| SM | 576 px | Home choices pair up and setup's headings grow to 32 px |
| MD | 768 px | The top navigation replaces the tabs. Question buttons sit side by side, Back and Privacy show their words, and a short question sits in the middle of the screen. |
| LG | 992 px | Setup gains a section panel. Each pick card puts its image at the left. |
| XL | 1200 px | The content stays within its maximum width |

Flexible tracks, wrapping labels and safe-area offsets keep controls available at 320 px and 200% zoom.

### Setup on a phone

`OnboardingShell` draws the question in one column with 20 px margins. The section panel is hidden and a progress bar takes its place. One header row holds Back, the bar, the count and Privacy. There is no wordmark on it, so the question starts at the top of the screen. Back is an arrow with the accessible name "Back to the previous question". On the first question it returns to Welcome. Privacy is a shield that opens what Oggio keeps.

`Footer` holds the main action at the full width of the column. It is `position: sticky` on the bottom edge, so the action stays in view while a long question scrolls. The bar covers the safe area, and its last button ends above it. When the visible height is under 480 px, as with the on-screen keyboard, the footer returns to the page flow. `keepTypingInView` then scrolls the active field into the space that remains.

`RadioGroup` draws the household choices as cards in `.option-grid`. The grid has one column below 576 px and two from there. The choices are native radios, so Tab enters the group once and the arrow keys move the selection in reading order in both layouts.

### Tabs, messages and the safe area

Some phones reserve a strip at the bottom edge for the home bar. The browser reports its height as `env(safe-area-inset-bottom)`, which is 0 elsewhere. Everything fixed to the bottom adds it:

| Element below 768 px | Position |
|---|---|
| Tab bar | On the bottom edge. The links end above the safe area. Labels are 11 px. |
| Message on a tab | 96 px plus the safe area, above the bar |
| End of the page | 48 px above the bar |

The page must also scroll far enough to show the last action above an open message. While a message is open and an action has keyboard focus, Today and Plans add space at the end of the page. `scroll-padding-bottom` then brings the focused action into the visible part.

### Long choices on narrow phones

A select cuts off a chosen name that does not fit, without a sign. On [Explore](../../explore/find-events/README.md) the area list takes the whole column below 576 px, so the longest area name fits at 320 px.

### Desktop columns

| Screen from 992 px | Columns |
|---|---|
| Setup | The section panel takes 38% of the window, up to 520 px. It reaches that limit at 1368 px. The question beside it starts 56 px in and takes up to 880 px. |
| Today | The lead pick spans eight of twelve columns and the side column spans four, with 32 px gutters. |
| Ahead | The days span eight of twelve columns. The chosen day and “How sure?” share the other four. |

`setupProgress` lists only the sections that apply, so one person sees five and a family with a partner and children sees seven. Each section is completed, current or upcoming. "5 of 7" beside the question is the number of the current section in that list. Below 992 px a progress bar based on the number of questions replaces both.

`.today-grid` has two tracks in place of twelve. The first is exactly as wide as eight columns and the seven gutters between them, and the second takes the rest. A quiet day uses the same tracks. With enlarged text the grid stays in one column until it is at least 41rem wide.

### Welcome

| Width | Photo frame | Returning visitor heading |
|---|---|---|
| Below 576 px | 4:3 | 30 px |
| From 576 px | 16:9 | 30 px |
| From 768 px | 16:9 | 44 px |
| From 992 px | 21:9 | 44 px |
| From 1200 px | 21:9 | 52 px |

The photo fills its frame with `object-fit: cover`, so the crop changes and the picture keeps its proportions. `.landing__inner` is centred and stops growing at 1280 px, including its side padding.

A returning visitor sees the heading and the saved question above the photo. "Carry on" and "Start over" sit in the pinned bar below 768 px and in the top bar from 576 px. "Carry on" also appears beside the event details from 768 px. The heading wraps a long name, which moves the photo down and leaves the actions in place.

After a deletion, the message sits above the pinned bar and covers the end of the page. While it is open, `--message-room` adds space below the last link so it can scroll clear. Below 768 px this applies to touch and keyboard. On wider screens it applies to the keyboard alone, so the scrollbar does not come and go.

At 200% zoom a 1280 px window lays out as 640 px, so the phone layout with the top actions applies.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) |
| Setup · About you | [default](../../../mocks/pages/setup-about/default.html) |
| Today | [edge](../../../mocks/pages/today/edge.html) |
| Household | [edge](../../../mocks/pages/household/edge.html) |
| Plan message | [stacked](../../../mocks/notifications/plan-toast/stacked.html) |

**Implementation references** — [explore-reflow.spec.ts](../../../../frontend/e2e/specs/explore-reflow.spec.ts) · [search-reflow.spec.ts](../../../../frontend/e2e/specs/search-reflow.spec.ts) · [ahead-reflow.spec.ts](../../../../frontend/e2e/specs/ahead-reflow.spec.ts) · [setup-choice-reflow.spec.ts](../../../../frontend/e2e/specs/setup-choice-reflow.spec.ts) · [setup-text-reflow.spec.ts](../../../../frontend/e2e/specs/setup-text-reflow.spec.ts) · [welcome-reflow.spec.ts](../../../../frontend/e2e/specs/welcome-reflow.spec.ts) · [welcome.scss](../../../../frontend/projects/oggio/src/app/welcome/welcome.scss) · [container-grid-stack.scss](../../../../frontend/projects/components/src/lib/container-grid-stack/container-grid-stack.scss) · [household.ts](../../../../frontend/projects/api/src/lib/household.ts) · [bottom-navigation.scss](../../../../frontend/projects/components/src/lib/bottom-navigation/bottom-navigation.scss) · [styles.scss](../../../../frontend/projects/oggio/src/styles.scss) · [onboarding-shell.scss](../../../../frontend/projects/components/src/lib/onboarding-shell/onboarding-shell.scss) · [footer.ts](../../../../frontend/projects/components/src/lib/footer/footer.ts) · [radio-group.scss](../../../../frontend/projects/components/src/lib/radio-group/radio-group.scss) · [keep-typing-in-view.ts](../../../../frontend/projects/oggio/src/app/keep-typing-in-view.ts) · [app.ts](../../../../frontend/projects/oggio/src/app/app.ts) · [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts)

**Acceptance tests** — [space-setup.spec.ts](../../../../frontend/e2e/specs/space-setup.spec.ts) · [safe-area.spec.ts](../../../../frontend/e2e/specs/safe-area.spec.ts) · [space-tabs.spec.ts](../../../../frontend/e2e/specs/space-tabs.spec.ts) · [space-welcome.spec.ts](../../../../frontend/e2e/specs/space-welcome.spec.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-082`](../../../specs/L2.md#l2-082-xs-and-sm-layout) | `L1-019` | Given XS (360 × 780), when a question renders, then it is a single column with a sticky footer holding a full-width main button, and the Back control shows only an arrow. |
| [`L2-083`](../../../specs/L2.md#l2-083-md-layout) | `L1-019` | Given MD (800 px), when Welcome renders, then the featured event details and primary action sit side by side below the photo. |
| [`L2-084`](../../../specs/L2.md#l2-084-lg-and-xl-layout) | `L1-019` | Given LG (1024 px), when a question renders, then the split view of L2-009 criterion 2 applies. |
| [`L2-085`](../../../specs/L2.md#l2-085-reflow) | `L1-019` | Given a 320 px wide viewport, when any screen and state renders, then there is no horizontal scrolling and no clipped content. |

<details>
<summary>L2-082: XS and SM layout · Implemented</summary>

1. Given XS (360 × 780), when a question renders, then it is a single column with a sticky footer holding a full-width main button, and the Back control shows only an arrow named "Back to the previous question". While the on-screen keyboard is open, the footer scrolls with the page so that it does not cover the answer.
2. Given XS on an app tab, when it renders, then a bottom tab bar (11 px labels) respects `env(safe-area-inset-bottom)`, and messages sit 96 px above the bottom, plus the safe area. Each tab leaves 48 px between the end of its content and the bar. A message covers neither the bar nor the action in focus.
3. Given SM (600 px), when `home` renders, then its options use two columns. They start at 576 px.

</details>

<details>
<summary>L2-083: MD layout · Implemented</summary>

1. Given MD (800 px), when Welcome renders, then the featured event details and primary action ("Find events" or "Carry on") sit side by side below the photo and the sticky mobile footer is hidden.
2. Given MD, when a question footer renders, then the buttons sit side by side, each at least 220 px wide, and Back shows the word "Back".
3. Given MD, when any app tab renders, then a left sidebar (224 px, 256 px from XL) replaces the bottom bar. It shows the wordmark, the tabs and "{name}'s household · {place}".
4. Given MD, when a message appears, then it sits 32 px from the bottom (40 px on Welcome) and is at most 448 px wide.

</details>

<details>
<summary>L2-084: LG and XL layout · Implemented</summary>

1. Given LG (1024 px), when a question renders, then the split view of L2-009 criterion 2 applies.
2. Given LG, when Today renders, then a 12-column grid with 32 px gutters gives the lead pick 8 columns and the side column 4.
3. Given LG (1024 px) and XL (1280 px), when Welcome renders, then the featured event photo uses a 21:9 aspect ratio inside a 1280 px max-width container; in the resume state, the "Welcome back" heading is 30 px below MD, 44 px from MD, and 52 px from XL. A long name wraps, and both resume actions stay in view.

</details>

<details>
<summary>L2-085: Reflow · Implemented</summary>

1. Given a 320 px wide viewport, when any screen and state renders, then there is no horizontal scrolling and no clipped content.
2. Given 200% browser zoom at 1280 px, when any screen renders, then all content and functions remain available.

</details>

## Diagrams

### System context

Oggio adapts the navigation and question layout to available space.

![System context — Adapt layouts across viewports](diagrams/c4-context.png)

### Containers

The layout runs entirely in the browser.

![Containers — Adapt layouts across viewports](diagrams/c4-container.png)

### Components

`OnboardingShell` and `App` apply the same widths to different navigation patterns.

![Components — Adapt layouts across viewports](diagrams/c4-component.png)

### Class structure

The layout rules change presentation while the same controls retain their state.

![Class structure — Adapt layouts across viewports](diagrams/class-structure.png)

### Behaviour — Reflow setup

The same form keeps its draft when the viewport crosses a breakpoint.

![Behaviour — Reflow setup — Adapt layouts across viewports](diagrams/sequence-reflow-setup.png)

### Behaviour — Reflow the shell

A narrow viewport moves navigation below the content while retaining the active route.

![Behaviour — Reflow the shell — Adapt layouts across viewports](diagrams/sequence-reflow-the-shell.png)
