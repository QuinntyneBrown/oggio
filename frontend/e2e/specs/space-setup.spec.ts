// Acceptance Test
// Traces to: L2-009, L2-082, L2-083, L2-084, L2-085
// Description: Every setup question uses the space rules of #23 at phone, tablet and desktop sizes.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import type { SetupPage } from '../pages/setup';
import type { WelcomePage } from '../pages/welcome';
import { expectNoSidewaysScroll, expectSpaceRules, sizes } from '../fixtures/space';

// Later questions answer up to a dozen earlier ones first.
test.describe.configure({ timeout: 30_000 });

/** The answers that walk a family to each question, in order. */
const path: [string, (setup: SetupPage) => Promise<unknown>][] = [
  ['name', (setup) => setup.enter('Ada')],
  ['home', (setup) => setup.chooseRadio('Me, a partner and kids')],
  ['partner-name', (setup) => setup.enter('Jo')],
  ['partner-age', (setup) => setup.enter('32')],
  ['partner-interests', (setup) => setup.choose('Live music')],
  ['child1-name', (setup) => setup.enter('Mia')],
  ['child1-age', (setup) => setup.enter('6')],
  ['child1-interests', (setup) => setup.choose('Swimming')],
  ['child1-more', (setup) => setup.chooseRadio('No')],
  ['faith', (setup) => setup.skipQuestion()],
  ['location', (setup) => setup.enter('Toronto')],
  ['cars', (setup) => setup.chooseRadio('One')],
  ['travel', (setup) => setup.next()],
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

async function reach(welcome: WelcomePage, setup: SetupPage, key: string) {
  await welcome.open();
  await welcome.start();
  for (const [step, answer] of path) {
    if (step === key) return;
    await answer(setup);
  }
}

for (const key of checked) {
  for (const [width, height] of sizes) {
    test(`${key} at ${width}×${height}`, async ({ welcome, setup, page }) => {
      await page.setViewportSize({ width, height });
      await reach(welcome, setup, key);
      await setup.waitFor(key);
      await setup.current.waitFor();
      await expect(setup.footer.getByText('Private to your family. No sign-in.')).toBeVisible();
      const skip = setup.skip;
      await expectSpaceRules(page, {
        content: setup.content,
        action: setup.submit,
        skip: (await skip.count()) ? skip : undefined,
        shell: width >= 992 ? setup.aside : undefined,
        footer: setup.footer,
      });
      if (width === 390) await expectNoSidewaysScroll(page);
    });
  }
}

// The last question keeps the setup header and shell, with one main action in view (#39).
for (const count of [0, 3]) {
  for (const [width, height] of sizes) {
    test(`commitments with ${count} plans at ${width}×${height}`, async ({
      welcome,
      setup,
      page,
    }) => {
      await page.setViewportSize({ width, height });
      await reach(welcome, setup, 'commitments');
      await page.waitForURL('**/setup/commitments');
      for (let i = 1; i <= count; i++) {
        await setup.addPlan.click();
        await setup.plans.addPlan({ name: 'Plan ' + i });
        await page.getByText('Plan ' + i, { exact: true }).waitFor();
      }
      await page.evaluate(() => scrollTo(0, 0));
      await expectSpaceRules(page, {
        content: setup.content,
        action: count ? setup.finish : setup.noPlans,
        shell: width >= 992 ? setup.aside : undefined,
        footer: setup.footer,
      });
      await expect(page.getByRole('img', { name: 'Oggio', exact: true }).first()).toBeVisible();
      await expect(page.getByRole('button', { name: 'Privacy' }).first()).toBeVisible();
      if (width >= 992) await expect(page.getByText('7 of 7')).toBeVisible();
      // Adding a plan is secondary: only Finish is a filled button.
      await expect(page.locator('.onboard__bar og-button')).toHaveCount(1);
      await expect(setup.footer.getByText('Private to your family. No sign-in.')).toBeVisible();
      if (width === 390) await expectNoSidewaysScroll(page);
    });
  }
}

// The on-screen keyboard leaves a third of a phone: the answer being typed scrolls
// back into view, and the action bar lets go of the bottom edge so it never covers it.
test('the answer stays in view, clear of the action bar, while the keyboard is open', async ({
  welcome,
  setup,
  page,
}) => {
  await reach(welcome, setup, 'child1-name');
  await setup.waitFor('child1-name');
  await setup.answer.focus();
  await page.setViewportSize({ width: 390, height: 330 });
  await expect(setup.answer).toBeInViewport({ ratio: 1 });
  const field = (await setup.answer.boundingBox())!;
  expect((await setup.footer.boundingBox())!.y).toBeGreaterThanOrEqual(field.y + field.height);
  // With the keyboard closed the bar is pinned to the bottom edge again.
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(setup.footer).toBeInViewport({ ratio: 1 });
});
