// Acceptance Test
// Traces to: L2-280
// Description: Connect, preview, filter, save and refresh cinema releases from Sources.
import { test, expect } from '../fixtures/admin-films';

test('manage the Canadian feed', async ({ jobs, films }) => {
  await jobs.open('/jobs');
  await jobs.openFilms();
  await jobs.connectFilms();
  await expect(jobs.connected).toBeVisible();
  await expect(jobs.text('Fox')).toBeVisible();
  await expect(jobs.cinemaPoster).toHaveCSS('width', '48px');
  await expect(jobs.cinemaCredit).toHaveCSS('width', '77px');
  await jobs.limitFilms();
  await expect(jobs.text('Fox')).toHaveCount(0);
  await jobs.saveFilms();
  await expect.poll(() => films.ceiling).toBe('PG');
  await jobs.refreshFilms();
  await expect.poll(() => films.runs).toBe(1);
  for (const width of [360, 768, 1280]) await jobs.fit(width);
  await jobs.checkAccessibility();
  await jobs.open('/jobs/new');
  await jobs.openFilms();
  await jobs.expectPath('/jobs/films');
});

test('recover from a failed connection', async ({ jobs, films }) => {
  films.fail = true;
  await jobs.open('/jobs/films');
  await expect(jobs.alert).toContainText('Couldn’t load');
  films.fail = false;
  await jobs.retryFilms();
  await expect(jobs.readToken).toBeVisible();
  films.fail = true;
  await jobs.connectFilms();
  await expect(jobs.alert).toContainText('Couldn’t connect');
  await expect(jobs.readToken).toHaveValue('');
  films.fail = false;
  await jobs.connectFilms();
  await expect(jobs.connected).toBeVisible();
  await jobs.checkAccessibility();
});
