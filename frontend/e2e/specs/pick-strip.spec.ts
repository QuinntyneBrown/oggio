// Acceptance Test
// Traces to: L2-032, L2-033, L2-034, L2-036, L2-236, L2-237, L2-239, L2-240, L2-243, L2-247
// Description: Today gives both ranked outings the same space, keyboard access and plan controls.
import { expect, test } from '../fixtures/pages';
import { day } from '../fixtures/day';

test.use({ reducedMotion: 'reduce' });
test.beforeEach(async ({ page }) => {
  await page.route('**/api/household', (route) =>
    route.fulfill({ json: { next: null, steps: [{ key: 'name', values: ['Ada'] }] } }),
  );
  const first = { ...day.picks[0], id: 'a', ages: 'Ages 4+' };
  const second = { ...first, title: 'Outdoor games', id: 'b', ages: 'All ages' };
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [first, second] } }),
  );
});

test('the strip snaps on phones and fits two equal cards from 576px', async ({ page, today }) => {
  await today.open();
  const strip = page.getByRole('region', { name: "Today's picks" });
  await expect(strip.getByRole('article')).toHaveCount(2);
  await expect(page.getByText('Also good today')).toHaveCount(0);
  await expect(today.preview).toHaveCount(0);
  const first = today.pick('Splash morning');
  const second = today.pick('Outdoor games');
  await expect(first.getByText('Ages 4+')).toBeVisible();
  await expect(second.getByText('All ages')).toBeVisible();
  for (const width of [320, 360, 575, 576, 768, 991, 992, 1280]) {
    await page.setViewportSize({ width, height: 800 });
    await expect(page.getByRole('banner').getByText('Saturday 11 July')).toBeVisible();
    await expect(page.getByRole('heading', { level: 1 })).toHaveCSS(
      'font-size',
      width < 768 ? '32px' : width < 1200 ? '42px' : '52px',
    );
    // The actions start at the card's text, also on a new line (L2-237).
    const starts = await first.locator('.links').evaluate((links) => {
      const row = links.getBoundingClientRect().left;
      const lines = new Map<number, number>();
      for (const item of links.querySelectorAll('a, button')) {
        const { left, top } = item.getBoundingClientRect();
        lines.set(Math.round(top), Math.min(lines.get(Math.round(top)) ?? Infinity, left - row));
      }
      return [...lines.values()].map(Math.round);
    });
    expect(new Set(starts)).toEqual(new Set([0]));
    const [one, two] = await strip
      .getByRole('article')
      .evaluateAll((els) => els.map((el) => el.getBoundingClientRect().toJSON()));
    expect(one.width).toBeCloseTo(two.width, 1);
    expect(one.height).toEqual(two.height);
    expect(one.y).toEqual(two.y);
    expect(two.x - one.right).toBeCloseTo(16, 1);
    if (width < 576) {
      expect(one.x).toBe(20);
      expect(two.x).toBeLessThan(width);
      await expect(strip).toHaveCSS('scroll-snap-type', 'x mandatory');
    } else {
      expect(two.right).toBeLessThanOrEqual(width);
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    for (const card of [first, second]) {
      const art = (await card.locator('og-pick-art').boundingBox())!;
      expect(art.width / art.height).toBeCloseTo(4 / 3, 2);
      if (width >= 992) expect(art.width / one.width).toBeCloseTo(0.42, 1);
    }
  }
});

test('a long date leaves all four tablet tabs on one row and the full wordmark visible', async ({
  page,
  today,
}) => {
  await page.setViewportSize({ width: 768, height: 1024 });
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, date: '2026-09-30' } }),
  );
  await today.open();
  const header = page.getByRole('banner');
  await expect(header.getByText('Wednesday 30 September')).toBeInViewport({ ratio: 1 });
  const rows = await today.nav.tabs.evaluateAll((links) =>
    links.map((link) => link.getBoundingClientRect().top),
  );
  expect(rows).toHaveLength(4);
  expect(new Set(rows).size).toBe(1);
  await expect(today.nav.brand.locator('svg')).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(768);
});

test('tabbing scrolls each card into view and can return to the first', async ({ page, today }) => {
  await page.setViewportSize({ width: 360, height: 780 });
  await today.open();
  const add = page.getByRole('button', { name: /Add to today’s plans:/ });
  await expect(add).toHaveCount(2);
  await add.first().focus();
  await page.keyboard.press('Tab');
  await expect(today.listing('Splash morning')).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(today.saveEvent('Splash morning')).toBeFocused();
  await page.keyboard.press('Tab');
  const hide = page.getByRole('button', { name: 'Not interested: Splash morning' });
  await expect(hide).toBeFocused();
  // Each title opens the event's page, so it is the card's first stop (L2-300).
  await page.keyboard.press('Tab');
  await expect(today.link('Outdoor games')).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(add.last()).toBeFocused();
  await expect
    .poll(async () => (await today.pick('Outdoor games').boundingBox())!.x)
    .toBeCloseTo(20, 0);
  await page.keyboard.press('Tab');
  await expect(today.listing('Outdoor games')).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(today.saveEvent('Outdoor games')).toBeFocused();
  for (let i = 0; i < 4; i++) await page.keyboard.press('Shift+Tab');
  await expect(hide).toBeFocused();
  await expect
    .poll(async () => (await today.pick('Splash morning').boundingBox())!.x)
    .toBeCloseTo(20, 0);
});

