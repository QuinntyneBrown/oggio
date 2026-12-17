// Acceptance Test
// Traces to: L2-009, L2-082, L2-083, L2-084, L2-085, L2-225, L2-233
// Description: Every setup question uses the space rules of #23 at phone, tablet and desktop sizes.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import type { SetupPage } from '../pages/setup';
import type { WelcomePage } from '../pages/welcome';
import { resumeSetup } from '../fixtures/household';
import { expectNoSidewaysScroll, expectSpaceRules, sizes } from '../fixtures/space';

// Each case starts at Welcome and saves the groups preceding this one.
test.describe.configure({ timeout: 30_000 });

/** The answers that walk a family to each question, in order. */
const path: [string, (setup: SetupPage) => Promise<unknown>][] = [
  [
    'about',
    async (setup) => {
      await setup.answer.fill('Ada');
      await setup.chooseRadio('Me, a partner and kids');
    },
  ],
  [
    'partner',
    async (setup) => {
      await setup.personName.fill('Jo');
      await setup.years.fill('32');
      await setup.choose('Live music');
    },
  ],
  [
    'children',
    async (setup) => {
      await setup.personName.fill('Mia');
      await setup.years.fill('6');
      await setup.choose('Swimming');
    },
  ],
  ['faith', (setup) => setup.skipQuestion()],
  ['location', (setup) => setup.enter('Toronto')],
  ['driving', (setup) => setup.chooseRadio('One')],
];
const checked = path.map(([key]) => key);

async function reach(welcome: WelcomePage, setup: SetupPage, key: string) {
  await welcome.open();
  await welcome.start();
  for (const [step, answer] of path) {
    // The form takes a frame to lock after Continue. Without this wait, the next answer
    // can land in the text field of the question being left, and is then thrown away.
    await setup.waitFor(step);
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
      // L2-225: an account is optional, so the footer never promises "No sign-in".
      await expect(setup.footer).toBeVisible();
      await expect(setup.footer).not.toContainText(/sign-in/i);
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
        if (width < 1200) await setup.addPlan.click();
        else await expect(setup.plans.pane('Add a plan')).toBeVisible();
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
      await expect(setup.wordmark).toBeVisible({ visible: width >= 992 });
      await expect(setup.privacy.privacy).toBeVisible();
      if (width >= 992) await expect(page.getByText('7 of 7')).toBeVisible();
      // Adding a plan is secondary: only Finish is a filled button.
      await expect(page.locator('.onboard__bar og-button')).toHaveCount(1);
      // L2-225: an account is optional, so the footer never promises "No sign-in".
      await expect(setup.footer).toBeVisible();
      await expect(setup.footer).not.toContainText(/sign-in/i);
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
  await reach(welcome, setup, 'children');
  await setup.waitFor('children');
  await setup.personName.focus();
  await page.setViewportSize({ width: 390, height: 330 });
  await expect(setup.personName).toBeInViewport({ ratio: 1 });
  const field = (await setup.personName.boundingBox())!;
  expect((await setup.footer.boundingBox())!.y).toBeGreaterThanOrEqual(field.y + field.height);
  // With the keyboard closed the bar is pinned to the bottom edge again.
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(setup.footer).toBeInViewport({ ratio: 1 });
});

// XS (L2-082.1): one column, a pinned full-width action and an arrow for Back.
for (const key of [...checked, 'commitments']) {
  test(`${key} uses the phone layout at 360×780`, async ({ welcome, setup, page }) => {
    await page.setViewportSize({ width: 360, height: 780 });
    await reach(welcome, setup, key);
    await setup.waitFor(key);
    await setup.current.waitFor();
    await expect(setup.aside).toBeHidden();
    const content = (await setup.content.boundingBox())!;
    expect([content.x, content.width]).toEqual([0, 360]);
    expect(await setup.questionLayout()).toMatchObject({ problems: [] });
    for (const row of await setup.choiceRows()) expect(row).toHaveLength(1);

    const main = key === 'commitments' ? setup.noPlans : setup.submit;
    for (const edge of ['top', 'bottom'] as const) {
      await setup.scrollTo(edge);
      const action = (await main.boundingBox())!;
      expect([action.x, action.width], 'full-width action').toEqual([20, 320]);
      await expect(main, `action with the page at the ${edge}`).toBeInViewport({ ratio: 1 });
      const bar = (await setup.footer.boundingBox())!;
      expect(bar.y + bar.height, 'bar on the bottom edge').toBeCloseTo(780, 0);
    }
    await expect(setup.previous).toBeVisible();
    await expect(setup.previous).toHaveText('', { useInnerText: true });
    const back = (await setup.previous.boundingBox())!;
    expect(Math.min(back.width, back.height), 'Back target').toBeGreaterThanOrEqual(44);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(360);
  });
}

