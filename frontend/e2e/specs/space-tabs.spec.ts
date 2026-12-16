// Acceptance Test
// Traces to: L2-041, L2-043, L2-064, L2-065, L2-070, L2-083, L2-084, L2-085
// Description: App tabs use the width of phone, tablet and desktop screens.
import { expect, test } from '../fixtures/app';
import { editHousehold } from '../fixtures/household';
import { test as pages } from '../fixtures/pages';
import { expectNoSidewaysScroll, expectSpaceRules, sizes } from '../fixtures/space';
import { openToday } from '../fixtures/today';

test.use({ complete: true });

for (const [width, height] of sizes) {
  test(`Ahead at ${width}×${height}`, async ({ ahead, page }) => {
    await page.setViewportSize({ width, height });
    await ahead.open();
    await expect(ahead.days).toHaveCount(7);
    const [today, tomorrow, third] = await ahead.days.evaluateAll((days) =>
      days.slice(0, 3).map((day) => {
        const { x, y, width } = day.getBoundingClientRect();
        return { x, y, width };
      }),
    );
    expect(tomorrow.y).toBeGreaterThan(today.y);
    if (width >= 768) {
      expect(today.width).toBeGreaterThan(tomorrow.width);
      expect(third.y).toBe(tomorrow.y);
      expect(third.x).toBeGreaterThan(tomorrow.x + tomorrow.width);
    } else {
      expect(third.y).toBeGreaterThan(tomorrow.y);
      expect(third.x).toBe(tomorrow.x);
    }
    const key = page.getByRole('complementary', { name: 'How sure are we?' });
    if (width >= 1200) {
      // The confidence key sits beside the week in the side region (L2-043, L2-084).
      await expect(key).toBeVisible();
      const [list, side] = [
        await page.locator('.week__main').boundingBox(),
        await key.boundingBox(),
      ];
      expect(side!.x).toBeGreaterThan(list!.x + list!.width);
      await expect(key.getByRole('term')).toHaveText(['Verified', 'Likely', 'Early look']);
    } else {
      await expect(key).toBeHidden();
    }
    await expectSpaceRules(page, {
      content: page.locator('main.forecast'),
      action: ahead.month,
      shell: width >= 768 ? page.locator('.app__side') : undefined,
    });
    if (width === 390) await expectNoSidewaysScroll(page);
  });
}

for (const [width, height] of sizes) {
  test(`Household at ${width}×${height}`, async ({ household, page }) => {
    await page.setViewportSize({ width, height });
    await household.open();
    await expect(household.headline).toBeVisible();
    const rows = household.answers;
    const data = household.yourData;
    const remove = household.privacy.deleteEverything;
    if (width >= 992) {
      // Appearance, then Your data and Delete everything, sit beside the answers, in view
      // (L2-064, L2-070, L2-109).
      const appearance = page.getByRole('region', { name: 'Appearance' });
      const [list, side] = [await rows.boundingBox(), await appearance.boundingBox()];
      expect((await data.boundingBox())!.x).toBeGreaterThan(list!.x + list!.width);
      expect(side!.x).toBeGreaterThan(list!.x + list!.width);
      expect(Math.abs(side!.y - list!.y)).toBeLessThan(2);
    }
    await expectSpaceRules(page, {
      content: page.locator('og-household main'),
      action: household.rows.first(),
      skip: width >= 992 ? remove : undefined,
      shell: width >= 768 ? page.locator('.app__side') : undefined,
    });
    if (width === 390) await expectNoSidewaysScroll(page);
  });
}

for (const [width, height] of sizes) {
  test(`a child's name edited from Household at ${width}×${height}`, async ({ setup, page }) => {
    await page.setViewportSize({ width, height });
    await editHousehold(page);
    await page.goto('/setup/child1-name?from=household');
    await expect(setup.question('What’s your child’s first name?')).toBeVisible();
    // The app shell stays, with Household selected, and setup's panel and progress go (L2-065).
    const nav = page.getByRole('navigation', { name: 'Primary' }).filter({ visible: true });
    await expect(nav.getByRole('link', { name: 'Household' })).toHaveAttribute(
      'aria-current',
      'page',
    );
    await expect(page.locator('.onboard__aside')).toHaveCount(0);
    await expect(page.getByRole('progressbar')).toHaveCount(0);
    const others = page.getByRole('navigation', { name: 'Other answers' });
    await expect(others.getByRole('link')).toHaveCount(14);
    await expect(others.getByRole('link').first()).toHaveAccessibleName('How old is Leo? 8');
    await expect(page.getByRole('navigation', { name: 'Edit' })).toContainText('Children');
    const [question, side] = [
      await page.locator('.onboard__content').boundingBox(),
      await others.boundingBox(),
    ];
    if (width >= 992) expect(side!.x).toBeGreaterThanOrEqual(question!.x + question!.width);
    else expect(side!.y).toBeGreaterThanOrEqual(question!.y + question!.height - 1);
    await expectSpaceRules(page, {
      content: page.locator(width >= 992 ? '.onboard__panes' : '.onboard__content'),
      action: page.locator('.onboard__bar button[type=submit]'),
      shell: width >= 768 ? page.locator('.app__side') : undefined,
      footer: page.locator('.onboard__footer'),
    });
    if (width < 768) {
      // The sticky footer clears the bottom tabs.
      const [footer, tabs] = [
        await page.locator('.onboard__footer').boundingBox(),
        await nav.boundingBox(),
      ];
      expect(footer!.y + footer!.height).toBeLessThanOrEqual(tabs!.y + 1);
      // The bar's background reaches the tabs even if they use less than the reserved height.
      const bar = await page.locator('og-footer').boundingBox();
      expect(bar!.y + bar!.height).toBeGreaterThanOrEqual(tabs!.y);
    }
    if (width === 390) await expectNoSidewaysScroll(page);
    await others.getByRole('link').last().scrollIntoViewIfNeeded();
    await expect(setup.back).toBeInViewport();
    await expect(setup.continue).toBeInViewport();
  });
}

