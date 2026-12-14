// Acceptance Test
// Traces to: L2-009, L2-082, L2-083, L2-084, L2-085
// Description: Every setup question uses the space rules of #23 at phone, tablet and desktop sizes.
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
