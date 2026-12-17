// Acceptance Test
// Traces to: L2-061, L2-080, L2-085, L2-086, L2-281, L2-283
// Description: Explore stays usable at 320 px and 200% zoom in each theme.
import { hold } from '../fixtures/announcements';
import { asOf, serveEvents, stored, toronto } from '../fixtures/events';
import { expect, test } from '../fixtures/pages';
import {
  appearances,
  expectReadable,
  expectReflow,
  reflowSizes,
  setView,
} from '../fixtures/reflow';
import { cutOptions } from '../pages/screen';

const long = stored(
  'Réveillon familial : spectacle, patinage et feu d’artifice au parc Jacques-Cartier avec le Festival',
  [['2027-12-31T17:00:00-05:00', '2027-12-31T23:59:00-05:00']],
  {
    venue: 'St-Laurent branch, in the community room beside the St-Laurent Complex arena',
    price: 1249.5,
    provider: 'Middlesex County Library',
  },
);

// Enough sessions to give the longest activity a count in the thousands.
const often = stored(
  'Evening yoga',
  Array.from({ length: 2400 }, (_, i) => {
    const day = new Date(Date.UTC(2026, 11, 17 + (i % 300))).toISOString().slice(0, 10);
    return [`${day}T18:00:00-05:00`, `${day}T19:00:00-05:00`];
  }),
);

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test(`${size.name} in ${appearance.name}: every state of Explore`, async ({
      explore,
      page,
    }) => {
      await setView(page, size, appearance);
      await page.clock.setFixedTime(new Date(asOf));
      await serveEvents(page, { 'greater-toronto': [...toronto, long, often] });
      const { search } = explore;
      const back = { 'Back to Oggio': explore.link('Back to Oggio') };
      const chooser = { ...back, Area: explore.area };
      const state = async (name: string, actions: Parameters<typeof expectReflow>[2]) => {
        await expectReflow(explore, name, actions);
        expect(await explore.accessibilityIssues(), name).toEqual([]);
      };

      await page.route('**/api/events/areas', (r) => r.fulfill({ status: 503 }), { times: 1 });
      await explore.open();
      await expect(explore.alert).toBeVisible();
      expect(await explore.colourScheme()).toBe(appearance.name === 'Light' ? 'light' : 'dark');
      await state('No areas', { ...back, 'Try again': explore.retry });
      await explore.retry.press('Enter');
      await expect(explore.area).toBeEnabled();
      await state('Arrival', chooser);

      await explore.area.selectOption({ label: 'Greater Toronto' });
      expect(await cutOptions(explore.main.getByRole('combobox'))).toEqual([]);
      const form = { ...chooser, 'Find events': explore.find };
      await state('Chosen', form);
      await page.route('**/api/events?*', (r) => r.fulfill({ status: 503 }), { times: 1 });
      await explore.find.press('Enter');
      await expect(explore.alert).toBeVisible();
      await state('Failed', { ...form, 'Try again': explore.retry });
      const arrived = await hold(page, '**/api/events?*');
      await explore.retry.press('Enter');
      await expect(explore.finding).toBeFocused();
      await state('Finding', back);
      arrived();

      await expect(search.outcome).toHaveText('2,408 events');
      const closed = { ...form, search: search.box, Filters: search.filters };
      await state('Results', closed);
      await search.filters.press('Enter');
      const open = {
        ...closed,
        Day: search.day,
        'each choice': search.choices,
        'Free only': explore.button('Free only'),
        'Clear filters': explore.button('Clear filters'),
      };
      await state('Open filters', open);
      expect(await search.cutChoices(), 'every filter and order').toEqual([]);
      await search.box.fill('réveillon');
      await expect(explore.results).toHaveCount(1);
      await expectReadable(explore.results.getByRole('heading'), 'A long title');
      await state('Long listing', { ...open, listing: explore.results.getByRole('link') });
      await search.box.fill('trapeze');
      await expect(search.outcome).toContainText('Nothing matches');
      await state('No match', open);
    });
  }
}
