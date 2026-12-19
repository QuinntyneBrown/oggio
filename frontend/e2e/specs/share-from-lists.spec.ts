// Acceptance Test
// Traces to: L2-285, L2-292
// Description: Share sits beside every carousel card, Ahead outing and Explore result, and Back returns to the same place in the list.
import type { Page } from '@playwright/test';
import { test as base, expect } from '../fixtures/app';
import { signedIn } from '../fixtures/account';
import { carouselDay, freeToday } from '../fixtures/carousels';
import { day } from '../fixtures/day';
import { asOf, serveEvents, stored } from '../fixtures/events';
import { shareApi } from '../fixtures/share';
import { SharePage } from '../pages/share';

const test = base.extend<{ available: boolean; share: SharePage }>({
  complete: true,
  viewport: { width: 1060, height: 700 },
  available: true,
  share: async ({ api, page, available }, use) => {
    void api;
    await signedIn(page);
    await shareApi(page, { available });
    await use(new SharePage(page));
  },
});

/** A stored event's ID. The same number is the same event. */
const id = (n: number) => n.toString(16).padStart(64, '0');
const number = (events: typeof freeToday.events, first: number) =>
  events.map((event, i) => ({ ...event, id: id(first + i) }));
// "Free today" repeats the events of "This afternoon", as real rows do.
const rows = {
  ...carouselDay,
  carousels: carouselDay.carousels.map((row) => ({
    ...row,
    events: number(
      row.slug === 'free-today' ? carouselDay.carousels[0].events : row.events,
      row.slug === 'swimming' ? 100 : 1,
    ),
  })),
};

async function today(page: Page) {
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  await page.route('**/api/today/carousels', (route) => route.fulfill({ json: rows }));
  await page.route('**/api/today/carousels/free-today', (route) =>
    route.fulfill({ json: { ...freeToday, events: number(freeToday.events, 200) } }),
  );
  await page.route('**/images/missing.jpg', (route) =>
    route.fulfill({ contentType: 'image/jpeg', body: 'not an image' }),
  );
  await page.goto('/today');
}

const outing = (n: number) => ({
  id: id(300 + n),
  title: 'Craft club ' + n,
  venue: 'Community centre',
  url: 'https://example.org/craft',
  start: '2026-07-11T14:00:00-04:00',
  end: '2026-07-11T15:15:00-04:00',
  minutes: 10,
  price: 0,
  category: 'Crafts',
  interests: [],
  provider: 'Toronto recreation',
  audience: 'All ages',
  minAge: 0,
  maxAge: 120,
  verifiedToday: true,
  confidence: 'Verified',
});
async function ahead(page: Page) {
  const pick = { ...day.picks[0], id: id(290) };
  const other = { ...pick, id: id(291), title: 'Puppet show' };
  await page.route('**/api/forecast?days=*', (route) =>
    route.fulfill({ json: [{ ...day, picks: [pick, other], optionCount: 91 }] }),
  );
  await page.route('**/api/discovery**', (route) =>
    route.fulfill({
      json: {
        asOf: '2026-07-11T08:00:00-04:00',
        days: 7,
        travel: 'drive',
        travelLimit: 25,
        timeZone: 'America/Toronto',
        checkedCount: 91,
        events: [
          ...Array.from({ length: 90 }, (_, n) => outing(n)),
          { ...outing(90), title: 'Piano concert' },
        ],
      },
    }),
  );
  await page.goto('/ahead');
}
const places = (page: Page) => page.evaluate(() => window.scrollY);

