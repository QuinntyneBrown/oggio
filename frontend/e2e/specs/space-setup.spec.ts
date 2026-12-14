// Acceptance Test
// Traces to: L2-009, L2-082, L2-083, L2-084, L2-085
// Description: Every setup question uses the space rules of #23 at phone, tablet and desktop sizes.
import { test } from '../fixtures/app';
import type { Home } from '../pages/home';
import { expectNoSidewaysScroll, expectSpaceRules, sizes } from '../fixtures/space';

/** The answers that walk a family to each question, in order. */
const path: [string, (home: Home) => Promise<unknown>][] = [
  ['name', (home) => home.enter('Ada')],
];

async function reach(home: Home, key: string) {
  await home.open();
  await home.go('Get started');
  for (const [step, answer] of path) {
    if (step === key) return;
    await answer(home);
  }
}

for (const [key] of path) {
  for (const [width, height] of sizes) {
    test(`${key} at ${width}×${height}`, async ({ home, page }) => {
      await page.setViewportSize({ width, height });
      await reach(home, key);
      await page.locator('h1.question').waitFor();
      const skip = page.getByRole('button', { name: 'Skip this question', exact: true });
      await expectSpaceRules(page, {
        content: page.locator('.onboard__content'),
        action: page.locator('.onboard__bar button[type=submit]'),
        skip: (await skip.count()) ? skip : undefined,
        shell: width >= 992 ? page.locator('.onboard__aside') : undefined,
        footer: page.locator('.onboard__footer'),
      });
      if (width === 390) await expectNoSidewaysScroll(page);
    });
  }
}
