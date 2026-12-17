# Apply branding and themes

## Overview

Oggio’s theme assigns shared colours, type and motion to controls and surfaces. Light and dark use the values of the Magic Patterns design, [Landing](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=t8ymyYvk2meX5LnaXSSFqF) and its [Logo sheet](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=jhBR55dnnvfGLzNH8QMZoL). The wordmark uses a ring and dot for its final letter.

## Description

`tokens.css` in the design system is the source of every colour. The component library loads it, and the mocks use the same file. `tokens.scss` gives the app its shorter names, each of which refers to the palette:

| Specification | Palette token | App name |
|---|---|---|
| cream | `--palette-cream` | `--cream` |
| paper | `--palette-paper` | `--soft` |
| card | `--palette-card` | `--paper` |
| line | `--palette-line` | `--line` |
| ink, ink-soft, ink-faint | `--palette-ink`, `-soft`, `-faint` | `--ink`, `--muted`, `--faint` |
| sun, sun-deep, sun-wash | `--palette-sun`, `-deep`, `-wash` | `--sun`, `--sun-deep`, `--sun-wash` |
| leaf, leaf-wash | `--palette-leaf`, `-wash` | `--leaf`, `--leaf-wash` |
| danger, danger-wash | `--palette-danger`, `-wash` | `--error`, `--danger-wash` |

The app's `--paper` is the card colour. Each app name holds a light and a dark value, so `--sun` is violet by day and lavender by night. The pink sun in the landscape illustration is `--art-sun`, which is separate from `--sun`.

Both apps bundle the variable fonts Fredoka and DM Sans with `font-display: swap`. Every heading, the wordmark and the date numerals use Fredoka at 500 or 600. A heading styled as a small label, such as "Coming up", also uses Fredoka. Other text uses DM Sans at 400, 500 or 600.

The setup shell sets each question in the `--text-question` token. `tokens.css` changes that token at three breakpoints:

| Width | Question heading |
|---|---|
| Below 36rem (576 px) | 28 px |
| 36rem to 48rem (576 to 767 px) | 32 px |
| 48rem to 75rem (768 to 1199 px) | 40 px |
| From 75rem (1200 px) | 44 px |

An edit from Household has its own page and title. The heading has no fixed height. A long question, such as one that repeats a long name, wraps and moves the answers down.

Every button style uses the `--text-button` token, which is DM Sans 600 at 15 px. A size changes the height and side padding. It never changes the label:

| Size | Height | Side padding | Use |
|---|---|---|---|
| Default and large | 48 px | 24 px | Main actions and dialogs |
| Small | 44 px | 16 px | Rows, cards and page headings |
| Icon only | 44 × 44 px | None | Close, menu and remove |
| Tile | 56 px | 24 px | Full-width choices, with 16 px corners in place of a pill |

`Button` and the links styled as buttons share these rules through `.btn`. The listing link uses `.pill`, which repeats them.

The system colour preference selects a complete palette unless the visitor picks one with the Appearance switch (L2-109). The app's names use `light-dark()`, and the design-system tokens change with `data-theme`. A choice sets one attribute: `data-theme="light"` or `"dark"` on the root overrides the preference, for both the design-system tokens and the app's own, and no attribute means Auto. `Appearance` holds the choice, sets the attribute and keeps Light or Dark in `localStorage['oggio.appearance']`. Deleting the household clears it. A small `appearance.js` in the document head applies a stored choice before first paint; it is a separate file because the content security policy (`script-src 'self'`) blocks inline scripts. `AppearanceSwitch` uses native radios, compact in the sidebar and setup panel and worded on Household. The logo's ring follows the colour of the letters, and its dot is hot pink in both themes. The icon retains the sun tile. The [component styles](../../../design-system/assets/components.css) supply pill controls and panel movement. The mock toolbar and theme shortcut serve review only; the switch in the mocks drives the same theme.

### Messages

`Alert` shows a message on a page or in a dialog. It is a soft box with 16 px corners and no edge. The `heading` input chooses between its two forms:

| | One line | With a heading |
|---|---|---|
| Room | 12 px above and below, 16 px at the sides | 16 px all round |
| Text | `--text-body-sm`, 14 px | `--text-body-compact`, 15 px, under a semibold heading |
| Icon | 16 px, 8 px before the text | 20 px, 12 px before the text |
| What can be done | Ends the line | Below the text |

An action at the end of a line keeps its 44 px target. Negative margins of 12 px keep the box as tall as its words.

| Tone | Colours | Icon | Role | Says |
|---|---|---|---|---|
| `danger` | `--color-danger-bg`, `--color-danger-fg` | Alert circle | `alert` | What failed, or what to correct |
| `warning` | `--color-warning-bg`, `--color-warning-fg` | None | `status` | Whose answers a save will remove |

