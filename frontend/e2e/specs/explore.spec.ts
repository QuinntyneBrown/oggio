// Acceptance Test
// Traces to: L2-062, L2-072, L2-076, L2-086, L2-112, L2-281, L2-282, L2-283, L2-284
// Description: Anyone chooses an area and searches every event Oggio has stored for it.
import { hold } from '../fixtures/announcements';
import { areaFile, asOf, raptors, serveEvents, stored, toronto } from '../fixtures/events';
import { expect, test } from '../fixtures/pages';

test.use({ timezoneId: 'Asia/Tokyo' });
test.beforeEach(({ page }) => page.clock.setFixedTime(new Date(asOf)));

for (const [width, colorScheme] of [
  [1024, 'light'],
  [320, 'dark'],
] as const) {
  test(`finds every event in an area with no account at ${width} px in ${colorScheme}`, async ({
    explore,
    page,
    context,
    baseURL,
  }) => {
    await page.setViewportSize({ width, height: 800 });
    await page.emulateMedia({ colorScheme });
    const errors: string[] = [];
    const elsewhere: string[] = [];
    page.on('pageerror', (error) => errors.push(error.message));
    page.on('console', (message) => {
      if (message.type() === 'error') errors.push(message.text());
    });
    page.on('request', (request) => {
      if (!request.url().startsWith(baseURL!) && !request.url().startsWith('data:'))
        elsewhere.push(request.url());
    });
    const asked = await serveEvents(page);
    await explore.open();
    await expect(page).toHaveTitle('Find local events · Oggio');
    await expect(explore.title).toHaveText('Find local events');
    await expect(explore.link('Back to Oggio')).toHaveAttribute('href', '/');
    await expect(explore.find).toBeDisabled();
    await expect(explore.area.getByRole('option')).toHaveText([
      'Choose an area',
      'Greater Toronto',
      'Hamilton & Burlington',
    ]);
    // One list and one button are all there is to choose.
    await expect(explore.main.getByRole('combobox')).toHaveCount(1);
    await expect(explore.main.getByRole('button')).toHaveCount(1);
    expect(await explore.accessibilityIssues()).toEqual([]);

    await explore.area.selectOption({ label: 'Greater Toronto' });
    expect(asked).toEqual(['areas']);
    await explore.find.click();
    await expect(explore.heading('Greater Toronto')).toBeVisible();
    await expect(explore.search.outcome).toHaveText('7 events');
    expect(asked).toEqual(['areas', 'greater-toronto']);

    // Two months away and last checked by an import: both old limits would have hidden it.
    await explore.search.box.fill('raptors');
    await expect(explore.search.outcome).toHaveText('2 events');
    if (width < 768) await explore.search.filters.click();
    await explore.search.day.fill('2027-02-16');
    const card = page.getByRole('article', { name: raptors.title });
    await expect(explore.results).toHaveCount(1);
    await expect(card).toContainText('Tue, Feb 16, 2027');
    await expect(card).toContainText('10:00 am – 5:30 pm');
    await expect(card).toContainText('Royal Ontario Museum');
    await expect(card).toContainText('Ages 5+');
    await expect(card).toContainText('Check price');
    await expect(card).toContainText('Last checked Dec 16');
    await expect(card).not.toContainText(/verified|min (drive|walk)|check source/i);
    await expect(card.getByRole('link', { name: /See the listing/ })).toHaveAttribute(
      'href',
      raptors.url,
    );

    // It is the whole range that can be picked, and nothing that needs a home.
    await expect(explore.search.day).toHaveAttribute('min', '2026-12-16');
    await expect(explore.search.day).toHaveAttribute('max', '2027-03-16');
    await expect(explore.button('Within 15 min')).toHaveCount(0);
    await expect(explore.search.sort.getByRole('option')).toHaveText([
      'Variety',
      'One per day',
      'Soonest',
      'Highest price',
      'Lowest price',
      'Memorable',
      'Casual',
    ]);
    await expect(explore.main).not.toContainText(/outing/i);
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth),
    ).toBeLessThanOrEqual(0);
    expect(await explore.accessibilityIssues()).toEqual([]);

    expect(asked).toEqual(['areas', 'greater-toronto']);
    expect(elsewhere).toEqual([]);
    expect(await context.cookies()).toEqual([]);
    expect(await page.evaluate(() => [localStorage.length, sessionStorage.length])).toEqual([0, 0]);
    expect(errors).toEqual([]);
  });
}