for (const count of [0, 3]) {
  for (const [width, height] of sizes) {
    test(`Plans with ${count} plans at ${width}×${height}`, async ({ plans, page }) => {
      await page.setViewportSize({ width, height });
      // The shared mock gives every new plan the same id; give each its own so all stay listed.
      let next = 0;
      await page.route('**/api/commitments', async (route) => {
        if (route.request().method() !== 'POST') return route.fallback();
        const id = `00000000-0000-4000-8000-${String(++next).padStart(12, '0')}`;
        await route.fulfill({ status: 201, json: { ...route.request().postDataJSON(), id } });
      });
      await plans.open();
      await expect(plans.headline).toBeVisible();
      for (let i = 1; i <= count; i++) {
        await plans.addPlan({ name: 'Plan ' + i });
        await expect(page.getByText('Plan ' + i, { exact: true })).toBeVisible();
      }
      await page.evaluate(() => scrollTo(0, 0));
      if (count && width >= 1200) {
        // From XL the plans sit in two columns across the wide page (#43).
        const rows = page.locator('og-plans og-list li');
        const [first, second] = [await rows.nth(0).boundingBox(), await rows.nth(1).boundingBox()];
        expect(Math.abs(first!.y - second!.y)).toBeLessThan(2);
        expect(second!.x).toBeGreaterThan(first!.x + first!.width);
      }
      await expectSpaceRules(page, {
        content: page.locator('og-plans main'),
        action: plans.add,
        shell: width >= 768 ? page.locator('.app__side') : undefined,
      });
      if (width === 390) await expectNoSidewaysScroll(page);
    });
  }
}

for (const empty of [false, true]) {
  test.describe(empty ? 'Today with nothing today' : 'Today with picks', () => {
    test.use({ empty });
    for (const [width, height] of sizes) {
      test(`at ${width}×${height}`, async ({ today, page }) => {
        await page.setViewportSize({ width, height });
        await today.open();
        const action = empty
          ? today.tomorrow
          : page.getByRole('link', { name: /See the listing/ }).first();
        await expect(action).toBeVisible();
        await expect(today.preview).toHaveCount(0);
        await expectSpaceRules(page, {
          content: page.locator('main.today'),
          action: empty
            ? action
            : page.getByRole('button', { name: /Add to today’s plans/ }).first(),
        });
        if (width === 390) await expectNoSidewaysScroll(page);
      });
    }
  });
}

for (const state of ['default', 'one', 'empty'] as const) {
  pages(`Today uses the full page for the ${state} day`, async ({ today, page }) => {
    await page.setViewportSize({ width: 1024, height: 768 });
    await openToday(page, state);
    await expect(today.preview).toHaveCount(0);
    for (const width of [576, 768, 991, 992, 1024, 1199, 1200, 1440, 1920]) {
      await page.setViewportSize({ width, height: 900 });
      const main = (await today.main.boundingBox())!;
      expect(main.x).toBeCloseTo((width - main.width) / 2, 0);
      if (state === 'empty') {
        await expect(today.picks).toHaveCount(0);
        await expect(today.tomorrow).toBeVisible();
        continue;
      }
      const first = (await today.picks.first().boundingBox())!;
      expect(first.x).toBeCloseTo(main.x, 0);
      if (state === 'one') {
        expect(first.width).toBeCloseTo(Math.min(main.width, width < 992 ? 576 : 768), 0);
      } else {
        const second = (await today.alternative.boundingBox())!;
        expect(first.width).toBeCloseTo((main.width - 16) / 2, 0);
        expect(second.x + second.width).toBeCloseTo(main.x + main.width, 0);
      }
    }
  });
}
