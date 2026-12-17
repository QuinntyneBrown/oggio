// Acceptance Test
// Traces to: L2-317
// Description: From Today, a family can see films that open months from now, before they have a rating.
import { test, expect } from '../fixtures/app';

test.use({ complete: true });

const film = {
  certificate: 'PG',
  runtime: 152,
  overview: 'Heroes meet their match.',
  genres: 'Action, Adventure',
  poster: '/images/charlie-brown-christmas.jpg',
};
const films = [
  { ...film, id: 1, title: 'Winter Heroes', release: '2026-12-18' },
  {
    ...film,
    id: 2,
    title: 'Summer Heroes',
    release: '2027-07-02',
    certificate: '',
    runtime: 0,
    poster: '',
    overview: '',
    expected: true,
  },
  { ...film, id: 3, title: 'Summer Planet', release: '2027-07-16', certificate: '' },
];

test('Today leads to films by month for the next year', async ({ page, today }) => {
  await page.route('**/api/films', (route) => route.fulfill({ json: { films } }));
  await today.open();
  await page.getByRole('link', { name: 'See what’s coming to theatres' }).click();
  await expect(page).toHaveURL('/films');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Coming to theatres');
  // It opens from Today, so it keeps the app's tabs with Today selected.
  await expect(
    page.getByRole('navigation', { name: 'Primary' }).getByRole('link', { name: 'Today' }),
  ).toHaveAttribute('aria-current', 'page');
  await expect(page.getByRole('heading', { level: 2 })).toHaveText(['December 2026', 'July 2027']);
  const row = (title: string) => page.getByRole('listitem').filter({ hasText: title });
  await expect(row('Winter Heroes')).toContainText('Opens 18 December 2026');
  await expect(row('Winter Heroes')).toContainText('PG · 2h 32m');
  await expect(row('Winter Heroes')).not.toContainText('Playing at theatres');
  await expect(row('Summer Heroes')).toContainText('Expected 2 July 2027');
  await expect(row('Summer Heroes')).toContainText('Not yet rated');
  await row('Summer Planet').getByText('About').click();
  await expect(row('Summer Planet').getByText(film.overview)).toBeVisible();

  await page.getByRole('navigation', { name: 'Months' }).getByText('July 2027').press('Enter');
  await expect(page.getByRole('heading', { name: 'July 2027' })).toBeFocused();
  for (const width of [320, 768, 1280]) {
    await page.setViewportSize({ width, height: 800 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
  // One column on a phone, two from MD and three from XL.
  const list = page.getByRole('list').filter({ hasText: 'Summer Heroes' });
  for (const [width, columns] of [
    [390, 1],
    [768, 2],
    [1440, 3],
  ]) {
    await page.setViewportSize({ width, height: 800 });
    expect(
      await list.evaluate((l) => getComputedStyle(l).gridTemplateColumns.split(' ').length),
    ).toBe(columns);
  }
  expect(await today.accessibilityIssues()).toEqual([]);
});

test('a failed or empty list says so', async ({ page, today }) => {
  let fail = true;
  await page.route('**/api/films', (route) =>
    fail ? route.fulfill({ json: {} }) : route.fulfill({ json: { films: [] } }),
  );
  await today.open();
  await page.getByRole('link', { name: 'See what’s coming to theatres' }).click();
  await expect(page.getByRole('alert')).toHaveText('We couldn’t load the films.');
  fail = false;
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByText('No films to show yet. Check back tomorrow.')).toBeVisible();
});