for (const back of ['the page', 'the browser'])
  test(`a carousel card shares its event, and Back on ${back} finds it again`, async ({
    page,
    share,
  }) => {
    await today(page);
    const row = page.getByRole('region', { name: 'Free today', exact: true });
    const card = row.getByRole('listitem').nth(6);
    const link = card.getByRole('link', { name: 'Share Outing a3', exact: true });
    const track = row.getByRole('list');
    // Its own stop, after the card and its heart, outside its link.
    await card.getByRole('link', { name: /new tab/ }).focus();
    await page.keyboard.press('Tab');
    await expect(card.getByRole('button', { name: 'Save Outing a3' })).toBeFocused();
    await page.keyboard.press('Tab');
    await expect(link).toBeFocused();
    expect(await link.evaluate((x) => !!x.parentElement!.closest('a'))).toBe(false);
    // "Not interested" is the next stop, as it is drawn below Share, and covers none of it.
    await page.keyboard.press('Tab');
    const hide = card.getByRole('button', { name: 'Not interested: Outing a3', exact: true });
    await expect(hide).toBeFocused();
    const box = (await link.boundingBox())!;
    expect((await hide.boundingBox())!.y).toBeGreaterThanOrEqual(box.y + box.height);
    expect(Math.min(box.width, box.height)).toBeGreaterThanOrEqual(44);
    await expect.poll(() => track.evaluate((x) => x.scrollLeft)).toBeGreaterThan(100);
    const before = [await places(page), await track.evaluate((x) => x.scrollLeft)];
    expect(before[0]).toBeGreaterThan(100);
    await link.press('Enter');
    await expect(page).toHaveURL('/share/event/' + id(7));
    await expect(share.title).toBeFocused();
    await expect.poll(() => places(page)).toBe(0);
    if (back === 'the page') await share.link('Back').click();
    else await page.goBack();
    await expect(page).toHaveURL('/today');
    await expect(link).toBeFocused();
    await expect(link).toBeInViewport({ ratio: 1 });
    expect([await places(page), await track.evaluate((x) => x.scrollLeft)]).toEqual(before);
    await expect(page).toHaveTitle('Today · Oggio');
  });

test('a carousel’s own page shares too, and keeps its way back to Today', async ({
  page,
  share,
}) => {
  await today(page);
  const all = page.getByRole('link', { name: 'All 22 in Free today' });
  await all.click();
  const link = page.getByRole('link', { name: 'Share Outing p17', exact: true });
  await link.click();
  await share.person('Luca').check();
  await share.send.click();
  await expect(share.title).toHaveText('Shared with Luca');
  await share.link('Back to the list').click();
  await expect(page).toHaveURL('/today/carousels/free-today');
  await expect(page).toHaveTitle('Free today · Oggio');
  await expect(link).toBeFocused();
  await expect(link).toBeInViewport({ ratio: 1 });
  await page.getByRole('link', { name: 'Today' }).first().click();
  await expect(all).toBeFocused();
});

test('an Ahead search is still there after sharing from it', async ({ page, share }) => {
  await ahead(page);
  await page.getByRole('button', { name: 'Browse 91 outings' }).click();
  const search = page.getByRole('searchbox').or(page.getByRole('textbox')).first();
  await search.fill('craft club');
  await expect(page.getByText(/90 (outings|matches|results)/).first()).toBeVisible();
  const link = page.getByRole('link', { name: 'Share Craft club 61', exact: true });
  await expect(async () => {
    // Keep scroll steps smaller than the viewport so the card cannot be skipped.
    await page.mouse.wheel(0, 500);
    await expect(link).toBeInViewport({ ratio: 1, timeout: 200 });
  }).toPass({ intervals: [50] });
  await page.waitForTimeout(300);
  const before = await places(page);
  await link.click();
  await expect(page).toHaveURL('/share/event/' + id(361));
  await expect(share.person('Luca')).toBeVisible();
  // Moving about and turning the phone must not disturb the list that waits.
  await page.setViewportSize({ width: 1060, height: 640 });
  await page.mouse.wheel(0, 300);
  await share.link('Back').click();
  await expect(page).toHaveURL('/ahead');
  await expect(link).toBeFocused();
  await expect(link).toBeInViewport({ ratio: 1 });
  expect(Math.abs((await places(page)) - before)).toBeLessThan(2);
  await expect(search).toHaveValue('craft club');
  await expect(page).toHaveTitle(/Oggio/);
  // Somewhere else is not a return, so the next visit starts afresh.
  await link.click();
  await page.getByRole('link', { name: 'Today' }).first().click();
  await page.getByRole('link', { name: 'Ahead' }).first().click();
  await expect(page.getByRole('button', { name: 'Browse 91 outings' })).toBeVisible();
});

test('the outings of a day in the month can be shared', async ({ page, share }) => {
  await ahead(page);
  await page.getByRole('tab', { name: 'Next 30 days' }).click();
  await expect(page.getByRole('link', { name: 'Share Splash morning' })).toBeVisible();
  await page.getByRole('link', { name: 'Share Puppet show' }).click();
  await expect(page).toHaveURL('/share/event/' + id(291));
  await share.person('Luca').check();
  await share.send.click();
  await share.link('Back to Ahead').click();
  await expect(page.getByRole('link', { name: 'Share Puppet show' })).toBeFocused();
});

