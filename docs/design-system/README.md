# Oggio design system

Extracted from [docs/mocks](../mocks/README.md) on 13 December 2026. Open [index.html](index.html) locally.

## Foundations

| Page | Covers |
|---|---|
| [Color](foundations/color.html) | Cream paper, ink actions and a sun-coloured dot, in light and dark. |
| [Typography](foundations/typography.html) | Fredoka for the brand and headings, DM Sans for everything read. |
| [Spacing](foundations/spacing.html) | A 4px scale with half steps for tight pairs. |
| [Layout](foundations/layout.html) | One readable column, three shells and four breakpoints. |
| [Elevation](foundations/elevation.html) | Mostly flat paper: borders separate, shadows are for things that float. |
| [Shape](foundations/shape.html) | Round and soft: pill controls, generous cards, soft inputs. |
| [Motion](foundations/motion.html) | Short, soft ease-out; nothing moves that does not explain something. |
| [Iconography](foundations/iconography.html) | Outline icons on a 24-unit grid, drawn in the text colour. |
| [Theming](foundations/theming.html) | One set of roles, two themes, system preference respected. |
| [Responsive](foundations/responsive.html) | Mobile first: each breakpoint only adds. |
| [Accessibility](foundations/accessibility.html) | WCAG 2.2 AA is the floor, not a feature. |
| [Content](foundations/content.html) | Plain, warm and specific: one good thing, and why it suits you. |

## Components

| Component | Group | Variants | States | Source mocks |
|---|---|---|---|---|
| [Button](components/button.html) | Actions | Primary, Secondary, Ghost, Link, Danger, Quiet danger, Icon | Default, Hover, Focus, Active, Disabled, Loading | pages/welcome/default, pages/setup-name/submitting, pages/household/default |

## Patterns

| Pattern | Covers |
|---|---|
| [Forms](patterns/forms.html) | One question at a time in setup, one short sheet for a plan. Validation on submit, answers never lost. |
| [Feedback and loading](patterns/feedback.html) | Say what is happening next to where it happens: skeletons while reading, a busy button while writing, a toast once it is done. |
| [Empty and error states](patterns/empty-states.html) | Nothing to show is a normal day, not a failure. A failure says what is safe and how to try again. |
| [Navigation and page structure](patterns/navigation.html) | Four destinations, a rail on wide screens and tabs on phones. Setup is a straight line with Back. |
| [Dialogs and overlays](patterns/dialogs.html) | A dialog for a short task or a confirmation: a bottom sheet on phones, centred from tablet up. |
| [Data tables and lists](patterns/tables.html) | Oggio shows its data as short lists: plan rows by week and a row per day ahead. |
| [Notifications](patterns/notifications.html) | Toasts confirm what just happened. A banner slot is reserved for lasting conditions; no mock uses it yet. |
| [Content and tone](patterns/content.html) | Warm, plain and honest: short sentences, real reasons, no filler and no hype. |

## Tokens

- `tokens/tokens.css` is the source of truth; `tokens/tokens.json` is the DTCG export; `tokens/contrast-pairs.json` lists the checked pairs.
- `assets/components.css` is the product stylesheet. `assets/ds.css` and `assets/ds.js` only style these pages.

## Changing the system

Edit `tokens/tokens.css`, `assets/components.css` or `src/specs/`, then:

```sh
python docs/design-system/src/build.py
python .claude/skills/extracting-design-systems/scripts/tokens_to_json.py docs/design-system/tokens/tokens.css
python .claude/skills/extracting-design-systems/scripts/check_contrast.py docs/design-system/tokens/tokens.css
python .claude/skills/extracting-design-systems/scripts/check_design_system.py docs/design-system
```

The HTML pages and this README are generated; do not edit them by hand. The mocks link the tokens and components directly.

## Drift found in the mocks

| Mock | Issue | Resolution |
|---|---|---|
| Every page below 576px | `@media (min-width: 36rem) { .event …` in `ui.css` was never closed, so household rows, plan rows, month calendar, sheet and toast styling and the welcome additions applied only from 576px. | Brace closed. Phone layouts now match the intended design. |
| setup-travel/submitting | The disabled slider looked enabled. | Disabled style (45% opacity). |
| today/loading | (Caught while porting) `.only-md` must come after component display rules. | Utilities live at the end of `components.css`. |
| none | `.input--sm` and `--lg`, `.dialog__panel--lg` and `.skeleton--circle` were overridden by later rules and did nothing. | Modifiers now follow their base rule. |
| none | `.select` lost the padding that keeps text clear of its arrow. | Restored. |
| none | `.btn--lg` renders the same as the default button since buttons became 48px. | Kept as a marker for the page's main action. |
| none | Primary tints were `color-mix()` in component CSS. | Tokens `--color-bg-rail`, `-rail-hover`, `-row-hover`, `-bar`. |
| several | Literal sizes (15px copy, wordmark and welcome title sizes, column widths). | Type, size and layout tokens. |
| none | The two dark blocks differed: the system-preference block missed brand, solid-status and shadow overrides. | Identical blocks. |

## Verification

Run on 13 December 2026:

- `check_mocks.py docs/mocks`: 26 screens, 128 mocks, 0 errors.
- Mock screenshots (128 mocks × 360, 768, 1280 px × light, dark) compared pixel by pixel with the old CSS plus the closing brace: only the six `setup-travel/submitting` shots differ (the disabled slider).
- `check_contrast.py`: every pair passes in both themes.
- `check_design_system.py`: see the pull request for the result.
- The documentation pages have not been reviewed visually yet.

## Known limits

- Only the components and patterns listed above are documented. `components.css` styles all of them, but the remaining pages are still to be written.

- Fonts are named, not shipped; system stacks stand in.
- `select`, `switch`, `table`, `menu`, `tabs`, `breadcrumb`, `pagination`, `tooltip` and `drawer` are core-set components no mock uses yet.
- The Angular app in `frontend/` has not adopted these styles.
