// Acceptance Test
// Traces to: L2-061, L2-072, L2-073, L2-080, L2-085, L2-086
// Description: Public calendars stay usable at 320 px and 200% zoom in each theme.
import { day } from '../fixtures/day';
import { hold } from '../fixtures/announcements';
import { household } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';
import { publishers, savedEvent, today } from '../fixtures/public-feeds';
import {
  appearances,
  expectReadable,
  expectReflow,
  reflowSizes,
  setView,
} from '../fixtures/reflow';
import { cutOptions } from '../pages/screen';

/** Publishers are left alone for a while after an answer or a failure. */
const later = new Date(Date.parse(today) + 30 * 60_000);

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(async ({ page }) => {
        await setView(page, size, appearance);
        await page.clock.setFixedTime(new Date(today));
      });
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('choosing an area with every section open', async ({ calendars, page }) => {
        await publishers(page, {});
        await calendars.open();
        await expect(calendars.area).toBeVisible();
        expect(await calendars.colourScheme()).toBe(theme);
        const picker = {
          'Back to Oggio': calendars.link('Back to Oggio'),
          Area: calendars.area,
          'each section': calendars.sections,
        };
        await expectReflow(calendars, 'Arrival', picker);
        expect(await calendars.accessibilityIssues()).toEqual([]);
        // The widest area: its own calendar choice and the most links to open directly.
        await calendars.area.selectOption({ label: 'Greater Toronto' });
        await calendars.calendar.selectOption('all');
        expect(await cutOptions(calendars.picker.getByRole('combobox'))).toEqual([]);
        for (const section of await calendars.sections.all()) await section.press('Enter');
        await expect(calendars.file).toBeVisible();
        expect(await calendars.links.count()).toBeGreaterThan(5);
        await expectReflow(calendars, 'Greater Toronto', {
          ...picker,
          Calendar: calendars.calendar,
          'each link': calendars.links,
          'Calendar files': calendars.file,
          'Check calendars': calendars.check,
        });
        await expectReadable(calendars.picker.getByText(/see your IP address/), 'Who is asked');
        expect(await calendars.accessibilityIssues()).toEqual([]);
      });

      test('checking, failing, retrying and partial results', async ({ calendars, page }) => {
        await publishers(page, {});
        await calendars.open();
        await calendars.area.selectOption({ label: 'Calgary' });
        const answered = await hold(page, 'https://query.artsdata.ca/**');
        await calendars.check.press('Enter');
        await expect(calendars.cancel).toBeVisible();
        await expectReflow(calendars, 'Checking', { Cancel: calendars.cancel });
        expect(await calendars.accessibilityIssues()).toEqual([]);
        answered();
        await expect(calendars.alert).toContainText('couldn’t be reached');
        await expectReflow(calendars, 'Every calendar failed', {
          Area: calendars.area,
          'Check calendars': calendars.check,
        });
        await expectReadable(calendars.alert, 'Every calendar failed');
        expect(await calendars.accessibilityIssues()).toEqual([]);

        await publishers(page, { 'data.calgary.ca': 3 });
        await page.clock.setFixedTime(later);
        await calendars.check.press('Enter');
        await expect(calendars.outcome).toContainText('3 outings');
        await expect(calendars.alert).toContainText('Couldn’t reach');
        await expectReflow(calendars, 'Partial results', {
          'Change calendar': calendars.change,
          search: page.getByRole('searchbox'),
          'each source link': calendars.results.getByRole('link'),
        });
        await expectReadable(calendars.alert, 'Partial results');
        expect(await calendars.accessibilityIssues()).toEqual([]);
      });

      test('no listings, and credits with long addresses', async ({ calendars, page }) => {
        await publishers(page, { 'data.calgary.ca': 0, 'query.artsdata.ca': 0 });
        await calendars.open();
        await calendars.area.selectOption({ label: 'Calgary' });
        await calendars.check.press('Enter');
        const none = calendars.outcome.getByText(/didn’t find listings/);
        await expect(none).toBeVisible();
        await expectReflow(calendars, 'No listings', { 'Change calendar': calendars.change });
        await expectReadable(none, 'No listings');
        expect(await calendars.accessibilityIssues()).toEqual([]);

        await publishers(page, { 'data.ottrec.ca': 3, 'query.artsdata.ca': 0 });
        await page.clock.setFixedTime(later);
        await calendars.change.press('Enter');
        await calendars.area.selectOption({ label: 'Ottawa & Gatineau' });
        await calendars.check.press('Enter');
        await expect(calendars.results.first()).toBeVisible();
        await expect(calendars.credits).toHaveCount(3);
        await expectReflow(calendars, 'Ottawa', {
          'each source link': calendars.results.getByRole('link'),
          'each credit': calendars.credits,
        });
        expect(await calendars.accessibilityIssues()).toEqual([]);
      });

      test('saved files that cannot be read, then one that can', async ({ calendars, page }) => {
        await publishers(page, {});
        await calendars.open();
        await calendars.section('Open a calendar file').press('Enter');
        for (const [name, text] of [
          ['Broken file', '{'],
          ['File without events', '{}'],
        ]) {
          await calendars.load(text);
          await expect(calendars.alert, name).toContainText('couldn’t read events');
          await expectReflow(calendars, name, { 'Calendar files': calendars.file });
          await expectReadable(calendars.alert, name);
          expect(await calendars.accessibilityIssues(), name).toEqual([]);
        }
        await calendars.load(savedEvent);
        await expect(calendars.results).toHaveCount(1);
        await expectReflow(calendars, 'Saved event', {
          'Change calendar': calendars.change,
          'source link': calendars.results.getByRole('link'),
        });
        expect(await calendars.accessibilityIssues()).toEqual([]);
      });

      test('more calendars from Ahead, above the tabs', async ({ ahead, calendars, page }) => {
        await page.route('**/api/household', (route) => route.fulfill({ json: household() }));
        await page.route('**/api/forecast**', (route) =>
          route.fulfill({ json: [{ ...day, optionCount: 0, picks: [] }] }),
        );
        await page.route('**/api/discovery**', (route) =>
          route.fulfill({
            json: {
              asOf: today,
              days: 7,
              travel: 'drive',
              travelLimit: 25,
              timeZone: 'America/Toronto',
              checkedCount: 0,
              events: [],
            },
          }),
        );
        await ahead.open();
        await ahead.button('Find outings').press('Enter');
        await expect(calendars.area).toBeVisible();
        await calendars.area.selectOption({ label: 'Greater Toronto' });
        for (const section of await calendars.sections.all()) await section.press('Enter');
        await expectReflow(ahead, 'From Ahead', {
          'Close calendars': ahead.button('Close calendars'),
          Area: calendars.area,
          'each link': calendars.links,
          'Calendar files': calendars.file,
          'Check calendars': calendars.check,
          Cancel: calendars.cancel,
        });
        expect(await ahead.accessibilityIssues()).toEqual([]);
      });
    });
  }
}
