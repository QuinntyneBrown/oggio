// Acceptance Test
// Traces to: L2-280, L2-085, L2-087, L2-089
// Description: Connect, preview, filter, save and refresh cinema releases from Sources.
import { test, expect } from '../fixtures/admin-films';
import { appearances } from '../fixtures/reflow';

test('manage the Canadian feed', async ({ jobs, feed, films }) => {
  await jobs.open('/jobs');
  await jobs.openFilms();
  await expect(feed.state).toHaveText('From TMDB · Not connected yet');
  await expect(feed.button('Save changes')).toHaveCount(0);
  await feed.connect();
  await expect(feed.connected).toBeVisible();
  await expect(feed.state).toHaveText('From TMDB · Daily · last read 7 h ago');
  await expect(feed.sections).toHaveText([
    'Connection',
    'What to bring in',
    'Which days it’s a pick',
    'Helping families find where to watch',
    'Next 30 days',
  ]);
  await expect(feed.count).toHaveText('2 of 2 films');
  await expect(feed.films.first()).toContainText('Fri, Dec 18 · In theatres');
  await expect(feed.films.first()).toContainText('14A · 1h 34m · Drama');
  await expect(feed.poster).toHaveCSS('width', '64px');
  await expect(feed.credit).toHaveCSS('width', '77px');

  await expect(feed.button('Save changes')).toBeDisabled();
  await feed.certificate('PG');
  await expect(feed.count).toHaveText('1 of 2 films');
  await expect(feed.text('Fox')).toHaveCount(0);
  await expect(feed.button('Run now')).toBeDisabled();
  await feed.days(/first weekend/);
  await feed.choose('Save changes');
  await expect(feed.status).toContainText('Saved. The next run uses these settings.');
  expect(films.settings).toMatchObject({ ceiling: 'PG', window: 'first-weekend' });
  await expect(feed.button('Save changes')).toBeDisabled();
  await feed.choose('Run now');
  await expect.poll(() => films.runs).toBe(1);
  await jobs.open('/jobs/new');
  await jobs.openFilms();
  await jobs.expectPath('/jobs/films');
});

test('recover from a failed connection', async ({ feed, films }) => {
  films.fail = true;
  await feed.open('/jobs/films');
  await expect(feed.alert).toContainText('Couldn’t load');
  films.fail = false;
  await feed.choose('Try again');
  await expect(feed.readToken).toBeVisible();
  films.fail = true;
  await feed.connect();
  await expect(feed.alert).toContainText('Couldn’t connect');
  await expect(feed.readToken).toHaveValue('');
  films.fail = false;
  await feed.connect();
  await expect(feed.connected).toBeVisible();
  await feed.checkAccessibility();
});

test('a failed refresh says how long the films stay', async ({ feed, films }) => {
  Object.assign(films, { suffix: '1234', failed: true });
  await feed.open('/jobs/films');
  await expect(feed.alert).toContainText('The last refresh failed');
  await expect(feed.alert).toContainText('until the next good read');
  await expect(feed.count).toHaveText('2 of 2 films');
  await feed.choose('Replace token');
  await expect(feed.readToken).toBeFocused();
  await expect(feed.button('Run now')).toBeDisabled();
  await feed.choose('Cancel');
  await expect(feed.connected).toBeVisible();
});

test('pausing the feed is saved and said', async ({ feed, films }) => {
  films.suffix = '1234';
  await feed.open('/jobs/films');
  await feed.pause();
  await expect(feed.preview).toContainText('Paused films stay off Today.');
  await feed.choose('Save changes');
  await expect(feed.state).toHaveText('From TMDB · Paused · last read 7 h ago');
  expect(films.settings.enabled).toBe(false);
});

test('an editor reads the settings but cannot change them', async ({ feed, films, api }) => {
  api.session.me = api.members[1];
  films.suffix = '1234';
  await feed.open('/jobs/films');
  await expect(feed.connected).toBeVisible();
  await expect(feed.feeding).toBeDisabled();
  await expect(feed.showtimes).toBeDisabled();
  await expect(feed.radio('PG')).toBeDisabled();
  await expect(feed.button('Run now')).toHaveCount(0);
  await expect(feed.button('Replace token')).toHaveCount(0);
});

for (const width of [320, 390, 768, 1280])
  test(`at ${width}px the page fits and passes the checks`, async ({ feed, films }) => {
    films.suffix = '1234';
    await feed.open('/jobs/films');
    await expect(feed.films).toHaveCount(2);
    await feed.fit(width);
    const settings = await feed.box(feed.settings);
    const preview = await feed.box(feed.preview);
    if (width < 992) {
      expect(preview.x).toBe(settings.x);
      expect(preview.y).toBeGreaterThan(settings.y + settings.height);
    } else {
      expect(preview.y).toBe(settings.y);
      // Seven of twelve columns beside five, 48 pixels apart.
      expect(preview.x - settings.x - settings.width).toBeCloseTo(48, 0);
      expect(settings.width / preview.width).toBeCloseTo(7 / 5, 0);
    }
    await feed.checkAccessibility();
  });

test('the page passes the checks in dark', async ({ feed, films }) => {
  Object.assign(films, { suffix: '1234', failed: true });
  await feed.view({ width: 1280, height: 900 }, appearances[2]);
  await feed.open('/jobs/films');
  await expect(feed.films).toHaveCount(2);
  await feed.checkAccessibility();
});
