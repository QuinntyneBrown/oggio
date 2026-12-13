# Adapt layouts across viewports

## Overview

The same tasks remain reachable on a narrow phone, a tablet and a wide desktop. Available CSS width determines layout, including under zoom.

## Description

The proposed breakpoint rules follow the [shared mock layout](../../../mocks/assets/ui.css). Below 576 px setup stacks its controls. At 576 px home choices split. At 768 px the sidebar replaces tabs, the welcome illustration appears and question actions align horizontally.

At 992 px setup gains a 38% section panel capped at 520 px. Today uses eight and four columns. At 1200 px the rail reaches 256 px. Flexible tracks, wrapping labels and safe-area offsets keep controls available at 320 px and 200% zoom.

**Proposed design elements** — `ViewportRules`.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) |
| Setup · Who’s at home | [default](../../../mocks/pages/setup-home/default.html) |
| Today | [edge](../../../mocks/pages/today/edge.html) |
| Household | [edge](../../../mocks/pages/household/edge.html) |
| Plan message | [stacked](../../../mocks/notifications/plan-toast/stacked.html) |

**Implementation references** — [step-layout.ts](../../../../frontend/projects/components/src/lib/step-layout/step-layout.ts) · [app.ts](../../../../frontend/projects/oggio/src/app/app.ts) · [today.ts](../../../../frontend/projects/today/src/lib/today/today.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-082`](../../../specs/L2.md#l2-082-xs-and-sm-layout) | `L1-019` | Given XS (360 × 780), when a question renders, then it is a single column with a sticky footer holding a full-width main button, and the Back control shows only an arrow. |
| [`L2-083`](../../../specs/L2.md#l2-083-md-layout) | `L1-019` | Given MD (800 px), when Welcome renders, then it uses two columns. |
| [`L2-084`](../../../specs/L2.md#l2-084-lg-and-xl-layout) | `L1-019` | Given LG (1024 px), when a question renders, then the split view of L2-009 criterion 2 applies. |
| [`L2-085`](../../../specs/L2.md#l2-085-reflow) | `L1-019` | Given a 320 px wide viewport, when any screen and state renders, then there is no horizontal scrolling and no clipped content. |

<details>
<summary>L2-082: XS and SM layout · Partial in the spec baseline</summary>

1. Given XS (360 × 780), when a question renders, then it is a single column with a sticky footer holding a full-width main button, and the Back control shows only an arrow.
2. Given XS on an app tab, when it renders, then a bottom tab bar (11 px labels) respects `env(safe-area-inset-bottom)`, and messages sit 96 px above the bottom.
3. Given SM (600 px), when `home` renders, then its options use two columns.

</details>

<details>
<summary>L2-083: MD layout · Gap in the spec baseline</summary>

1. Given MD (800 px), when Welcome renders, then it uses two columns.
2. Given MD, when a question footer renders, then the buttons sit side by side, each at least 220 px wide, and Back shows the word "Back".
3. Given MD, when any app tab renders, then a left sidebar (224 px, 256 px from XL) replaces the bottom bar. It shows the wordmark, the tabs and "{name}'s household · {place}".
4. Given MD, when a message appears, then it sits 32 px from the bottom and is at most 448 px wide.

</details>

<details>
<summary>L2-084: LG and XL layout · Gap in the spec baseline</summary>

1. Given LG (1024 px), when a question renders, then the split view of L2-009 criterion 2 applies.
2. Given LG, when Today renders, then a 12-column grid gives the lead pick 8 columns and the side column 4.
3. Given XL (1280 px), when Welcome renders, then the heading is 64 px. It is 52 px at LG and 40 px below LG.

</details>

<details>
<summary>L2-085: Reflow · Partial in the spec baseline</summary>

1. Given a 320 px wide viewport, when any screen and state renders, then there is no horizontal scrolling and no clipped content.
2. Given 200% browser zoom at 1280 px, when any screen renders, then all content and functions remain available.

</details>

## Diagrams

### System context

Oggio adapts the navigation and question layout to available space.

![System context — Adapt layouts across viewports](diagrams/c4-context.png)

### Containers

The Oggio web app boundary contains `StepLayout`, `ViewportRules`, `App` and `Today`.

![Containers — Adapt layouts across viewports](diagrams/c4-container.png)

### Components

`StepLayout` and `App` apply the same viewport thresholds to different navigation patterns.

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
