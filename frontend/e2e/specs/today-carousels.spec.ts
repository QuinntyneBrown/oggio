// Acceptance Test
// Traces to: L2-368, L2-085, L2-135, L2-136, L2-137, L2-139, L2-244
// Description: Browse the rows under today's picks: states, layout, cards, scrolling and keyboard.
import type { Page } from '@playwright/test';
import type { CarouselDay } from '@oggio/api';
import { carouselDay, freeToday, manyRows } from '../fixtures/carousels';
import { collection, collectionSlug } from '../fixtures/collection';
import { day } from '../fixtures/day';
import { expect, test as app } from '../fixtures/app';
import { TodayCarouselsPage } from '../pages/today-carousels';
import { appearances, setView } from '../fixtures/reflow';

const test = app.extend<{ rows: TodayCarouselsPage }>({
  // Asking for the page starts the mocked API, which each test then overrides.
  rows: async ({ api, page }, use) => {
    void api;
    await use(new TodayCarouselsPage(page));
  },
});

test.use({ complete: true, viewport: { width: 1060, height: 800 } });

const today = { ...day, travelLimit: 25, travelMode: 'drive' };

/** Answer today's picks and rows. `rows` may be a status to fail the rows with. */
async function serve(page: Page, rows: CarouselDay | number = carouselDay, picks = today) {
  await page.route('**/api/today', (route) => route.fulfill({ json: picks }));
  await page.route('**/api/today/carousels/free-today', (route) =>
    route.fulfill({ json: freeToday }),
  );
  // A listing image that cannot be drawn.
  await page.route('**/images/missing.jpg', (route) =>
    route.fulfill({ contentType: 'image/jpeg', body: 'not an image' }),
  );
  await page.route('**/api/today/carousels', (route) =>
    typeof rows === 'number' ? route.fulfill({ status: rows }) : route.fulfill({ json: rows }),
  );
}

test('follows the picks with a counted, ordered set of rows', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  await expect(rows.section).toContainText('64 more events within a 25-minute drive');
  await expect(rows.section.getByRole('heading', { level: 3 })).toHaveText([
    'This afternoon',
    'Because Leo loves swimming',
    'Free today',
  ]);
  await expect(rows.row('This afternoon')).toContainText('Starts between noon and 5');
  await expect(rows.section).toContainText('That’s today.');
  await expect(rows.weekAhead).toHaveAttribute('href', '/ahead');
  await expect(rows.section.getByText('Via 613cal')).toHaveCount(1);
  await expect(rows.status.filter({ hasText: '64 more events' })).toHaveCount(1);
  expect(await rows.accessibilityIssues()).toEqual([]);
  await rows.weekAhead.click();
  await expect(page).toHaveURL('/ahead');
});

test('cuts a long saved title to one line and still names it in full', async ({ page, rows }) => {
  const title = 'Because you saved The Very Long Winter Lantern Festival and Family Parade';
  const [first, , third] = carouselDay.carousels;
  await serve(page, { ...carouselDay, carousels: [first, { ...third, title }] });
  await page.setViewportSize({ width: 390, height: 800 });
  await rows.open();
  expect(await rows.titleIsCut(title)).toBe(true);
  await expect(rows.all(title)).toHaveAccessibleName('All 22 in ' + title);
});

test('shows nothing when no row qualifies or there is nothing to do', async ({ page, rows }) => {
  await serve(page, { carousels: [], total: 0 });
  const answered = page.waitForResponse('**/api/today/carousels');
  await rows.open();
  await answered;
  await expect(rows.heading('Splash morning')).toBeVisible();
  await expect(rows.section).toHaveCount(0);
  let asked = false;
  await page.route('**/api/today/carousels', (route) => {
    asked = true;
    return route.fulfill({ json: carouselDay });
  });
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...today, picks: [], checkedCount: 3 } }),
  );
  await rows.open();
  await expect(rows.heading('Nothing worth going out for today.')).toBeVisible();
  await expect(rows.section).toHaveCount(0);
  expect(asked).toBe(false);
});

