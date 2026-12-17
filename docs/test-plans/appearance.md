# Appearance

Covers [L2-109](../specs/L2.md#l2-109-appearance-switch): the Light, Dark and Auto switch.

| Criterion | Check |
| --- | --- |
| 1. Placement and widths | [appearance.spec.ts](../../frontend/e2e/specs/appearance.spec.ts): sidebar, setup panel, Household, 320 to 1280 px |
| 2–3. Override and Auto | appearance.spec.ts: chosen theme beats the device; Auto follows it live |
| 4. Remembered before first paint | appearance.spec.ts with the app bundle blocked |
| 5. Radio group | Arrow keys in appearance.spec.ts |
| 6. Erased with the household | appearance.spec.ts |
| 7. Axe in both themes | appearance.spec.ts on Today, Household and setup; the component catalog |

The colours themselves are checked for [light](../../frontend/e2e/specs/branding.spec.ts) and [dark](../../frontend/e2e/specs/dark-theme.spec.ts) against the design's values ([L2-078](../specs/L2.md#l2-078-brand-tokens-and-type), [L2-080](../specs/L2.md#l2-080-dark-theme)). To review them by eye, compare Today in [light](appearance/today-light.png) and [dark](appearance/today-dark.png), then [a sheet over Plans](appearance/plan-dark.png). In dark, a panel is lighter than the page, a card or field is lighter than the panel, and a sheet has the page's colour.

Messages take their size and colours from L2-078 criteria 6 and 7. [messages.spec.ts](../../frontend/e2e/specs/messages.spec.ts) and [admin-messages.spec.ts](../../frontend/e2e/specs/admin-messages.spec.ts) measure one of each kind in both themes. To review them by eye, see [six messages in light and dark](appearance/messages.png). Failures are red, warnings are violet, and nothing is amber.

Run from `frontend/`: `npm test`, then `npm run build` and `npm run e2e`.
