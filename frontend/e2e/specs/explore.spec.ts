// Acceptance Test
// Traces to: L2-072, L2-073, L2-086
// Description: Both public entry points work without a household or an Oggio API.
import { expect, test } from '@playwright/test';
import { accessibilityIssues } from '../pages/screen';

for (const path of ['/explore', '/static-calendars/']) {
  test(
    'opens public calendars and searches locally with no account at ' + path,
    async ({ page, context }) => {
      const standalone = path === '/static-calendars/';
      await page.setViewportSize({ width: standalone ? 320 : 1024, height: 800 });
      await page.emulateMedia({ colorScheme: standalone ? 'dark' : 'light' });
      await page.clock.setFixedTime(new Date('2026-12-14T16:00:00Z'));
      const requests: string[] = [];
      const errors: string[] = [];
      page.on('pageerror', (error) => errors.push(error.message));
      page.on('console', (message) => {
        if (message.type() === 'error') errors.push(message.text());
      });
      await page.route('**/*', async (route) => {
        const request = route.request();
        const url = new URL(request.url());
        if (url.hostname === '127.0.0.1' && !url.pathname.startsWith('/api/'))
          return route.continue();
        requests.push(url.hostname);
        if (url.hostname !== 'query.artsdata.ca') return route.abort();
        expect(request.headers()['cookie']).toBeUndefined();
        expect(request.headers()['referer']).toBeUndefined();
        return route.fulfill({
          headers: { 'access-control-allow-origin': '*' },
          json: {
            results: {
              bindings: [
                {
                  city: { value: 'Vancouver' },
                  name: { value: 'Community theatre' },
                  url: { value: 'https://example.org/event' },
                  venue: { value: 'Arena' },
                  start: { value: '2026-12-26T14:00:00-08:00' },
                },
              ],
            },
          },
        });
      });
      await page.goto(path);
      await expect(page.getByRole('heading', { name: 'Find local events' })).toBeVisible();
      await expect(page.getByRole('link', { name: 'Back to Oggio' })).toHaveCount(
        standalone ? 0 : 1,
      );
      await page
        .getByRole('combobox', { name: 'Area', exact: true })
        .selectOption({ label: 'Vancouver & Lower Mainland' });
      await expect(page.getByText(/your IP address/)).toBeVisible();
      expect(requests).toEqual([]);
      expect(await accessibilityIssues(page)).toEqual([]);
      await page.getByRole('button', { name: 'Check calendars' }).click();
      await expect(page.getByRole('article')).toHaveCount(1);
      await page.getByRole('searchbox').fill('theatre on Christmas Day');
      await expect(page.getByText(/Nothing matches/)).toBeVisible();
      await page.getByRole('searchbox').fill('theatre Dec 25–27 except Christmas Day');
      await expect(page.getByRole('heading', { name: 'Community theatre' })).toBeVisible();
      await expect(page.getByText('My schedule')).toHaveCount(0);
      await expect(page.getByRole('button', { name: 'Ask on-device AI' })).toBeVisible();
      expect(
        await page.evaluate(() => document.body.scrollWidth - window.innerWidth),
      ).toBeLessThanOrEqual(0);
      expect(await accessibilityIssues(page)).toEqual([]);
      expect(requests).toEqual(['query.artsdata.ca']);
      expect(await context.cookies()).toEqual([]);
      expect(await page.evaluate(() => [localStorage.length, sessionStorage.length])).toEqual([
        0, 0,
      ]);
      expect(errors).toEqual([]);
    },
  );
}

test('an unavailable account service still leaves a local file search', async ({ page }) => {
  await page.clock.setFixedTime(new Date('2026-12-14T16:00:00Z'));
  let requests = 0;
  await page.route('**/api/**', (r) => {
    requests++;
    return r.fulfill({ status: 503 });
  });
  await page.goto('/today');
  await page.getByRole('link', { name: 'Browse public events' }).click();
  await page.getByText('Open a calendar file').click();
  await page.getByLabel('Calendar files').setInputFiles({
    name: 'calendar.jsonld',
    mimeType: 'application/ld+json',
    buffer: Buffer.from(
      JSON.stringify({
        '@type': 'Event',
        name: 'Pottery class',
        startDate: '2026-12-16T19:00:00Z',
        location: { name: 'Clay studio' },
        url: 'https://example.org/class',
      }),
    ),
  });
  await expect(page.getByRole('article', { name: 'Pottery class' })).toBeVisible();
  expect(requests).toBe(1);
});