test('keeps the picks usable and still while rows load, fail and retry', async ({ page, rows }) => {
  let release!: () => void;
  const held = new Promise<void>((done) => (release = done));
  let calls = 0;
  await serve(page);
  await page.route('**/api/today/carousels', async (route) => {
    if (++calls === 1) {
      await held;
      // An answer that cannot be read fails the rows just as an error status does.
      return route.fulfill({ json: {} });
    }
    return route.fulfill({ json: carouselDay });
  });
  await rows.open();
  await expect(rows.placeholders).toBeVisible();
  await expect(rows.placeholders.locator('.placeholder')).toHaveCount(3);
  await expect(rows.listing('Splash morning')).toBeVisible();
  const before = await rows.top('Splash morning');
  release();
  await expect(rows.section).toContainText('We couldn’t load the rest of today.');
  await expect(rows.listing('Splash morning')).toBeVisible();
  await rows.retry();
  await expect(rows.row('Free today')).toBeVisible();
  expect(await rows.top('Splash morning')).toBe(before);
  expect(calls).toBe(2);
});

test('draws each card as one link with its time, travel, price and score', async ({
  page,
  rows,
}) => {
  await serve(page);
  await rows.open();
  const cards = rows.cards('This afternoon');
  await expect(cards).toHaveCount(10);
  const picnic = cards.first();
  await expect(picnic).toContainText('4:00 PM · 12 min · $6');
  await expect(picnic).toHaveAccessibleName(
    'Storytelling picnic in the park with the Ottawa Public Library, 4:00 PM, 12-minute drive, $6, Main Library, Oggio score 90, Family favourite',
  );
  // The card opens the event's page here. The organiser's listing has its own link (L2-300).
  await expect(picnic).toHaveAttribute(
    'href',
    '/e/storytelling-picnic-in-the-park-with-the-ottawa-public-library-main-library-picnic',
  );
  await expect(picnic).not.toHaveAttribute('target');
  const listing = rows.organiser('Storytelling picnic in the park with the Ottawa Public Library');
  await expect(listing).toHaveAttribute('href', 'https://example.org/picnic');
  await expect(listing).toHaveAttribute('target', '_blank');
  await expect(listing).toHaveAttribute('rel', 'noopener noreferrer');
  await expect(picnic.locator('img')).toHaveAttribute('alt', '');
  await expect(picnic.locator('img')).toHaveAttribute('loading', 'lazy');
  await expect(cards.nth(1)).toContainText('1:30 PM · 12 min · Check price');
  await expect(cards.nth(1)).toHaveAccessibleName(/12-minute walk.*New: not enough to score yet/);
  await expect(cards.nth(1)).toContainText('New');
  // A broken listing image gives way to the illustration.
  await expect(cards.nth(1).locator('og-landscape')).toBeAttached();
  await expect(cards.nth(2)).toContainText('Sun 9:00 AM · 12 min · $35');
  await expect(cards.nth(2)).toHaveAccessibleName(/Sunday 9:00 AM/);
  await expect(cards.nth(3)).toContainText('Free');
  await expect(cards.nth(3)).toContainText('1:30 PM · 12 min');
  await expect(cards.nth(3)).not.toContainText('min · Free');
});

test('shows the cover photo the team chose for an event', async ({ page, rows }) => {
  const photo = '/api/events/0123456789abcdef/photos/6f1c2b3a4d5e6f708192a3b4c5d6e7f8?w=640';
  const [first, ...rest] = carouselDay.carousels;
  const [lead, ...others] = first.events;
  await serve(page, {
    ...carouselDay,
    carousels: [{ ...first, events: [{ ...lead, imagePath: photo }, ...others] }, ...rest],
  });
  await page.route('**/api/events/*/photos/*', (route) =>
    route.fulfill({ path: 'projects/oggio/public/images/charlie-brown-christmas.jpg' }),
  );
  await rows.open();
  const card = rows.cards('This afternoon').first();
  await expect(card.locator('img')).toHaveAttribute('src', photo);
  await expect(card.locator('img')).toHaveJSProperty('complete', true);
  await expect(card.locator('og-landscape')).not.toBeAttached();
});

