// Acceptance Test
// Traces to: L2-078, L2-085
// Description: Question headings follow the three specified sizes and wrap in full, during setup and
// when changing an answer from Household.
import { expect, test } from '../fixtures/app';
import { editHousehold, household, namePartner, resumeSetup } from '../fixtures/household';
import type { SetupPage } from '../pages/setup';

/** Both sides of each breakpoint, from the smallest supported phone to a wide screen. */
const sizes = [
  [320, 30],
  [390, 30],
  [767, 30],
  [768, 40],
  [1199, 40],
  [1200, 46],
  [1440, 46],
] as const;
const key = 'partner-interests';
const long = 'Bartholomew-Alexander Featherstonehaugh-Cholmondeley';

async function checkSizes(setup: SetupPage, wraps: boolean) {
  for (const [width, size] of sizes) {
    await setup.page.setViewportSize({ width, height: 900 });
    const layout = await setup.questionLayout();
    expect({ width, size: layout.size, problems: layout.problems }).toEqual({
      width,
      size,
      problems: [],
    });
    if (wraps) expect(layout.lines, `lines at ${width}px`).toBeGreaterThan(1);
  }
}

for (const name of ['Luca', long]) {
  const wraps = name === long;
  const kind = wraps ? 'long' : 'short';

  test(`sizes a ${kind} question during first-time setup`, async ({ setup, page }) => {
    await resumeSetup(page, key, name);
    await expect(setup.title).toHaveText(`What does ${name} love?`);
    await expect(setup.progress).toBeVisible();
    await checkSizes(setup, wraps);
  });

  test.describe('completed household', () => {
    test.use({ complete: true });

    test(`sizes a ${kind} question before and after a Household edit`, async ({ setup, page }) => {
      const saved = await editHousehold(page, namePartner(household(), name));
      for (const visit of ['first', 'second']) {
        await setup.edit(key);
        await expect(setup.title).toHaveText(`What does ${name} love?`);
        await expect(setup.back).toBeVisible();
        await checkSizes(setup, wraps);
        if (visit === 'second') break;
        await setup.choose('Painting');
        await page.waitForURL('**/household');
      }
      expect(saved.map(([step]) => step)).toEqual([key]);
    });
  });
}