/** Sixty events with the short IDs of an area file, the last of them scored. */
async function explore(page: Page) {
  const time = ['2026-12-18T10:00:00-05:00', '2026-12-18T11:00:00-05:00'] as const;
  const short = (n: number) => n.toString(16).padStart(16, '0');
  await serveEvents(page, {
    'greater-toronto': [
      ...Array.from({ length: 60 }, (_, n) => stored('Lane swim ' + n, [[...time, short(n)]])),
      stored('Winter concert', [[...time, short(99), 88]]),
      // An older answer may not name every event.
      stored('Nameless fair', [[...time]]),
    ],
  });
  await page.clock.setFixedTime(new Date(asOf));
  await page.goto('/explore');
  await page.getByRole('combobox').selectOption('greater-toronto');
  await page.getByRole('button', { name: 'Find events' }).click();
  await expect(page.getByRole('searchbox')).toBeVisible();
}

test('Explore shares any event, scored or not, and keeps its search', async ({ page, share }) => {
  await explore(page);
  await page.getByRole('searchbox').fill('concert');
  await expect(page.getByRole('link', { name: 'Share Winter concert' })).toBeVisible();
  await page.getByRole('searchbox').fill('fair');
  await expect(page.getByRole('heading', { name: 'Nameless fair' })).toBeVisible();
  await expect(page.getByRole('link', { name: /^Share/ })).toHaveCount(0);
  await page.getByRole('searchbox').fill('lane swim');
  // Only rows near the screen are drawn, so follow one event by its name.
  const name = (await page
    .getByRole('link', { name: /^Share Lane swim/ })
    .nth(3)
    .textContent())!.trim();
  const link = page.getByRole('link', { name, exact: true });
  await link.scrollIntoViewIfNeeded();
  expect(await places(page)).toBeGreaterThan(100);
  const before = await places(page);
  await link.click();
  await expect(page).toHaveURL(/\/share\/event\/[\da-f]{16}$/);
  await share.person('Luca').check();
  await share.send.click();
  await share.link('Back to Explore').click();
  await expect(page).toHaveURL('/explore');
  await expect(link).toBeFocused();
  await expect(page.getByRole('searchbox')).toHaveValue('lane swim');
  expect(Math.abs((await places(page)) - before)).toBeLessThan(2);
});

base(
  'Explore sends someone who is not signed in to sign in, then to the same event',
  async ({ page, api }) => {
    void api;
    await shareApi(page);
    await explore(page);
    const link = page.getByRole('link', { name: /^Share Lane swim/ }).first();
    const address = (await link.getAttribute('href'))!;
    expect(address).toMatch(/^\/share\/event\/[\da-f]{16}$/);
    await link.click();
    await expect(page).toHaveURL('/sign-in?return=' + encodeURIComponent(address));
  },
);

test.describe('while sharing is off', () => {
  test.use({ available: false });
  test('no list offers it', async ({ page, share }) => {
    void share;
    await today(page);
    await expect(page.getByRole('link', { name: /Outing a3/ }).first()).toBeAttached();
    await expect(page.getByRole('link', { name: /^Share/ })).toHaveCount(0);
    await ahead(page);
    await page.getByRole('button', { name: 'Browse 91 outings' }).click();
    await expect(page.getByRole('heading', { name: 'Craft club 0', exact: true })).toBeVisible();
    await expect(page.getByRole('link', { name: /^Share/ })).toHaveCount(0);
    await explore(page);
    await expect(page.getByRole('heading', { name: /Lane swim/ }).first()).toBeVisible();
    await expect(page.getByRole('link', { name: /^Share/ })).toHaveCount(0);
  });
});

for (const theme of ['light', 'dark'] as const)
  test(`the lists fit every width in the ${theme} theme`, async ({ page, share }) => {
    await share.useDeviceTheme(theme);
    for (const width of [320, 768, 1280]) {
      await page.setViewportSize({ width, height: 800 });
      await today(page);
      await page.getByRole('link', { name: 'Share Outing a3' }).first().scrollIntoViewIfNeeded();
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await share.accessibilityIssues()).toEqual([]);
      await ahead(page);
      await page.getByRole('button', { name: 'Browse 91 outings' }).click();
      await expect(
        page.getByRole('link', { name: 'Share Craft club 0', exact: true }),
      ).toBeVisible();
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
      expect(await share.accessibilityIssues()).toEqual([]);
    }
  });
