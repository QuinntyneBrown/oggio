// Acceptance Test
// Traces to: L2-027, L2-031, L2-232
// Description: Show the weekly list beside the week at a glance at each breakpoint, state and limit.
import type { Commitment } from '@oggio/api';
import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '../fixtures/pages';
import { mockPlans, swimming } from '../fixtures/plans';

const week: Commitment[] = [
  {
    ...swimming,
    id: 'sat',
    name: 'Ballet',
    who: 'Maya',
    day: 'Saturday',
    start: '09:00',
    end: '10:00',
  },
  swimming,
  {
    ...swimming,
    id: 'early',
    name: 'Rowing',
    who: 'Luca',
    day: 'Monday',
    start: '06:00',
    end: '09:00',
  },
  {
    ...swimming,
    id: 'late',
    name: 'Choir',
    who: 'Luca',
    day: 'Friday',
    start: '21:00',
    end: '22:00',
  },
];

test('puts the heading, subline and Add on one row and orders the week Monday first', async ({
  page,
  plans,
}) => {
  await mockPlans(page, structuredClone(week));
  await page.setViewportSize({ width: 390, height: 844 });
  await plans.open();
  await expect(plans.headline).toBeVisible();
  await expect(plans.subline).toBeVisible();
  await expect(plans.add).toHaveAccessibleName('Add');
  const heading = (await plans.headline.boundingBox())!;
  const add = (await plans.add.boundingBox())!;
  expect(add.x).toBeGreaterThan(heading.x + heading.width);
  await expect(plans.editor.titles).toHaveText(['Rowing', 'Swimming', 'Choir', 'Ballet']);
  await expect(plans.week).toBeHidden();
  await expect(plans.everyWeek).toHaveCount(0);
  await expect(plans.today).toHaveCount(0);
  await page.setViewportSize({ width: 640, height: 844 });
  await expect(plans.add).toHaveAccessibleName('Add a plan');
});

for (const [width, beside] of [
  [768, false],
  [991, false],
  [992, true],
  [1440, true],
] as const) {
  test(`draws seven day strips ${beside ? 'beside' : 'under'} the list at ${width}px`, async ({
    page,
    plans,
  }) => {
    await mockPlans(page, structuredClone(week));
    await page.setViewportSize({ width, height: 900 });
    await plans.open();
    await expect(plans.weekHeading).toBeVisible();
    await expect(
      plans.text('Shaded time is kept clear, with time either side for travel.'),
    ).toBeVisible();
    await expect(plans.weekDays).toHaveText(['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun']);
    await expect(plans.week.locator('.week-glance__axis span')).toHaveText([
      '08:00',
      '12:00',
      '16:00',
      '20:00',
    ]);
    await expect(plans.week.locator('.week-glance__chart')).toHaveAttribute('aria-hidden', 'true');
    const list = (await page.locator('og-plans .column').boundingBox())!;
    const glance = (await plans.week.boundingBox())!;
    if (beside) expect(glance.x).toBeGreaterThanOrEqual(list.x + list.width);
    else expect(glance.y).toBeGreaterThanOrEqual(list.y + list.height);
  });
}

test('names each block, shades travel and clips plans outside 08:00 to 20:00', async ({
  page,
  plans,
}) => {
  await mockPlans(page, structuredClone(week));
  await page.setViewportSize({ width: 1280, height: 900 });
  await plans.open();
  await expect(plans.weekBlocks).toHaveText(['Luca', 'Leo', 'Luca', 'Maya']);
  await expect(plans.weekBlocks.nth(1)).toHaveAttribute('title', 'Swimming · 16:00–17:00');
  const tracks = plans.week.locator('.week-glance__track');
  for (const index of [0, 1, 4, 5]) {
    const track = (await tracks.nth(index).boundingBox())!;
    const block = (await tracks.nth(index).locator('.week-glance__block').boundingBox())!;
    expect(block.width).toBeGreaterThanOrEqual(track.width * 0.04 - 0.5);
    expect(block.x).toBeGreaterThanOrEqual(track.x - 0.5);
    expect(block.x + block.width).toBeLessThanOrEqual(track.x + track.width + 0.5);
  }
  // Tuesday 16:00 is two thirds of the way along, with half an hour shaded either side.
  const track = (await tracks.nth(1).boundingBox())!;
  const block = (await tracks.nth(1).locator('.week-glance__block').boundingBox())!;
  const band = (await tracks.nth(1).locator('.week-glance__buffer').boundingBox())!;
  expect((block.x - track.x) / track.width).toBeCloseTo(2 / 3, 2);
  expect(block.width / track.width).toBeCloseTo(1 / 12, 2);
  expect(block.x - band.x).toBeCloseTo(track.width / 24, 0);
  expect(band.width - block.width).toBeCloseTo(track.width / 12, 0);
});

test('keeps the strip away until the plans have loaded', async ({ page, plans }) => {
  await mockPlans(page, []);
  let fail = true;
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/api/commitments', async (route) => {
    await held;
    if (!fail) return route.fallback();
    fail = false;
    return route.fulfill({ status: 503 });
  });
  await page.setViewportSize({ width: 1280, height: 900 });
  await plans.open();
  await expect(plans.text('Loading your plans…')).toBeVisible();
  await expect(plans.week).toHaveCount(0);
  release();
  await expect(plans.button('Try again')).toBeVisible();
  await expect(plans.week).toHaveCount(0);
  await plans.button('Try again').click();
  await expect(plans.empty).toBeVisible();
  await expect(plans.weekHeading).toBeVisible();
  await expect(plans.weekDays).toHaveCount(7);
});

test('disables Add at 30 plans and explains it under the heading', async ({ page, plans }) => {
  await mockPlans(
    page,
    Array.from({ length: 30 }, (_, index) => ({ ...swimming, id: 'p' + index })),
  );
  await page.setViewportSize({ width: 1280, height: 900 });
  await plans.open();
  await expect(plans.add).toBeDisabled();
  await expect(plans.add).toHaveAccessibleDescription('You can keep up to 30 weekly plans.');
  const limit = (await plans.limit.boundingBox())!;
  const first = (await plans.editor.titles.first().boundingBox())!;
  expect(limit.y).toBeLessThan(first.y);
  await expect(plans.weekBlocks).toHaveCount(30);
});

for (const theme of ['light', 'dark'] as const) {
  test(`has no axe violations with the week beside the list in ${theme}`, async ({
    page,
    plans,
  }) => {
    await mockPlans(page, structuredClone(week));
    await page.emulateMedia({ colorScheme: theme, reducedMotion: 'reduce' });
    await page.setViewportSize({ width: 1280, height: 900 });
    await plans.open();
    await expect(plans.weekHeading).toBeVisible();
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
  });
}
