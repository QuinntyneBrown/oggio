// Acceptance Test
// Traces to: L2-080, L2-085, L2-086
// Description: Admin event curation stays usable and accessible at 320 px and 200% zoom in each theme.
import { expect, test } from '../fixtures/admin';
import { appearances, expectReflow, reflowSizes } from '../fixtures/reflow';

const title = 'Family print workshop';

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ events }) => events.view(size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('catalogue and its row menu', async ({ events }) => {
        await events.open();
        await expect(events.row(title)).toBeVisible();
        expect(await events.colourScheme()).toBe(theme);
        await expect(events.publication('Seashore safari', 'Published')).toBeVisible();
        await expectReflow(events, 'Catalogue', {
          Search: events.searchBox,
          'All filter': events.tab('All'),
          'Row actions': events.actions(title),
        });
        expect(await events.accessibilityIssues()).toEqual([]);

        await events.openMenu(title);
        await expect(events.menu).toBeVisible();
        await expectReflow(events, 'Row menu', {
          'Manage images': events.manage,
          'Put on the home page': events.feature,
        });
        expect(await events.accessibilityIssues()).toEqual([]);
      });

      test('lists that fail, and searches without a match', async ({ api, events, home }) => {
        for (const [name, screen] of [
          ['Events', events],
          ['Home page', home],
        ] as const) {
          await api.failNext('events');
          await screen.open();
          await expect(screen.alert).toBeVisible();
          await expectReflow(screen, name + ' failed', { 'Try again': screen.button('Try again') });
          expect(await screen.accessibilityIssues()).toEqual([]);
          await screen.retry();
          await expect(screen.alert).toBeHidden();
          await screen.search('zebra');
          const clear = name === 'Events' ? 'Clear search and filters' : 'Clear search';
          await expectReflow(screen, name + ' without a match', { [clear]: screen.button(clear) });
          expect(await screen.accessibilityIssues()).toEqual([]);
        }
      });

      test('Home page preview, crop selector, staged pick and discard', async ({ home }) => {
        await home.open();
        await expect(home.live).toBeVisible();
        expect(await home.colourScheme()).toBe(theme);
        await expectReflow(home, 'Home page', {
          Desktop: home.cropOption('Desktop'),
          Phone: home.cropOption('Phone'),
          'Live choice': home.choice('Seashore safari'),
        });
        expect(await home.accessibilityIssues()).toEqual([]);

        await home.switchPreview('Phone');
        await expect(home.cropOption('Phone')).toBeChecked();
        await expectReflow(home, 'Phone crop', { Phone: home.cropOption('Phone') });
        expect(await home.accessibilityIssues()).toEqual([]);

        await home.select(title);
        await expect(home.staged).toBeVisible();
        await expectReflow(home, 'Staged pick', {
          Discard: home.discardButton,
          'Put it live': home.publishButton,
        });
        expect(await home.accessibilityIssues()).toEqual([]);
        await home.discard();
        await expect(home.live).toBeVisible();
      });

      for (const entry of ['Events', 'Home page'] as const) {
        test(`${entry}: publishing confirmation and a failed publish`, async ({
          events,
          home,
          failNextPublish,
        }) => {
          const screen = entry === 'Events' ? events : home;
          await screen.open();
          await screen.review(title);
          await expect(screen.publish.root).toBeVisible();
          const actions = {
            'Put it live': screen.publish.submitButton,
            Cancel: screen.publish.cancelButton,
            Close: screen.publish.closeButton,
          };
          await expectReflow(screen, 'Confirmation', actions);
          expect(await screen.accessibilityIssues()).toEqual([]);
          await failNextPublish();
          await screen.publish.accept();
          await expect(screen.publish.error).toBeVisible();
          await expectReflow(screen, 'Failed publish', actions);
          expect(await screen.accessibilityIssues()).toEqual([]);
        });
      }
    });
  }
}
