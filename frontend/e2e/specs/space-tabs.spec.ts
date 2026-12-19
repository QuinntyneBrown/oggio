// Acceptance Test
// Traces to: L2-041, L2-042, L2-043, L2-064, L2-065, L2-070, L2-083, L2-084, L2-085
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
    // The title clears the logo. From MD it shares a row with the switch; on a phone the switch
    // and How sure? share the next one (L2-041).
    const title = (await page.getByRole('heading', { level: 1 }).boundingBox())!;
    const periods = (await ahead.periods.boundingBox())!;
    const header = (await page.getByRole('banner').boundingBox())!;
    expect(title.y).toBeGreaterThanOrEqual(header.y + header.height + 16);
    if (width >= 768) expect(periods.y).toBeLessThan(title.y + title.height);
    else expect(periods.y).toBeGreaterThanOrEqual(title.y + title.height);
    if (width < 992) {
      const help = (await ahead.howSure.boundingBox())!;
      expect(help.y).toBeLessThan(periods.y + periods.height);
    }
    const columns = await ahead.days.evaluateAll(
      (days) => new Set(days.slice(1).map((day) => day.getBoundingClientRect().x)).size,
    );
    expect(columns).toBe(width >= 1200 ? 3 : width >= 768 ? 2 : 1);
    const list = (await ahead.list.getByRole('list').boundingBox())!;
    if (width >= 992) {
      // The confidence help sits beside the week in the side region, four columns of twelve (L2-043).
      const side = (await ahead.sure.boundingBox())!;
      expect(side.x).toBeGreaterThan(list.x + list.width);
      expect(side.y).toBe(list.y);
      expect(list.width / side.width).toBeCloseTo(2, 0);
    } else if (width >= 768) {
      // On a tablet it follows the week.
      expect((await ahead.sure.boundingBox())!.y).toBeGreaterThan(list.y + list.height);
    } else {
      await expect(ahead.sure).toBeHidden();
    }
    await expectSpaceRules(page, {
      content: page.locator('main.forecast'),
      action: ahead.month,
    });
    if (width === 390) await expectNoSidewaysScroll(page);
  });

  test(`Ahead’s thirty days at ${width}×${height}`, async ({ ahead, page }) => {
    await page.setViewportSize({ width, height });
    await ahead.open();
    await ahead.month.click();
    const dates = ahead.picker.getByRole('button');
    await expect(dates).toHaveCount(30);
    const grid = (await ahead.picker.getByRole('group').boundingBox())!;
    const card = (await ahead.detail.getByRole('region').boundingBox())!;
    if (width >= 992) {
      // The chosen day and the confidence help share the side region (L2-042).
      const help = (await ahead.sure.boundingBox())!;
      expect(card.x).toBeGreaterThan(grid.x + grid.width);
      expect(help.x).toBe(card.x);
      expect(help.y).toBeGreaterThanOrEqual(card.y + card.height);
    } else if (width >= 768) {
      // Side by side under the grid.
      const help = (await ahead.sure.boundingBox())!;
      expect(card.y).toBeGreaterThanOrEqual(grid.y + grid.height);
      expect(help.y).toBe(card.y);
      expect(help.x).toBeGreaterThanOrEqual(card.x + card.width);
    } else {
      expect(card.y).toBeGreaterThanOrEqual(grid.y + grid.height);
      await expect(ahead.sure).toBeHidden();
    }
    // From XL a date is tall enough to name its pick.
    await expect(ahead.picker.locator('.cal__pick').first()).toBeVisible({
      visible: width >= 1200,
    });
    await expectSpaceRules(page, { content: page.locator('main.forecast'), action: ahead.week });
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
    });
    if (width === 390) await expectNoSidewaysScroll(page);
  });
}

for (const [width, height] of sizes) {
  test(`a child's name edited from Household at ${width}×${height}`, async ({
    household,
    page,
  }) => {
    await page.setViewportSize({ width, height });
    const writes = await editHousehold(page);
    const edit = household.edit;
    await household.row('Children Leo, 8 · Ada, 5').press('Enter');
    await expect(edit.title).toHaveAccessibleName(
      width < 768 ? 'Children' : 'Your household – Children',
    );
    await expect(household.nav.tab('Household')).toHaveAttribute('aria-current', 'page');
    await expect(page.locator('.onboard__aside')).toHaveCount(0);
    await expect(page.getByRole('progressbar')).toHaveCount(0);
    await expect(edit.others.getByRole('link')).toHaveCount(5);
    await edit.child('Leo').click();
    await expect(edit.name).toHaveValue('Leo');
    await expect(edit.age).toHaveAccessibleName('How old is Leo?');
    const field = (await edit.name.boundingBox())!;
    const side = (await edit.others.boundingBox())!;
    if (width >= 992) expect(side.x).toBeGreaterThanOrEqual(field.x + field.width);
    else expect(side.y).toBeGreaterThanOrEqual(field.y + field.height - 1);
    await edit.others.getByRole('link').last().scrollIntoViewIfNeeded();
    await expect(edit.save).toBeInViewport({ ratio: 1 });
    if (width < 768) {
      const save = (await edit.save.boundingBox())!;
      expect(save.y + save.height).toBeLessThanOrEqual((await household.tabBar()).top);
    }
    if (width === 390) await expectNoSidewaysScroll(page);
    expect(writes).toEqual([]);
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
      if (width >= 992) {
        // From LG the week sits beside the list, which stays the main column (L2-232).
        const list = (await page.locator('og-plans .column').boundingBox())!;
        const week = (await plans.week.boundingBox())!;
        expect(week.x).toBeGreaterThanOrEqual(list.x + list.width);
        expect(list.width).toBeGreaterThan(week.width);
      }
      await expectSpaceRules(page, {
        content: page.locator('og-plans main'),
        action: plans.add,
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
          : page.getByRole('button', { name: /^More for / }).first();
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
      // Full width below 992px; from there two equal columns, and one pick takes the first (L2-236).
      const column = width < 992 ? main.width : (main.width - 12) / 2;
      expect(first.width).toBeCloseTo(column, 0);
      if (state === 'default') {
        const second = (await today.alternative.boundingBox())!;
        expect(second.width).toBeCloseTo(column, 0);
        expect(second.x + second.width).toBeCloseTo(main.x + main.width, 0);
      }
    }
  });
}
