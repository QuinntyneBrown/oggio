// Acceptance Test
// Traces to: L2-009, L2-082, L2-083, L2-084, L2-085
// Description: Every setup question uses the space rules of #23 at phone, tablet and desktop sizes.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import type { Home } from '../pages/home';
import { expectNoSidewaysScroll, expectSpaceRules, sizes } from '../fixtures/space';

// Later questions answer up to a dozen earlier ones first.
test.describe.configure({ timeout: 30_000 });

/** The answers that walk a family to each question, in order. */
const path: [string, (home: Home) => Promise<unknown>][] = [
  ['name', (home) => home.enter('Ada')],
  ['home', (home) => home.chooseRadio('Me, a partner and kids')],
  ['partner-name', (home) => home.enter('Jo')],
  ['partner-age', (home) => home.enter('32')],
  ['partner-interests', (home) => home.choose('Live music')],
  ['child1-name', (home) => home.enter('Mia')],
  ['child1-age', (home) => home.enter('6')],
  ['child1-interests', (home) => home.choose('Swimming')],
  ['child1-more', (home) => home.chooseRadio('No')],
  ['faith', (home) => home.go('Skip this question')],
  ['location', (home) => home.enter('Toronto')],
  ['cars', (home) => home.chooseRadio('One')],
  ['travel', (home) => home.go()],
];

/** The questions checked against the space rules. */
const checked = [
  'name',
  'home',
  'partner-name',
  'partner-age',
  'partner-interests',
  'child1-name',
  'child1-age',
  'child1-interests',
  'child1-more',
  'faith',
  'location',
  'cars',
  'travel',
];

async function reach(home: Home, key: string) {
  await home.open();
  await home.go('Get started');
  for (const [step, answer] of path) {
    if (step === key) return;
    await answer(home);
  }
}

for (const key of checked) {
  for (const [width, height] of sizes) {
    test(`${key} at ${width}×${height}`, async ({ home, page }) => {
      await page.setViewportSize({ width, height });
      await reach(home, key);
      await page.waitForURL('**/setup/' + key);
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

// The last question keeps the setup header and shell, with one main action in view (#39).
for (const plans of [0, 3]) {
  for (const [width, height] of sizes) {
    test(`commitments with ${plans} plans at ${width}×${height}`, async ({ home, page }) => {
      await page.setViewportSize({ width, height });
      await reach(home, 'commitments');
      await page.waitForURL('**/setup/commitments');
      for (let i = 1; i <= plans; i++) {
        await home.go('Add a plan');
        await home.activity.fill('Plan ' + i);
        await home.go('Add plan');
        await page.getByText('Plan ' + i, { exact: true }).waitFor();
      }
      await page.evaluate(() => scrollTo(0, 0));
      const finish = page.getByRole('button', {
        name: plans ? 'Finish' : 'No regular plans — finish',
        exact: true,
      });
      await expectSpaceRules(page, {
        content: page.locator('.onboard__content'),
        action: finish,
        shell: width >= 992 ? page.locator('.onboard__aside') : undefined,
        footer: page.locator('.onboard__footer'),
      });
      await expect(home.brand.first()).toBeVisible();
      await expect(page.getByRole('button', { name: 'Privacy' }).first()).toBeVisible();
      if (width >= 992) await expect(page.getByText('7 of 7')).toBeVisible();
      // Adding a plan is secondary: only Finish is a filled button.
      await expect(page.locator('.onboard__bar og-button')).toHaveCount(1);
      if (width === 390) await expectNoSidewaysScroll(page);
    });
  }
}