test('offers the whole carousel only when there is more to show', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  await expect(rows.all('Free today')).toHaveAccessibleName('All 22 in Free today');
  await expect(rows.seeAll('Free today')).toHaveText('See all 22');
  await expect(rows.seeAll('Free today').locator('og-icon')).toBeVisible();
  const accent = await page.evaluate(() => {
    const probe = document.body.appendChild(document.createElement('i'));
    probe.style.color = 'var(--color-fg-accent)';
    const { color } = getComputedStyle(probe);
    probe.remove();
    return color;
  });
  await expect(rows.all('Free today')).toHaveCSS('color', accent);
  await expect(rows.all('Because Leo loves swimming')).toHaveCount(0);
  await expect(rows.seeAll('Because Leo loves swimming')).toHaveCount(0);
  await expect(rows.items('Because Leo loves swimming')).toHaveCount(3);
  await rows.all('Free today').click();
  await expect(page).toHaveURL('/today/carousels/free-today');
  await expect(rows.title).toHaveText('Free today');
});

test('sizes standard and wide cards and moves by the buttons', async ({ page, rows }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await serve(page);
  await rows.open();
  expect(await rows.cardWidth('Free today')).toBe(172);
  expect(await rows.cardWidth('This afternoon')).toBe(280);
  await expect(rows.arrow('Free today', 'back')).toBeDisabled();
  await expect(rows.list('Free today')).toHaveCSS('scroll-snap-type', 'x mandatory');
  await expect(rows.list('Free today')).toHaveCSS('column-gap', '12px');
  await expect(rows.items('Free today').first()).toHaveCSS('scroll-snap-align', 'start');
  await expect(rows.cardArt('Free today')).toHaveCSS('aspect-ratio', '4 / 3');
  await expect(rows.cardArt('This afternoon')).toHaveCSS('aspect-ratio', '16 / 10');
  await rows.scrollRow('Free today', 'forward');
  await expect.poll(() => rows.position('Free today')).toBeGreaterThan(300);
  await expect(rows.arrow('Free today', 'back')).toBeEnabled();
  await rows.rowToEnd('Free today');
  await expect(rows.arrow('Free today', 'forward')).toBeDisabled();
  await page.setViewportSize({ width: 390, height: 800 });
  await expect(rows.arrow('Free today', 'back')).toBeHidden();
  expect(await rows.cardWidth('Free today')).toBe(148);
  expect(await rows.cardWidth('This afternoon')).toBe(248);
  // The row runs to the screen's edges and its first card keeps to the page margin.
  expect(await rows.edges('Because Leo loves swimming')).toEqual({
    list: [0, 390],
    card: await rows.margin(),
  });
});

test('takes the keyboard through a row and brings each card into view', async ({ page, rows }) => {
  await serve(page);
  await rows.open();
  await rows.all('Free today').focus();
  await page.keyboard.press('Tab');
  await expect(rows.arrow('Free today', 'forward')).toBeFocused();
  await page.keyboard.press('Tab');
  await expect(rows.cards('Free today').first()).toBeFocused();
  await rows.focusCard('Free today', 9);
  await expect(rows.cards('Free today').nth(9)).toBeInViewport({ ratio: 1 });
  // The organiser's listing follows its card (L2-300 criterion 2).
  await page.keyboard.press('Tab');
  await expect(
    rows
      .items('Free today')
      .nth(9)
      .getByRole('link', { name: /on the organiser’s site/ }),
  ).toBeFocused();
  // Each card is followed by its "Not interested" button (L2-311).
  await page.keyboard.press('Tab');
  const hide = rows
    .items('Free today')
    .nth(9)
    .getByRole('button', { name: /^Not interested: / });
  await expect(hide).toBeFocused();
  await expect(hide).toBeInViewport({ ratio: 1 });
  await page.keyboard.press('Tab');
  await expect(rows.seeAll('Free today')).toBeFocused();
  await expect(rows.seeAll('Free today')).toBeInViewport({ ratio: 1 });
});