The design has no amber. `--color-warning-bg` and `--color-warning-fg` are the violet wash and its text colour, so badges, notes and toasts that warn are violet too. In forced colours, where the wash disappears, each message has an outline.

### Pictures of the logo

A link preview, a phone's home screen and the README cannot use the stylesheet. `node tools/brand-pictures.mjs` draws their pictures from `tokens.css` and the bundled typefaces, with the same mark as `BrandMark`. Run it after changing a brand colour or the mark.

| Picture | Use | Drawing |
|---|---|---|
| `favicon.svg` | Browser tabs of both apps | Violet square with rounded corners, cream ring, ink dot |
| `apple-touch-icon.png` | Home screen and notifications | The same, with square corners that the phone rounds |
| `og-image.png` | Link previews of pages with no picture of their own | The wordmark, a line about Oggio and a large mark |
| `docs/assets/oggio.png`, `oggio-dark.png` | The README | The wordmark on a clear background |

The ring of the icon is smaller than the mark's, so it has room inside the square. Its numbers come from the design's Logo Sheet.

### Dark theme

`tokens.css` declares the dark values twice: under `data-theme="dark"` for an explicit choice, and under `prefers-color-scheme: dark` for Auto. CSS cannot share one block between an attribute and a media query. A test paints every `--color-*` token both ways and compares each result with the explicit block, so the two cannot drift apart.

| Part | Light | Dark |
|---|---|---|
| Logo ring | Ink `#002B80` | Ink at night `#F5F2FF` |
| Logo dot | Hot pink `#FF5DD8` | Hot pink `#FF5DD8` |
| Interface colours | Palette | A dark counterpart for each |
| Landscape illustration | Illustration palette | The same paint, with a darker sky, cloud and outline |

In dark, each surface is lighter than the one behind it. A card stands out from a panel, and a panel from the page, without a shadow:

| Surface | Token | Light | Dark | Used for |
|---|---|---|---|---|
| Page | `--color-bg-canvas` | `#F8F6FF` | `#001033` | The page, and sheets and dialogs through `--color-bg-surface-raised` |
| Panel | `--color-bg-subtle` | `#EFEBFC` | `#071A47` | Quiet panels, tracks and hover |
| Card | `--color-bg-surface` | `#FFFFFF` | `#0C2255` | Cards, fields, menus and the chosen segment of a switch |
| Wash | `--color-accent-subtle` | `#EEE3FF` | `#2A1D5E` | Avatars, the current tab and highlighted panels |

Two values differ from the design because its own are too faint to read or find. Small grey text (`--color-fg-subtle`) is `#5A6488` in light, where the design's `#6B7699` has a contrast of 4.2:1 on the page. The edges of controls are darker than the lines between rows in light and lighter than them in dark, as [Contrast as drawn](#contrast-as-drawn) explains.

`contrast-pairs.json` lists the text, edge and indicator pairs that components use, each with a 4.5:1 or 3:1 minimum. The same test measures each pair as the browser paints it in both themes. Both apps run it.

### Motion

Entrances share the easing `cubic-bezier(0.23, 1, 0.32, 1)`:

| Element | Movement | Duration |
|---|---|---|
| Message | Slides up 16 px and fades in | 220 ms |
| Menu and Admin account panel | Grow from 96% and fade in | 220 ms |
| Dialog below 768 px | Slides up 16 px and fades in | 260 ms |
| Dialog from 768 px | Grows from 96% and fades in | 260 ms |

With `prefers-reduced-motion: reduce`, `_system.scss` turns off every animation and transition. Each element appears at once in its final place. Card and photo hover effects apply their movement only when motion is allowed. Native dialogs and popovers manage focus, so opening, closing and the return of focus never wait for an animation.

`BrandTokens` in the diagrams stands for the two token files.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) |
| Setup · About you | [default](../../../mocks/pages/setup-about/default.html) |
| Today | [default](../../../mocks/pages/today/default.html) |
| Household | [default](../../../mocks/pages/household/default.html) |
| Add or change a plan | [default](../../../mocks/dialogs/plan-editor/default.html) |
| Plan message | [success](../../../mocks/notifications/plan-toast/success.html) |

**Implementation references** — [app.ts](../../../../frontend/projects/oggio/src/app/app.ts) · [tokens.css](../../../design-system/tokens/tokens.css) · [tokens.scss](../../../../frontend/projects/components/src/tokens.scss) · [appearance.ts](../../../../frontend/projects/components/src/lib/appearance/appearance.ts) · [header.ts](../../../../frontend/projects/components/src/lib/header/header.ts) · [alert.ts](../../../../frontend/projects/components/src/lib/alert/alert.ts)