// SM (L2-082.3, L2-013.1): the household choices pair up.
test('shows the home choices in two columns from 576px and answers by keyboard', async ({
  welcome,
  setup,
  page,
}) => {
  const [alone, partner, kids, everyone] = [
    'Just me',
    'Me and a partner',
    'Me and my kids',
    'Me, a partner and kids',
  ];
  await page.setViewportSize({ width: 600, height: 900 });
  await reach(welcome, setup, 'about');
  await setup.waitFor('about');
  await expect(setup.radio(alone)).toBeVisible();
  for (const [width, rows] of [
    [575, [[alone], [partner], [kids], [everyone]]],
    [
      576,
      [
        [alone, partner],
        [kids, everyone],
      ],
    ],
    [
      600,
      [
        [alone, partner],
        [kids, everyone],
      ],
    ],
  ] as const) {
    await page.setViewportSize({ width, height: 900 });
    expect({ width, rows: await setup.choiceRows() }).toEqual({ width, rows });
  }
  expect(await setup.accessibilityIssues()).toEqual([]);
  await setup.previous.focus();
  await setup.tab();
  await expect(setup.privacy.privacy).toBeFocused();
  await setup.tab();
  await expect(setup.answer).toBeFocused();
  await setup.answer.fill('Ada');
  await setup.tab();
  await expect(setup.radio(alone)).toBeFocused();
  await setup.key('Space');
  await expect(setup.radio(alone)).toBeChecked();
  await setup.key('ArrowRight');
  await expect(setup.radio(partner)).toBeChecked();
  await setup.tab();
  await expect(setup.submit).toBeFocused();
  await setup.key('Enter');
  await setup.waitFor('partner');
  // The address changes before the next question is drawn. Go back from the new question.
  await expect(setup.question('Tell us about your partner')).toBeVisible();
  await setup.previous.press('Enter');
  await setup.waitFor('about');
  await expect(setup.answer).toHaveValue('Ada');
  await expect(setup.radio(partner)).toBeChecked();
});

// LG (L2-084.1, L2-009.2): a 38% panel up to 520px lists the sections that apply.
for (const solo of [false, true]) {
  const sections = solo
    ? ['About you', 'Faith', 'Where you live', 'Getting about', 'Weekly plans']
    : [
        'About you',
        'Your partner',
        'Children',
        'Faith',
        'Where you live',
        'Getting about',
        'Weekly plans',
      ];
  test(`shows the desktop section panel for ${solo ? 'one person' : 'a family'}`, async ({
    setup,
    page,
  }) => {
    const at = sections.indexOf('Where you live');
    await page.setViewportSize({ width: 1024, height: 768 });
    await resumeSetup(page, 'location', 'Luca', solo);
    await expect(setup.question('Where do you live?')).toBeVisible();
    await expect(setup.sectionList).toHaveText(
      sections.map((name, i) => {
        const label = i < at ? name + '\\s*\\(done\\)' : i + 1 + '\\s*' + name;
        return new RegExp('^\\s*' + label + '\\s*$');
      }),
    );
    await expect(setup.currentSection).toHaveText(/Where you live/);
    // A tick on ink for what is done, a violet circle for this one and a plain ring for the rest.
    const ink = { tick: true, fill: 'rgb(0, 43, 128)' };
    const violet = { tick: false, fill: 'rgb(126, 46, 233)' };
    const plain = { tick: false, fill: 'rgb(255, 255, 255)' };
    expect(await setup.stepMarks()).toEqual(
      sections.map((_, i) => (i < at ? ink : i === at ? violet : plain)),
    );
    await expect(setup.count).toHaveText(`${at + 1} of ${sections.length}`);
    await expect(setup.aside).toContainText('Setting up your household');
    await expect(setup.aside).toContainText(
      "Your answers save as you go. Close the tab and you'll come back to this question.",
    );
    await expect(setup.aside.getByRole('img', { name: 'Oggio' })).toBeVisible();
    for (const width of [992, 1024, 1200, 1368, 1440, 1920]) {
      await page.setViewportSize({ width, height: 900 });
      const panel = (await setup.aside.boundingBox())!;
      const content = (await setup.content.boundingBox())!;
      expect([width, panel.x]).toEqual([width, 0]);
      expect(panel.width, `panel at ${width}px`).toBeCloseTo(Math.min(0.38 * width, 520), 0);
      expect(content.x).toBeGreaterThanOrEqual(panel.width - 0.5);
      expect(content.x + content.width).toBeLessThanOrEqual(width);
    }
    await page.setViewportSize({ width: 991, height: 900 });
    await expect(setup.aside).toBeHidden();
    await expect(setup.count).toBeHidden();
    await expect(setup.progress).toBeVisible();
  });
}

// MD (L2-083.2, L2-225.3): skip and the main action sit side by side, and Back is worded.
test('a question with a skip button pairs it with Continue from 768px', async ({
  welcome,
  setup,
  page,
}) => {
  await page.setViewportSize({ width: 800, height: 1000 });
  await reach(welcome, setup, 'faith');
  await setup.waitFor('faith');
  await expect(setup.previous).toHaveText('Back', { useInnerText: true });
  const skip = (await setup.skip.boundingBox())!;
  const main = (await setup.submit.boundingBox())!;
  expect(Math.abs(skip.y + skip.height / 2 - (main.y + main.height / 2))).toBeLessThan(2);
  expect(main.x).toBeGreaterThanOrEqual(skip.x + skip.width);
  expect(skip.width).toBeGreaterThanOrEqual(220);
  expect(main.width).toBeGreaterThanOrEqual(220);
});