test('searches words, dates and times over the whole range without another request', async ({
  explore,
  page,
}) => {
  const asked = await serveEvents(page);
  await explore.open();
  await explore.findIn('Greater Toronto');
  await expect(explore.search.outcome).toHaveText('7 events');
  const { box, outcome } = explore.search;
  const titles = explore.results.getByRole('heading');
  for (const [words, found] of [
    ['tomorrow after 3 pm', ['Leisure swim']],
    ['March 16', ['March Break pottery']],
    ['in March', ['March Break pottery']],
    ['march break', ['March Break pottery']],
    // January alone, not everything after it.
    ['next month', ['Winter festival concert']],
    ['free swimming', ['Leisure swim', 'Leisure swim']],
    ['dinosaurs for ages 4 and 8', []],
    ['pottery for age 8', ['March Break pottery']],
  ] as const) {
    await box.fill(words);
    await expect(titles, words).toHaveText([...found]);
  }
  await box.fill('trapeze');
  await expect(outcome).toContainText('Nothing matches. Try a different day or clear the filters.');
  await explore.button('Clear filters').first().click();
  await expect(outcome).toHaveText('7 events');
  await explore.search.filters.click();
  await explore.search.sort.selectOption('price-high');
  await expect(titles.first()).toHaveText('Winter festival concert');
  await expect(
    page.getByRole('button', { name: 'Oggio score 88, Family favourite' }),
  ).toBeVisible();
  expect(asked).toEqual(['areas', 'greater-toronto']);
});

test('says when a source gives no time, no end and no recent check', async ({ explore, page }) => {
  await serveEvents(page);
  await explore.open();
  await explore.findIn('Greater Toronto');
  const choir = page.getByRole('article', { name: 'Holiday choir' });
  await expect(choir).toContainText('Date only · check start time');
  await expect(choir).not.toContainText('12:00 am');
  const concert = page.getByRole('article', { name: 'Winter festival concert' });
  await expect(concert).toContainText('7:00 pm · end unlisted');
  await expect(concert).toContainText('Last checked Dec 2');
  // Its time is unknown, so a search for a time leaves it out.
  await explore.search.box.fill('choir in the morning');
  await expect(explore.results).toHaveCount(0);
});

test('says what to check when a time may be wrong', async ({ explore, page }) => {
  await serveEvents(page, {
    'greater-toronto': [
      stored('Hockey game', [['2026-12-19T19:00:00-05:00', null]], { check: 'start time' }),
      stored('Story time', [['2026-12-23T10:30:00-05:00', '2026-12-23T11:00:00-05:00']]),
      // A holiday probably closes the branch.
      stored('Story time', [['2026-12-24T10:30:00-05:00', '2026-12-24T11:00:00-05:00']], {
        check: 'opening hours',
      }),
    ],
  });
  await explore.open();
  await explore.findIn('Greater Toronto');
  await expect(page.getByRole('article', { name: 'Hockey game' })).toContainText(
    '7:00 pm · end unlisted · check start time',
  );
  const [wednesday, thursday] = [0, 1].map((n) =>
    page.getByRole('article', { name: 'Story time' }).nth(n),
  );
  await expect(thursday).toContainText('10:30 am – 11:00 am · check opening hours');
  await expect(wednesday).toContainText('10:30 am – 11:00 am');
  await expect(wednesday).not.toContainText('opening hours');
});

test('keeps an event until it ends, then lets it go', async ({ explore, page }) => {
  await serveEvents(page);
  await explore.open();
  await explore.findIn('Greater Toronto');
  // It began half an hour ago and has half an hour left.
  await explore.search.box.fill('swim today');
  await expect(explore.results).toHaveCount(1);
  await page.clock.setFixedTime(new Date('2026-12-16T15:31:00-05:00'));
  await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  await expect(explore.results).toHaveCount(0);
});

test('replaces one area with another and keeps the search', async ({ explore, page }) => {
  const asked = await serveEvents(page);
  await explore.open();
  await explore.findIn('Greater Toronto');
  await expect(explore.search.outcome).toHaveText('7 events');
  await explore.search.box.fill('building');
  await expect(explore.results).toHaveCount(0);
  await explore.area.selectOption({ label: 'Hamilton & Burlington' });
  // Nothing changes until Find events is pressed.
  await expect(explore.heading('Greater Toronto')).toBeVisible();
  const arrived = await hold(page, '**/api/events?*');
  await explore.find.press('Enter');
  await expect(explore.heading('Greater Toronto')).toHaveCount(0);
  await expect(explore.status).toHaveText('Finding events…');
  await expect(explore.finding).toBeFocused();
  arrived();
  await expect(explore.heading('Hamilton & Burlington')).toBeVisible();
  await expect(explore.search.box).toHaveValue('building');
  await expect(explore.results.getByRole('heading')).toHaveText(['Block building']);
  await expect(explore.find).toBeFocused();
  expect(asked).toEqual(['areas', 'greater-toronto', 'hamilton-burlington']);
});