**Acceptance tests** — [branding.spec.ts](../../../../frontend/e2e/specs/branding.spec.ts) · [brand-pictures.spec.ts](../../../../frontend/e2e/specs/brand-pictures.spec.ts) · [question-heading.spec.ts](../../../../frontend/e2e/specs/question-heading.spec.ts) · [button-sizes.spec.ts](../../../../frontend/e2e/specs/button-sizes.spec.ts) · [messages.spec.ts](../../../../frontend/e2e/specs/messages.spec.ts) · [admin-messages.spec.ts](../../../../frontend/e2e/specs/admin-messages.spec.ts) · [admin-buttons.spec.ts](../../../../frontend/e2e/specs/admin-buttons.spec.ts) · [admin-type.spec.ts](../../../../frontend/e2e/specs/admin-type.spec.ts) · [dark-theme.spec.ts](../../../../frontend/e2e/specs/dark-theme.spec.ts) · [admin-dark.spec.ts](../../../../frontend/e2e/specs/admin-dark.spec.ts) · [motion.spec.ts](../../../../frontend/e2e/specs/motion.spec.ts) · [admin-motion.spec.ts](../../../../frontend/e2e/specs/admin-motion.spec.ts) · [appearance.spec.ts](../../../../frontend/e2e/specs/appearance.spec.ts)

### Contrast as drawn

Two kinds of line share the pale border colour in the light theme and part ways in the dark one:

| Token | Use | Dark theme |
|---|---|---|
| `--color-border-default` | Rules, cards and other decoration | Quiet, below 3:1 |
| `--color-border-control` | Buttons, chips, option cards, calendar days and switches | `--palette-night-edge`, at least 3:1 |
| `--color-border-strong` | Fields | At least 3:1 in both themes |

`--color-danger-border-control` does the same for quiet delete buttons. The contrast tests read the colours the browser resolved on each screen, blend any transparency, and compare every piece of text and every control with what is behind it.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-078`](../../../specs/L2.md#l2-078-brand-tokens-and-type) | `L1-018` | The light theme shall resolve each brand token to its specified value. Headings, the wordmark and brand numerals shall use Fredoka 500 or 600. Body text shall use DM Sans 400, 500 or 600 with `font-display: swap`. |
| [`L2-079`](../../../specs/L2.md#l2-079-logo-and-icon) | `L1-018` | Given any header, when rendered, then the wordmark reads "oggi" followed by a ring-and-dot mark in place of the final "o" (a ring in the colour of the letters and a hot pink dot), with the accessible name "Oggio". |
| [`L2-080`](../../../specs/L2.md#l2-080-dark-theme) | `L1-018` | Given `prefers-color-scheme: dark`, when any screen renders, then every brand token resolves to a dark counterpart and `color-scheme` is `dark`. |
| [`L2-081`](../../../specs/L2.md#l2-081-motion) | `L1-018` | Messages, panels, menus and dialogs shall ease in over 220 to 260 ms with `cubic-bezier(0.23, 1, 0.32, 1)`. With reduced motion, only opacity may change. |
| [`L2-109`](../../../specs/L2.md#l2-109-appearance-switch) | `L1-018` | Given Light or Dark is chosen, when any screen renders, then every brand token resolves to that theme and `color-scheme` matches it, whatever the device preference. |

<details>
<summary>L2-078: Brand tokens and type · Implemented</summary>

1. Given the light theme, when the stylesheet is inspected, then the [palette tokens](../../../design-system/tokens/tokens.css) resolve to the design's navy-and-violet values, and the app's own colour names refer to them: cream `#F8F6FF`, paper `#EFEBFC`, card `#FFFFFF`, line `#E0DAF3`, ink `#002B80`, ink-soft `#46557E`, ink-faint `#9AA0BB`, sun `#7E2EE9`, sun-deep `#6519C9`, sun-wash `#EEE3FF`, leaf `#127A45`, leaf-wash `#DCF8E3`, danger `#B3261E`, danger-wash `#F9DEDB`. Hot pink `#FF5DD8` is for drawings and marks, never for text.
2. Given headings, the wordmark and brand numerals, when rendered, then they use Fredoka 500/600. Body text uses DM Sans 400/500/600 with `font-display: swap`.
3. Given a primary, accent, secondary, ghost or danger button, when rendered, then it is pill-shaped, at least 48 px tall (44 px for small and icon-only variants) and uses 15 px semibold text at every size.
4. Given the question headings of setup, when rendered, then they are 28 px at XS, 32 px at SM, 40 px from MD and 44 px from XL. A long question wraps in full without covering its answers.
5. Given the titles of Ahead, Household, Plans, Personalisation, My Account and Share, when rendered, then their line height is 1.25 and their letters have normal spacing. They are 32 px (30 px on My Account and Share), 42 px from MD (40 px on Share) and, on Ahead, Household, Plans and My Account, 52 px from XL. The section headings on these pages have normal letter spacing too.
6. Given a message on a page or in a dialog, when rendered, then it is a soft box with corners of 16 px, no edge and no shadow: danger on danger-wash for a failure, sun-deep on sun-wash for a warning. One line has 12 px of room above and below it, 16 px at its sides, 14 px text and a 16 px icon, and what can be done about it ends the line. A message with a heading has 16 px of room all round, 15 px text under a semibold heading and a 20 px icon, and what can be done about it comes below. The notice that answers will be removed (L2-229 criterion 8) has no icon.
7. Given any other warning, such as a label, a line under a button or a toast, when rendered, then it is in the same violet, with an icon or a label’s tint. Nothing is amber in either theme.

