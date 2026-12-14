// Acceptance Test
// Traces to: L2-039, L2-061, L2-072
// Description: Credit both publishers and visit a listing in a separate tab only on activation.
import { expect } from '@playwright/test';
import { test } from '../fixtures/app';
import { day } from '../fixtures/day';

test.use({ complete: true });

test('links to each publisher without sending the referring page', async ({
  home,
  page,
  context,
}) => {
  const picks = [
    { ...day.picks[0], title: 'Leisure Swim', url: 'https://toronto.ca/pool' },
    { ...day.picks[0], title: 'Storytime', url: 'https://booking.biblioottawalibrary.ca/en/event' },
  ];
  const visits: string[] = [];
  for (const { url } of picks) {
    await context.route(url, (route) => {
      visits.push(route.request().url());
      return route.fulfill({ contentType: 'text/html', body: '<title>Event listing</title>' });
    });
  }
  await page.route('**/api/today', (route) => route.fulfill({ json: { ...day, picks } }));
  await home.open();
  const first = page.getByRole('article', { name: picks[0].title });
  const second = page.getByRole('article', { name: picks[1].title });
  await expect(
    first.getByRole('link', { name: 'Open Government Licence – Toronto' }),
  ).toHaveAttribute('href', 'https://open.toronto.ca/open-data-licence/');
  await expect(
    second.getByRole('link', { name: 'Open Government Licence – City of Ottawa' }),
  ).toHaveAttribute('href', /^https:\/\/ottawa\.ca\//);
  await expect(second.getByRole('link', { name: 'OpenStreetMap contributors' })).toHaveAttribute(
    'href',
    'https://www.openstreetmap.org/copyright',
  );
  expect(visits).toEqual([]);
  for (const { title, url } of picks) {
    const link = home.link('See the listing for ' + title + ' (opens in a new tab)');
    await expect(link).toHaveAttribute('href', url);
    await expect(link).toHaveAttribute('target', '_blank');
    await expect(link).toHaveAttribute('rel', 'noopener noreferrer');
    const opened = context.waitForEvent('page');
    await link.press('Enter');
    const listing = await opened;
    await expect(listing).toHaveTitle('Event listing');
    expect(await listing.evaluate(() => [window.opener === null, document.referrer])).toEqual([
      true,
      '',
    ]);
    await listing.close();
    await expect(page).toHaveURL('/today');
  }
  expect(visits).toEqual(picks.map((pick) => pick.url));
});
