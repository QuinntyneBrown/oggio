// Acceptance Test
// Traces to: L2-027, L2-241, L2-242
// Description: List the plans made for today above the week, remove one at once and put it back.
import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '../fixtures/pages';
import { mockPlans, mockTodayPlans, storytime, swimming } from '../fixtures/plans';

test('lists today above the weekly plans and leaves them out of the week and its limit', async ({
  page,
  plans,
}) => {
  await mockPlans(page, [swimming]);
  await mockTodayPlans(page, [structuredClone(storytime)]);
  await page.setViewportSize({ width: 1280, height: 900 });
  await plans.open();
  await expect(plans.todayRows).toHaveCount(1);
  await expect(plans.todayRows).toContainText('Animal tales storytime Today only');
  await expect(plans.todayRows).toContainText('Today · 11:00 – 11:45');
  await expect(plans.todayRows).toContainText('Rockcliffe Park branch');
  await expect(plans.todayRows.getByRole('button')).toHaveCount(1);
  await expect(plans.everyWeek).toBeVisible();
  const today = (await plans.today.boundingBox())!;
  const weekly = (await plans.everyWeek.boundingBox())!;
  expect(weekly.y).toBeGreaterThan(today.y + today.height - 1);
  await expect(plans.weekBlocks).toHaveText(['Leo']);
  await expect(plans.add).toBeEnabled();
  await expect(plans.heading('Animal tales storytime Today only')).toBeVisible();
  for (const colorScheme of ['light', 'dark'] as const) {
    await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
  }
});

test('keeps Add open with 29 weekly plans and a plan for today', async ({ page, plans }) => {
  await mockPlans(
    page,
    Array.from({ length: 29 }, (_, index) => ({ ...swimming, id: 'p' + index })),
  );
  await mockTodayPlans(page, [structuredClone(storytime)]);
  await plans.open();
  await expect(plans.todayRows).toHaveCount(1);
  await expect(plans.add).toBeEnabled();
  await expect(plans.limit).toHaveCount(0);
});

test('removes a plan for today without asking and undoes it', async ({ page, plans }) => {
  await mockPlans(page, [swimming]);
  const calls = await mockTodayPlans(page, [structuredClone(storytime)]);
  await plans.open();
  await plans.removeToday(storytime.title).press('Enter');
  await expect(plans.toast).toHaveText('Removed from today’s plans.');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await expect(plans.today).toHaveCount(0);
  await expect(plans.everyWeek).toHaveCount(0);
  await expect(plans.add).toBeFocused();
  expect(calls.removed).toEqual(['today-1']);
  await plans.undo.click();
  await expect(plans.todayRows).toHaveCount(1);
  expect(calls.added).toEqual(['event-story']);
});

test('moves focus to the next plan for today after removing one', async ({ page, plans }) => {
  await mockPlans(page, []);
  await mockTodayPlans(page, [
    structuredClone(storytime),
    { ...storytime, id: 'today-2', title: 'Skating', eventId: 'event-skate' },
  ]);
  await plans.open();
  await expect(plans.empty).toBeVisible();
  await plans.removeToday(storytime.title).press('Enter');
  await expect(plans.removeToday('Skating')).toBeFocused();
});

test('offers Undo for eight seconds', async ({ page, plans }) => {
  await page.clock.install();
  await mockPlans(page, []);
  await mockTodayPlans(page, [structuredClone(storytime)]);
  await plans.open();
  await plans.removeToday(storytime.title).press('Enter');
  await expect(plans.undo).toBeVisible();
  // A focused or hovered message waits, so keep both away from it.
  await page.mouse.move(0, 0);
  await page.clock.fastForward(7900);
  await expect(plans.undo).toBeVisible();
  await page.clock.fastForward(200);
  await expect(plans.undo).toHaveCount(0);
});

test('says an outing has started when Undo comes too late', async ({ page, plans }) => {
  await mockPlans(page, []);
  const calls = await mockTodayPlans(page, [structuredClone(storytime)]);
  await plans.open();
  await plans.removeToday(storytime.title).click();
  calls.refusal = 410;
  await plans.undo.click();
  await expect(plans.toast).toHaveText('That one has started. Try another.');
  await expect(plans.today).toHaveCount(0);
});

test('keeps a plan for today when removing it fails', async ({ page, plans }) => {
  await mockPlans(page, []);
  await mockTodayPlans(page, [structuredClone(storytime)]);
  await page.route('**/api/today/plans/*', (route) => route.fulfill({ status: 503 }));
  await plans.open();
  await plans.removeToday(storytime.title).click();
  await expect(
    plans.text('Couldn’t remove it from today’s plans. Please try again.'),
  ).toBeVisible();
  await expect(plans.todayRows).toHaveCount(1);
});

test('stacks today rows at 320px with a full-size remove button', async ({ page, plans }) => {
  await mockPlans(page, [swimming]);
  await mockTodayPlans(page, [
    { ...storytime, title: 'A very long storytime title that must wrap onto more lines' },
  ]);
  await page.setViewportSize({ width: 320, height: 640 });
  await plans.open();
  const button = (await plans.todayRows.getByRole('button').boundingBox())!;
  expect(button.width).toBeGreaterThanOrEqual(44);
  expect(button.height).toBeGreaterThanOrEqual(44);
  expect(button.x + button.width).toBeLessThanOrEqual(320);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(320);
});