test('the second pick supports retry, add, remove and Undo without changing the strip', async ({
  page,
  today,
}) => {
  let attempts = 0;
  await page.route('**/api/today/plans', (route) => {
    expect(route.request().postDataJSON()).toEqual({ eventId: 'b' });
    return ++attempts === 1
      ? route.fulfill({ status: 503 })
      : route.fulfill({ status: 201, json: { id: 'saved', eventId: 'b' } });
  });
  await page.route('**/api/today/plans/saved', (route) => {
    expect(route.request().method()).toBe('DELETE');
    return route.fulfill({ status: 204 });
  });
  await today.open();
  const card = today.pick('Outdoor games');
  const add = card.getByRole('button', { name: /Add to today’s plans: Outdoor games/ });
  const remove = card.getByRole('button', { name: /In today’s plans: Outdoor games/ });
  await add.click();
  await expect(card.getByRole('alert')).toContainText('Couldn’t add');
  await card.getByRole('button', { name: /Try again/ }).click();
  await remove.click();
  await expect(add).toBeVisible();
  await page.getByRole('button', { name: 'Undo' }).click();
  await expect(remove).toBeVisible();
  await expect(today.picks).toHaveCount(2);
  expect(attempts).toBe(3);
});

test('a pending add stays focused, does not submit twice, and the other pick remains usable', async ({
  page,
  today,
}) => {
  let release!: () => void;
  const wait = new Promise<void>((resolve) => {
    release = resolve;
  });
  let posts = 0;
  await page.route('**/api/today/plans', async (route) => {
    posts++;
    await wait;
    await route.fulfill({ status: 201, json: { id: 'plan-a' } });
  });
  await today.open();
  const first = today.planToggle('Splash morning');
  const second = today.planToggle('Outdoor games');
  await first.press('Space');
  await expect(first).toHaveAttribute('aria-busy', 'true');
  await expect(first).toBeDisabled();
  await expect(first).toHaveText('Adding…');
  await expect(second).toBeEnabled();
  await page.keyboard.press('Enter');
  release();
  await expect(first).toHaveAccessibleName(
    'In today’s plans: Splash morning. Select to remove it.',
  );
  await expect(first).toHaveAttribute('aria-pressed', 'true');
  await expect(first).toBeFocused();
  expect(posts).toBe(1);
  await expect(today.status).toContainText('Added “Splash morning” to today’s plans.');
  await page.route('**/api/today/plans/plan-a', (route) => route.fulfill({ status: 204 }));
  await page.getByRole('button', { name: 'Undo' }).click();
  await expect(first).toHaveText('Add to today’s plans');
});

test('a clash explains the overlap and a started outing stays visible with retry', async ({
  page,
  today,
}) => {
  await page.route('**/api/today/plans', (route) =>
    route.request().postDataJSON().eventId === 'a'
      ? route.fulfill({
          status: 409,
          json: {
            clashesWith: {
              title: 'Lunch',
              start: '2026-07-11T11:30:00-04:00',
              end: '2026-07-11T12:30:00-04:00',
            },
          },
        })
      : route.fulfill({ status: 410 }),
  );
  await today.open();
  const first = today.planToggle('Splash morning');
  await first.click();
  await expect(first).toBeDisabled();
  await expect(first).toHaveText('Clashes with your plans');
  await expect(first).toHaveAccessibleDescription('It overlaps Lunch, 11:30 AM – 12:30 PM.');
  await expect(today.status).toContainText('That clashes with Lunch at 11:30 AM.');
  const other = today.pick('Outdoor games');
  await today.planToggle('Outdoor games').click();
  await expect(other.getByRole('alert')).toHaveText('That one has started. Try another.');
  await expect(other.getByRole('button', { name: /Try again/ })).toBeEnabled();
  await expect(today.picks).toHaveCount(2);
});

test('reloading restores the saved plan and removes a clashing alternative', async ({
  page,
  today,
}) => {
  await today.open();
  await expect(today.picks).toHaveCount(2);
  await page.route('**/api/today', (route) =>
    route.fulfill({
      json: {
        ...day,
        picks: [
          {
            ...day.picks[0],
            id: 'b',
            title: 'Outdoor games',
            inTodaysPlans: true,
            todayPlanId: 'saved',
          },
        ],
      },
    }),
  );
  await page.reload();
  await expect(today.picks).toHaveCount(1);
  await expect(today.heading('One good thing today, Ada.')).toBeVisible();
  await expect(today.planToggle('Outdoor games')).toHaveAttribute('aria-pressed', 'true');
});

test('a full day explains the plan conflict and still reports how many outings were checked', async ({
  page,
  today,
}) => {
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [], checkedCount: 2, plansFilledDay: true } }),
  );
  await page.route('**/api/forecast?days=7', (route) => route.fulfill({ json: [] }));
  await today.open();
  await expect(today.main).toContainText('We checked 2 listings');
  await expect(today.main).toContainText('Your plans for today leave no room for more.');
  await expect(today.picks).toHaveCount(0);
});

test('a horizontal swipe reveals the second pick without moving the document', async ({
  page,
  today,
}) => {
  await page.setViewportSize({ width: 360, height: 780 });
  await today.open();
  await expect(today.picks).toHaveCount(2);
  await page.mouse.move(250, 250);
  await page.mouse.wheel(240, 0);
  await expect.poll(async () => (await today.alternative.boundingBox())!.x).toBeCloseTo(20, 0);
  expect(await page.evaluate(() => window.scrollX)).toBe(0);
  await page.mouse.wheel(-240, 0);
  await expect.poll(async () => (await today.picks.first().boundingBox())!.x).toBeCloseTo(20, 0);
});
