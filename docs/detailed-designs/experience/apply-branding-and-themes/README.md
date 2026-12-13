# Apply branding and themes

## Overview

Oggio’s theme assigns shared colours, type and motion to controls and surfaces. The wordmark uses a ring and dot for its final letter.

## Description

The current shared stylesheet uses Fraunces and Nunito. The target follows the [mock tokens](../../../mocks/assets/tokens.css) with Fredoka for headings and DM Sans for body text. Semantic aliases keep darker text colours available on pale surfaces. The header exposes a single accessible name.

The system colour preference selects a complete palette. The ring changes to cream in dark mode. The icon retains the sun tile. The [mock styles](../../../mocks/assets/ui.css) supply pill controls and panel movement. The mock toolbar and theme shortcut serve review only.

**Proposed design elements** — `BrandTokens`, `DialogFrame`.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) |
| Setup · First name | [default](../../../mocks/pages/setup-name/default.html) |
| Today | [default](../../../mocks/pages/today/default.html) |
| Add or change a plan | [default](../../../mocks/dialogs/plan-editor/default.html) |
| Plan message | [success](../../../mocks/notifications/plan-toast/success.html) |

**Implementation references** — [app.ts](../../../../frontend/projects/oggio/src/app/app.ts) · [tokens.scss](../../../../frontend/projects/components/src/tokens.scss) · [header.ts](../../../../frontend/projects/components/src/lib/header/header.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-078`](../../../specs/L2.md#l2-078-brand-tokens-and-type) | `L1-018` | Given the light theme, when the stylesheet is inspected, then these tokens exist with these values: cream #FBF4E8, paper #F3E9D7, card #FFFDF8, line #E6DAC4, ink #1E2B3C, ink-soft #5B6676, ink-faint #8A93A0, sun #F0603A, sun-deep #C9441F, sun-wash #FDE3D9, leaf #2F7A55, leaf-wash #DDEEE2, danger #B3261E, danger-wash #F9DEDB. |
| [`L2-079`](../../../specs/L2.md#l2-079-logo-and-icon) | `L1-018` | Given any header, when rendered, then the wordmark reads "oggi" followed by a ring-and-dot mark in place of the final "o" (ink ring, sun dot), with the accessible name "Oggio". |
| [`L2-080`](../../../specs/L2.md#l2-080-dark-theme) | `L1-018` | Given `prefers-color-scheme: dark`, when any screen renders, then every brand token resolves to a dark counterpart and `color-scheme` is `dark`. |
| [`L2-081`](../../../specs/L2.md#l2-081-motion) | `L1-018` | Given messages, panels and dialogs, when they appear, then they animate with easing `cubic-bezier(0.23, 1, 0.32, 1)` in 0.22 s to 0.26 s. |

<details>
<summary>L2-078: Brand tokens and type · Gap in the spec baseline</summary>

1. Given the light theme, when the stylesheet is inspected, then these tokens exist with these values: cream #FBF4E8, paper #F3E9D7, card #FFFDF8, line #E6DAC4, ink #1E2B3C, ink-soft #5B6676, ink-faint #8A93A0, sun #F0603A, sun-deep #C9441F, sun-wash #FDE3D9, leaf #2F7A55, leaf-wash #DDEEE2, danger #B3261E, danger-wash #F9DEDB.
2. Given headings, the wordmark and brand numerals, when rendered, then they use Fredoka 500/600. Body text uses DM Sans 400/500/600 with `font-display: swap`.
3. Given a primary, secondary, ghost or danger button, when rendered, then it is pill-shaped, at least 48 px tall and uses 15 px semibold text.
4. Given question headings, when rendered, then they are 30 px at XS, 40 px from MD and 46 px from XL.

</details>

<details>
<summary>L2-079: Logo and icon · Gap in the spec baseline</summary>

1. Given any header, when rendered, then the wordmark reads "oggi" followed by a ring-and-dot mark in place of the final "o" (ink ring, sun dot), with the accessible name "Oggio".
2. Given the app icon and favicon, when inspected, then they are a sun rounded square with a cream ring and an ink dot, legible at 20, 32 and 48 px.

</details>

<details>
<summary>L2-080: Dark theme · Partial in the spec baseline</summary>

1. Given `prefers-color-scheme: dark`, when any screen renders, then every brand token resolves to a dark counterpart and `color-scheme` is `dark`.
2. Given the dark theme, when contrast is measured, then body text is at least 4.5:1 and large text and UI component boundaries are at least 3:1.
3. Given the dark theme, when the logo renders, then the ring is cream and the dot is sun.

</details>

<details>
<summary>L2-081: Motion · Partial in the spec baseline</summary>

1. Given messages, panels and dialogs, when they appear, then they animate with easing `cubic-bezier(0.23, 1, 0.32, 1)` in 0.22 s to 0.26 s.
2. Given `prefers-reduced-motion: reduce`, when any of them appears, then only opacity changes.

</details>

## Diagrams

### System context

The interface follows the visitor’s colour and motion preferences.

![System context — Apply branding and themes](diagrams/c4-context.png)

### Containers

The feature spans the Angular application and browser services.

![Containers — Apply branding and themes](diagrams/c4-container.png)

### Components

`BrandTokens` maps platform preferences to colours and transitions shared by shell and modal controls.

![Components — Apply branding and themes](diagrams/c4-component.png)

### Class structure

Shared semantic tokens supply both header and dialog styling.

![Class structure — Apply branding and themes](diagrams/class-structure.png)

### Behaviour — Set the palette

The browser preference resolves semantic colours before drawing the wordmark.

![Behaviour — Set the palette — Apply branding and themes](diagrams/sequence-set-the-palette.png)

### Behaviour — Respect reduced motion

Reduced motion preserves the opacity transition and suppresses movement.

![Behaviour — Respect reduced motion — Apply branding and themes](diagrams/sequence-respect-reduced-motion.png)