</details>

<details>
<summary>L2-079: Logo and icon · Implemented</summary>

1. Given any header, when rendered, then the wordmark reads "oggi" followed by a ring-and-dot mark in place of the final "o" (a ring in the colour of the letters and a hot pink dot), with the accessible name "Oggio".
2. Given the app icon and favicon, when inspected, then they are a sun rounded square with a cream ring and an ink dot, legible at 20, 32 and 48 px.
3. Given the pictures of the logo, when inspected, then the iPhone icon (180 × 180 px, square because the phone rounds it) matches the app icon, and the link preview (1200 × 630 px) and the README's logo have the wordmark's colours, with a hot pink dot.

</details>

<details>
<summary>L2-080: Dark theme · Implemented</summary>

1. Given `prefers-color-scheme: dark` with the appearance on Auto, or Dark chosen (L2-109), when any screen renders, then every brand token resolves to a dark counterpart and `color-scheme` is `dark`: cream `#001033`, paper `#071A47`, card `#0C2255`, line `#1D3570`, ink `#F5F2FF`, ink-soft `#B4BEDD`, sun `#DCB7FF`, sun-deep `#E8CFFF`, sun-wash `#2A1D5E`, leaf `#54FA77`, leaf-wash `#0B3A3A`, danger `#FF8C8C`, danger-wash `#3D1433`. A card is lighter than the panel around it, and a panel is lighter than the page.
2. Given the dark theme, when contrast is measured, then body text is at least 4.5:1 and large text and UI component boundaries are at least 3:1. A boundary is the border or fill that shows where a control is. Disabled controls are exempt.
3. Given the dark theme, when the logo renders, then the ring has the light colour of the letters and the dot stays hot pink.

</details>

<details>
<summary>L2-081: Motion · Implemented</summary>

1. Given messages, panels, menus and dialogs, when they appear, then they animate with easing `cubic-bezier(0.23, 1, 0.32, 1)` in 0.22 s to 0.26 s.
2. Given `prefers-reduced-motion: reduce`, when any of them appears, then only opacity may change. Hover effects do not move or resize content. Opening, closing and returning focus work the same way.

</details>

<details>
<summary>L2-109: Appearance switch · Implemented</summary>

1. Given any app tab from MD, when rendered, then the page footer holds an icon-only switch beside the household line (L2-239; it was in the sidebar). Given a setup question from LG, then the side panel holds it beside the wordmark. Given Household at any width, then an "Appearance" section above "Your data" holds a switch with words, full width on XS, with the text "Auto follows this device’s setting."
2. Given Light or Dark is chosen, when any screen renders, then every brand token resolves to that theme and `color-scheme` matches it, whatever the device preference.
3. Given Auto, which is the default, when the device preference changes, then the screen follows it without a reload.
4. Given a choice of Light or Dark, when the page is reloaded, then the choice is read from `localStorage['oggio.appearance']` and applied before first paint. Auto stores nothing. Blocked storage leaves Auto in place without an error.
5. Given the switch, when read by assistive technology, then it is a radio group named "Appearance" with radios "Light", "Dark" and "Auto", operable with Tab and the arrow keys. The icon-only Auto radio has the tooltip "Match this device".
6. Given Delete everything succeeds, when Welcome shows, then `oggio.appearance` is removed and the appearance is Auto.
7. Given either theme, when axe runs on a screen with the switch, then there are zero violations.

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

### Behaviour — Choose an appearance

A choice sets the root attribute and is remembered; the next visit applies it before first paint.

![Behaviour — Choose an appearance — Apply branding and themes](diagrams/sequence-choose-an-appearance.png)

### Behaviour — Respect reduced motion

Reduced motion shows the dialog in its final place without movement.

![Behaviour — Respect reduced motion — Apply branding and themes](diagrams/sequence-respect-reduced-motion.png)