for (const appearance of appearances) {
  test(`fits fifteen rows from 320 px in ${appearance.name}`, async ({ page, rows }) => {
    await setView(page, { width: 320, height: 700 }, appearance);
    await serve(page, manyRows);
    await rows.open();
    await expect(rows.rows).toHaveCount(15);
    await expect(rows.section).toContainText('1 more event within a 25-minute drive');
    await rows.expectNoSidewaysScroll();
    // A part of the next card shows that there is more.
    await rows.showRow('A carousel with quite a long title, number 0');
    const next = rows.cards('A carousel with quite a long title, number 0').nth(1);
    await expect(next).toBeInViewport();
    await expect(next).not.toBeInViewport({ ratio: 1 });
    await setView(page, { width: 640, height: 400 }, appearance);
    await rows.expectNoSidewaysScroll();
    await setView(page, { width: 1440, height: 900 }, appearance);
    await rows.expectNoSidewaysScroll();
    expect(await rows.accessibilityIssues()).toEqual([]);
  });
}

// Acceptance Test. Traces to: L2-085 criterion 1
test('keeps the blank rows inside a narrow screen with enlarged text', async ({ page, rows }) => {
  await page.setViewportSize({ width: 320, height: 780 });
  await serve(page);
  await page.route('**/api/today/carousels', () => undefined);
  await rows.open();
  await expect(rows.placeholders).toBeVisible();
  await page.addStyleTag({ content: ':root { font-size: 200% }' });
  await rows.expectNoSidewaysScroll();
});

for (const state of ['loading', 'failed']) {
  test(`says nothing about rows while Today is ${state}`, async ({ page, rows }) => {
    await serve(page);
    await page.route('**/api/today', (route) =>
      state === 'loading' ? undefined : route.fulfill({ json: {} }),
    );
    await rows.open();
    if (state === 'loading') await expect(rows.loading).toBeVisible();
    else await expect(rows.text('We couldn’t check today’s plans.')).toBeVisible();
    await expect(rows.section).toHaveCount(0);
  });
}

test('live collection titles open the source on a quiet day, independently of All', async ({
  page,
  rows,
}) => {
  const [first, second] = carouselDay.carousels;
  const live = { ...first, title: 'Summer outings', collectionSlug };
  const result = {
    unfiltered: true,
    total: 36,
    carousels: [live, { ...second, title: 'Rainy days', count: 0, events: [] }],
  };
  const quiet = { ...today, picks: [], checkedCount: 3, unfilteredCarousels: true };
  await serve(page, result, quiet);
  await page.route('**/api/collections/' + collectionSlug, (route) =>
    route.fulfill({ json: collection }),
  );
  await rows.open();
  await expect(rows.heading('Browse events')).toBeVisible();
  await expect(rows.row('Rainy days')).toContainText('No events yet.');
  await expect(rows.row('Rainy days').getByRole('button')).toHaveCount(0);
  await expect(rows.row(live.title)).toContainText('Jul 12');
  await expect(rows.all(live.title)).toHaveAttribute('href', '/today/carousels/this-afternoon');
  const link = rows.row(live.title).getByRole('link', { name: live.title, exact: true });
  await expect(link).toHaveAttribute('href', '/c/' + collectionSlug);
  await link.press('Enter');
  await expect(page).toHaveURL('/c/' + collectionSlug);
  await expect(rows.heading(collection.name)).toBeVisible();
});

test('filtered collection titles still link to their collection', async ({ page, rows }) => {
  const item = { ...carouselDay.carousels[0], collectionSlug };
  await serve(page, { total: item.count, carousels: [item] });
  await page.route('**/api/collections/' + collectionSlug, (route) =>
    route.fulfill({ json: collection }),
  );
  await rows.open();
  await rows.row(item.title).getByRole('link', { name: item.title, exact: true }).click();
  await expect(page).toHaveURL('/c/' + collectionSlug);
});
