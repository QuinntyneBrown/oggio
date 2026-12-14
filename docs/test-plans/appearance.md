# Appearance

Covers [L2-109](../specs/L2.md#l2-109-appearance-switch): the Light, Dark and Auto switch.

| Criterion | Check |
| --- | --- |
| 1. Placement and widths | [appearance.spec.ts](../../frontend/e2e/specs/appearance.spec.ts): sidebar, setup panel, Household, 320 to 1280 px |
| 2–3. Override and Auto | appearance.spec.ts: chosen theme beats the device; Auto follows it live |
| 4. Remembered before first paint | appearance.spec.ts with the app bundle blocked; [appearance.spec.ts (unit)](../../frontend/projects/components/src/lib/appearance/appearance.spec.ts) for blocked storage |
| 5. Radio group | [appearance-switch.spec.ts](../../frontend/projects/components/src/lib/appearance/appearance-switch.spec.ts); arrow keys in appearance.spec.ts |
| 6. Erased with the household | appearance.spec.ts |
| 7. Axe in both themes | appearance.spec.ts on Today, Household and setup; the component catalog |

Run from `frontend/`: `npm test`, then `npm run build` and `npm run e2e`.
