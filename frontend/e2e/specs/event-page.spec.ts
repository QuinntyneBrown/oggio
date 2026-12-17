// Acceptance Test
// Traces to: L2-293, L2-294, L2-295, L2-296, L2-297, L2-298, L2-300, L2-302
// Description: Browse and share an outing across themes and widths as a visitor or household.
import { test, expect, type Page } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { readFile } from 'node:fs/promises';

const story = {
  id: '0123456789abcdef',
  kind: 'event',
  title: 'Animal tales storytime',
  slug: 'animal-tales-0123456789abcdef',
  when: 'Sat 19 December · 11:00 AM',
  start: '2026-12-19T16:00:00Z',
  venue: 'Ottawa Library',
  price: 0,
  dates: [],
  nearby: [],
  details: {},
  photos: [],
};
async function open(page: Page, data: object | null, member = false) {
  await page.route('**/api/event-pages/**', (route) => {
    const url = new URL(route.request().url());
    if (url.pathname.endsWith('/member'))
      return member
        ? route.fulfill({
            json: { available: true, minutes: 12, mode: 'drive', interests: ['Books'] },
          })
        : route.fulfill({ status: 204 });
    if (url.pathname.endsWith('/sender')) return route.fulfill({ status: 204 });
    return data ? route.fulfill({ json: data }) : route.fulfill({ status: 404 });
  });
  await page.goto('/e/' + story.slug + '?from=Forged');
}
for (const theme of ['light', 'dark'] as const) {
  test('Public facts, keyboard, gallery and responsive sharing in ' + theme, async ({ page }) => {
    await page.emulateMedia({ colorScheme: theme });
    await open(page, {
      ...story,
      category: 'Books',
      area: 'Ottawa',
      url: 'https://example.org/event',
      photos: ['Story circle', 'Crafts'].map((alt) => ({
        src: '/images/charlie-brown-christmas.jpg?' + alt,
        alt,
      })),
      details: {
        about: 'Stories for families',
        summary: 'Read with the librarian.',
        goodToKnow: 'Free admission',
        bus: 'Library stop',
        organiser: 'Ottawa Library',
      },
      score: 92,
    });
    await expect(page.getByRole('heading', { name: story.title })).toBeVisible();
    await expect(page.getByText(/Forged/)).toHaveCount(0);
    await page.getByRole('button', { name: 'Crafts' }).click();
    await expect(page.getByRole('button', { name: 'Crafts' })).toHaveAttribute(
      'aria-pressed',
      'true',
    );
    for (const width of [320, 576, 768, 992, 1280]) {
      await page.setViewportSize({ width, height: 840 });
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
        width,
      );
      if (width >= 992)
        expect(
          await page.locator('h1').evaluate((el) => el.getBoundingClientRect().left),
        ).toBeGreaterThan(width / 2);
      const violations = (await new AxeBuilder({ page }).analyze()).violations;
      expect(violations.map((v) => [v.id, v.nodes.map((n) => n.target)])).toEqual([]);
    }
    const share = page.getByRole('button', { name: 'Share', exact: true });
    await share.click();
    await expect(page.getByRole('dialog')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Email' })).toHaveAttribute('href', /^mailto:/);
    await expect(page.getByRole('textbox')).toHaveValue('https://oggio.ca/e/' + story.slug);
    expect((await new AxeBuilder({ page }).analyze()).violations.map((v) => v.id)).toEqual([]);
    await page.keyboard.press('Escape');
    await expect(share).toBeFocused();
  });
}
test('Bare facts and member travel, calendar, sharing fallback', async ({ page }) => {
  await open(page, story, true);
  await expect(page.getByText('Why it fits your family')).toBeVisible();
  await expect(page.getByText('12 min drive from home')).toBeVisible();
  await expect(page.getByText('About', { exact: true })).toHaveCount(0);
  await expect(page.locator('og-event-gallery')).toHaveCount(0);
  const result = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Add to calendar' }).click();
  const download = await result;
  expect(await readFile(await download.path(), 'utf8')).toContain('DTSTART:20261219T160000Z');
  await page.getByRole('button', { name: 'Share' }).click();
  await expect(page.getByRole('link', { name: 'Email' })).toHaveAttribute(
    'href',
    '/share/event/' + story.id,
  );
  await page.evaluate(() => {
    Object.defineProperty(navigator, 'share', { value: undefined });
    Object.defineProperty(navigator, 'clipboard', { value: undefined });
  });
  await page.getByRole('button', { name: 'More' }).click();
  await expect(page.getByRole('textbox')).toBeFocused();
  await expect(page.getByText(/Copy the selected/)).toBeVisible();
});
test('Household without a home keeps member actions and omits unknown travel and fit', async ({
  page,
}) => {
  await open(page, story);
  await page.route('**/api/event-pages/*/member', (route) =>
    route.fulfill({ json: { available: true, interests: [], minutes: null } }),
  );
  await page.reload();
  await expect(page.getByRole('link', { name: /Today/ })).toBeVisible();
  await expect(page.getByRole('heading', { name: story.title })).toBeVisible();
  await expect(page.getByText(/Why it fits|Getting there|Find your family/)).toHaveCount(0);
  await page.getByRole('button', { name: 'Share' }).click();
  await expect(page.getByRole('link', { name: 'Email' })).toHaveAttribute(
    'href',
    '/share/event/' + story.id,
  );
});

for (const [status, label] of [
  ['sold-out', 'Sold out'],
  ['cancelled', 'Cancelled'],
  ['finished', 'This event has finished'],
  ['missing', "We can't find that event"],
]) {
  test('State ' + status, async ({ page }) => {
    await open(page, status === 'missing' ? null : { ...story, status });
    await expect(page.getByText(label, { exact: true })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Add to calendar' })).toHaveCount(0);
  });
}

test('Clean links for clipboard, WhatsApp and the native device sheet', async ({ page }) => {
  await open(page, {
    ...story,
    price: 12,
    url: 'https://example.org/book',
    nearby: [{ ...story, slug: 'other', title: 'More stories' }],
  });
  await expect(page.getByRole('link', { name: /Book on the organiser/ })).toHaveAttribute(
    'href',
    'https://example.org/book',
  );
  await expect(page.getByRole('link', { name: /More stories/ })).toHaveAttribute(
    'href',
    '/e/other',
  );
  const address = 'https://oggio.ca/e/' + story.slug;
  await page.evaluate(() => {
    Object.defineProperty(navigator, 'clipboard', {
      value: {
        writeText: async (value: string) => {
          document.body.dataset['copied'] = value;
        },
      },
    });
    Object.defineProperty(navigator, 'share', {
      value: async (data: ShareData) => {
        document.body.dataset['shared'] = JSON.stringify(data);
      },
    });
  });
  await page.getByRole('button', { name: 'Share', exact: true }).click();
  await page.getByRole('button', { name: 'Copy' }).click();
  await expect(page.getByRole('status')).toHaveText('Link copied');
  await expect(page.locator('body')).toHaveAttribute('data-copied', address);
  await expect(page.getByRole('link', { name: 'WhatsApp' })).toHaveAttribute(
    'href',
    'https://wa.me/?text=' + encodeURIComponent(story.title + ' ' + address),
  );
  await page.getByRole('button', { name: 'More' }).click();
  await expect(page.locator('body')).toHaveAttribute(
    'data-shared',
    JSON.stringify({ title: story.title, url: address }),
  );
});