test('says what could not be loaded, keeps the area and tries again', async ({ explore, page }) => {
  const asked = await serveEvents(page);
  await page.route('**/api/events/areas', (r) => r.fulfill({ status: 503 }), { times: 1 });
  await page.route('**/api/events?*', (r) => r.fulfill({ status: 503 }), { times: 1 });
  await explore.open();
  await expect(explore.alert).toContainText('We couldn’t load the areas.');
  await expect(explore.alert).toContainText('Check your connection and try again.');
  await expect(explore.area).toBeDisabled();
  expect(await explore.accessibilityIssues()).toEqual([]);
  await explore.retry.press('Enter');
  await expect(explore.area).toBeEnabled();
  await expect(explore.alert).toHaveCount(0);
  await explore.findIn('Greater Toronto');
  await expect(explore.alert).toContainText('We couldn’t load events.');
  await expect(explore.area).toHaveValue('greater-toronto');
  await explore.retry.press('Enter');
  await expect(explore.search.outcome).toHaveText('7 events');
  await expect(explore.alert).toHaveCount(0);
  await expect(explore.find).toBeFocused();
  expect(asked).toEqual(['areas', 'greater-toronto']);
});

test('says so when no area has an event', async ({ explore, page }) => {
  await serveEvents(page, {});
  const ready = await hold(page, '**/api/events/areas');
  await explore.open();
  await expect(explore.status).toHaveText('Loading areas…');
  await expect(explore.area).toBeDisabled();
  ready();
  await expect(explore.heading('No events yet')).toBeVisible();
  await expect(explore.area).toHaveCount(0);
  await expect(explore.find).toHaveCount(0);
  expect(await explore.accessibilityIssues()).toEqual([]);
});

test('says so when the last event in an area has ended', async ({ explore, page }) => {
  await serveEvents(page);
  await explore.open();
  // The list of areas can be a minute older than the events.
  await page.route('**/api/events?*', (route) =>
    route.fulfill({ json: areaFile('hamilton-burlington', []) }),
  );
  await explore.findIn('Hamilton & Burlington');
  await expect(explore.search.outcome).toContainText(
    'Nothing is coming up here right now. Try another area.',
  );
  await expect(explore.search.outcome).not.toContainText('Nothing matches');
  await expect(explore.area).toBeEnabled();
  expect(await explore.accessibilityIssues()).toEqual([]);
});

test('starts the new day with fresh events and the same search', async ({ explore, page }) => {
  const asked = await serveEvents(page);
  await explore.open();
  await explore.findIn('Greater Toronto');
  await explore.search.box.fill('swim tomorrow');
  await expect(explore.results.locator('time')).toHaveText(['Thu, Dec 17']);
  await page.route('**/api/events?*', (route) =>
    route.fulfill({
      json: areaFile(
        'greater-toronto',
        [stored('Lane swim', [['2026-12-18T07:00:00-05:00', '2026-12-18T08:00:00-05:00']])],
        '2026-12-17T08:00:00-05:00',
      ),
    }),
  );
  await page.clock.setFixedTime(new Date('2026-12-17T08:00:00-05:00'));
  await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  await expect(explore.results.getByRole('heading')).toHaveText(['Lane swim']);
  await expect(explore.search.box).toHaveValue('swim tomorrow');
  expect(asked).toEqual(['areas', 'greater-toronto']);
});

test('an unavailable account service leaves Explore working', async ({ explore, page }) => {
  const requests: string[] = [];
  await page.route('**/api/**', (route) => {
    requests.push(new URL(route.request().url()).pathname);
    return route.fulfill({ status: 503 });
  });
  await serveEvents(page);
  await page.goto('/today');
  await page.getByRole('link', { name: 'Browse public events' }).click();
  await expect(page).toHaveURL('/explore');
  await explore.findIn('Greater Toronto');
  await expect(explore.search.outcome).toHaveText('7 events');
  // Opening Today asks for the household and the picks together. Explore asks for neither,
  // only whether events can be shared, and it works without an answer.
  expect(requests.sort()).toEqual(['/api/household', '/api/share', '/api/today']);
});

test('scrolls through 25,000 events over two years and searches them all', async ({
  explore,
  page,
}) => {
  test.slow();
  const day = (index: number) =>
    new Date(Date.UTC(2026, 11, 17 + (index % 700))).toISOString().slice(0, 10);
  const many = Array.from({ length: 2500 }, (_, group) =>
    stored(
      toronto[group % 4].title + ' ' + group,
      Array.from({ length: 10 }, (_, i) => {
        const date = day(group * 7 + i * 61);
        return [date + 'T10:00:00-05:00', date + 'T11:00:00-05:00'];
      }),
    ),
  );
  await serveEvents(page, { 'greater-toronto': many });
  await explore.open();
  await explore.findIn('Greater Toronto');
  await expect(explore.search.outcome).toHaveText('25,000 events');
  // One move to the end gets there, even though thousands of rows have never been measured.
  await page.evaluate(() => window.scrollTo(0, document.documentElement.scrollHeight));
  const last = page.locator('li[aria-posinset="25000"]');
  await expect(last).toBeVisible();
  await expect(last).toHaveAttribute('aria-setsize', '25000');
  expect(await explore.results.count()).toBeLessThanOrEqual(60);
  await explore.search.filters.click();
  await explore.search.sort.selectOption('daily');
  await expect(explore.search.outcome).toContainText('One per day from 25,000 matches');
  await explore.search.box.fill('pottery 2499');
  await expect(explore.search.outcome).toContainText('10 events');
});
