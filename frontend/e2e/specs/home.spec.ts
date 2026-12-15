// Acceptance Test
// Traces to: L2-001, L2-009, L2-012, L2-013, L2-072, L2-086
// Description: Read Welcome before creating a household, then enter a name and choose who lives at home.
import { expect, test } from '../fixtures/app';

test('features a public event and waits for Find events before creating a household', async ({
  welcome,
  setup,
  page,
  context,
  baseURL,
}) => {
  await context.addCookies([{ name: 'private-test', value: 'not-for-listings', url: baseURL! }]);
  const featured = page.waitForRequest('**/api/featured');
  const requests: string[] = [];
  page.on('request', (req) => {
    if (req.url().endsWith('/api/household')) requests.push(req.method());
  });
  await welcome.open();
  await expect(welcome.headline).toHaveCount(1);
  expect(await (await featured).headerValue('cookie')).toBeNull();
  await expect(welcome.brand).toBeVisible();
  await expect(welcome.text("Today's pick")).toBeVisible();
  await expect(welcome.featured.getByRole('heading', { name: 'Family storytime' })).toBeVisible();
  await expect(welcome.featured.locator('.landing__date')).toHaveText(/sat\s*11/i);
  await expect(welcome.featured).toContainText('2:00 PM – 3:00 PM');
  await expect(welcome.featured).toContainText('Riverdale Branch, Toronto');
  await expect(welcome.featured).toContainText('Free');
  await expect(page.getByRole('link', { name: /Toronto Public Library/ })).toHaveAttribute(
    'href',
    'https://tpl.bibliocommons.com/events/0123456789abcdef01234567',
  );
  await expect
    .poll(() => welcome.photo.evaluate((img: HTMLImageElement) => img.naturalWidth))
    .toBeGreaterThan(0);
  await expect(welcome.link('Browse public events')).toHaveAttribute('href', '/explore');
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await page.setViewportSize({ width: 1024, height: 800 });
  await page.emulateMedia({ colorScheme: 'dark' });
  expect(await welcome.accessibilityIssues()).toEqual([]);
  expect(requests).toEqual(['GET']);
  await welcome.header.getByRole('button', { name: 'Find events' }).press('Enter');
  await expect(setup.question("First, who's this for?")).toBeFocused();
  expect(requests).toEqual(['GET', 'POST']);
  await expect(page.getByText('Setting up your household')).toBeVisible();
  await expect(setup.text('1 of 5')).toBeVisible();
  await expect(setup.sections).toHaveCount(5);
  await expect(setup.answer).toHaveAccessibleName('Your first name');
  await expect(setup.answer).toHaveAttribute('placeholder', 'e.g. Maya');
  await expect(setup.answer).toHaveAttribute('autocomplete', 'given-name');
  await setup.enter(' ');
  await expect(setup.alert).toContainText('Add your first name');
  await setup.enter('Maya');
  await expect(setup.question("Who's at home?")).toBeVisible();
  const choices = setup.radios;
  await expect(choices).toHaveCount(4);
  for (const width of [320, 576, 1024]) {
    await page.setViewportSize({ width, height: 800 });
    const first = await choices.first().boundingBox();
    const second = await choices.nth(1).boundingBox();
    expect(first!.y === second!.y).toBe(width >= 576);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});

test('retires a started event and checks again when the visitor returns', async ({
  welcome,
  page,
}) => {
  await welcome.open();
  await expect(welcome.heading('Family storytime')).toBeVisible();
  await page.route('**/api/featured', (route) => route.fulfill({ status: 204 }));
  await page.clock.setFixedTime(new Date('2026-07-11T18:01:00Z'));
  await page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  await expect(welcome.heading('Family storytime')).toHaveCount(0);
  const refreshed = page.waitForResponse('**/api/featured');
  await page.keyboard.press('Tab');
  await refreshed;
  await expect(welcome.heading('Events curated for your family')).toBeVisible();
});

test('keeps setup and public browsing available when there is no event to feature', async ({
  welcome,
  setup,
  page,
}) => {
  await page.route('**/api/featured', (route) => route.fulfill({ status: 204 }));
  await welcome.open();
  await expect(welcome.heading('Events curated for your family')).toBeVisible();
  await expect(welcome.link('Browse public events')).toBeVisible();
  await expect(welcome.text("Today's pick")).toHaveCount(0);
  await welcome.start();
  await expect(setup.question("First, who's this for?")).toBeFocused();
});
