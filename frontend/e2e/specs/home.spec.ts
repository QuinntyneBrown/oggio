// Acceptance Test
// Traces to: L2-001, L2-009, L2-012, L2-013, L2-072, L2-086, L2-117
// Description: Read Welcome before creating a household, then enter a name and choose who lives at home.
import { expect, test } from '../fixtures/app';

test('features Charlie Brown Christmas and waits for Find events before creating a household', async ({
  welcome,
  setup,
  page,
}) => {
  const requests: string[] = [];
  page.on('request', (req) => {
    if (req.url().endsWith('/api/household')) requests.push(req.method());
  });
  await welcome.open();
  await expect(welcome.headline).toHaveCount(1);
  await expect(welcome.brand).toBeVisible();
  await expect(welcome.text('Today’s pick')).toBeVisible();
  await expect(welcome.featured.getByRole('heading')).toHaveText('Charlie Brown Christmas');
  const date = welcome.featured.locator('time');
  await expect(date).toHaveAttribute('datetime', /^2026-12-19/);
  await expect(date).toHaveText(/sat\s*19/i);
  await expect(welcome.featured.getByRole('listitem')).toHaveText([
    '2:00 PM – 3:30 PM',
    'Hugh’s Room Live, Toronto',
    'From $16.37',
  ]);
  await expect(welcome.photo).toHaveAttribute('src', '/images/charlie-brown-christmas.jpg');
  await expect
    .poll(() => welcome.photo.evaluate((img: HTMLImageElement) => img.naturalWidth))
    .toBeGreaterThan(0);
  await expect(welcome.link('Browse public events')).toHaveAttribute('href', '/explore');
  await expect(welcome.link('Collections')).toHaveAttribute('href', '/collections');
  await expect(welcome.link('Places to eat')).toHaveAttribute('href', '/restaurants');
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await page.setViewportSize({ width: 1024, height: 800 });
  await page.emulateMedia({ colorScheme: 'dark' });
  expect(await welcome.accessibilityIssues()).toEqual([]);
  expect(requests).toEqual(['GET']);
  await welcome.header.getByRole('button', { name: 'Find events' }).press('Enter');
  await expect(page).toHaveURL('/setup/about');
  await expect(setup.question("First, who's this for?")).toBeFocused();
  expect(requests).toEqual(['GET', 'POST']);
  await expect(page.getByText('Setting up your household')).toBeVisible();
  await expect(setup.text('1 of 5')).toBeVisible();
  await expect(setup.sections).toHaveCount(5);
  await expect(setup.answer).toHaveAccessibleName('Your first name');
  await expect(setup.answer).toHaveAttribute('placeholder', 'e.g. Maya');
  await expect(setup.answer).toHaveAttribute('autocomplete', 'given-name');
  const choices = setup.choices("Who's at home?").getByRole('radio');
  await expect(choices).toHaveCount(4);
  await expect(setup.radio('Just me')).not.toBeChecked();
  expect(await setup.accessibilityIssues()).toEqual([]);
  for (const width of [320, 576, 1024]) {
    await page.setViewportSize({ width, height: 800 });
    const first = await choices.first().boundingBox();
    const second = await choices.nth(1).boundingBox();
    expect(first!.y === second!.y).toBe(width >= 576);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
  const saves: unknown[] = [];
  page.on('request', (request) => {
    if (request.method() === 'PUT') saves.push(request.postDataJSON());
  });
  await setup.enter(' ');
  await expect(setup.answer).toBeFocused();
  await expect(setup.answer).toHaveAccessibleDescription(
    'Add your first name so we know what to call you.',
  );
  await setup.enter('Maya');
  await expect(setup.radio('Just me')).toBeFocused();
  await expect(setup.choices("Who's at home?")).toHaveAccessibleDescription(
    "Choose who's at home.",
  );
  expect(saves).toEqual([]);
  await setup.key('Space');
  await setup.next();
  await expect(page).toHaveURL('/setup/faith');
  expect(saves).toEqual([{ name: 'Maya', home: 'solo' }]);
});

test('uses the published home event without sending household cookies', async ({
  welcome,
  page,
  context,
  baseURL,
}) => {
  await context.addCookies([{ name: 'oggio-test', value: 'private', url: baseURL! }]);
  let cookie: string | null = 'pending';
  await page.route('**/api/home-pick', async (route) => {
    cookie = await route.request().headerValue('cookie');
    await route.fulfill({
      json: {
        title: 'Winter concert',
        date: '2026-12-22',
        when: '2:00 PM – 3:00 PM',
        location: 'Town Hall, Toronto',
        cost: 'Free',
        image: '/api/home-pick/photo/test',
        alt: 'A choir on stage',
      },
    });
  });
  await page.route('**/api/home-pick/photo/test', (route) =>
    route.fulfill({ path: '../docs/mocks/assets/admin/p1.jpg' }),
  );
  await welcome.open();
  await expect(welcome.heading('Winter concert')).toBeVisible();
  expect(cookie).toBeNull();
  await expect(welcome.photo).toHaveAttribute('src', '/api/home-pick/photo/test');
  await expect(welcome.photo).toHaveAttribute('alt', 'A choir on stage');
  await expect(welcome.featured.locator('time')).toHaveAttribute('datetime', '2026-12-22');
  await expect(welcome.featured.getByRole('listitem')).toHaveText([
    '2:00 PM – 3:00 PM',
    'Town Hall, Toronto',
    'Free',
  ]);
});

test('keeps the original pick after the concert without looking for another event', async ({
  welcome,
  setup,
  page,
}) => {
  const calls: string[] = [];
  page.on('request', (request) => {
    const path = new URL(request.url()).pathname;
    if (path.startsWith('/api/')) calls.push(path);
  });
  await page.clock.setFixedTime(new Date('2026-12-19T18:00:00Z'));
  await welcome.open();
  await expect(welcome.heading('Charlie Brown Christmas')).toBeVisible();
  await page.clock.setFixedTime(new Date('2026-12-20T15:00:00Z'));
  await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  await page.keyboard.press('Tab');
  await expect(welcome.heading('Charlie Brown Christmas')).toBeVisible();
  await page.reload();
  await expect(welcome.heading('Charlie Brown Christmas')).toBeVisible();
  await expect(welcome.text('Today’s pick')).toBeVisible();
  await expect(welcome.link('Browse public events')).toBeVisible();
  expect(calls).toEqual(['/api/household', '/api/home-pick', '/api/household', '/api/home-pick']);
  await welcome.start();
  await expect(page).toHaveURL('/setup/about');
  await expect(setup.question("First, who's this for?")).toBeFocused();
});
