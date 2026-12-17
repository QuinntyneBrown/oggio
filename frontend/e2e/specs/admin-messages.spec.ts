// Acceptance Test
// Traces to: L2-078, L2-303, L2-341
// Description: Oggio Admin's failures are the same soft boxes as the family app's, with what can be done about them at the end of the line.
import { expect, test } from '../fixtures/admin';
import { sampleCollections } from '../fixtures/admin-collections';
import { expectActionAtTheEnd, expectMessage } from '../fixtures/messages';

const tom = { changedBy: 'Tom Okafor', changedAt: '2026-06-13T15:00:00Z' };

for (const theme of ['light', 'dark'] as const)
  test.describe(theme, () => {
    test.use({ colorScheme: theme });

    test('whatever stops a sign-in is one line', async ({ signIn, api }) => {
      api.session.me = null;
      await signIn.visit('error');
      await expectMessage(signIn.alert, 'line', 'danger', theme);
      await signIn.visit('expired');
      await expectMessage(signIn.alert, 'line', 'danger', theme);
      api.session.configured = false;
      await signIn.visit();
      await expect(signIn.unconfigured).toBeVisible();
      await expectMessage(signIn.alert, 'line', 'danger', theme);
    });

    test('details saved by someone else end with Reload', async ({ detailsPage, api }) => {
      await detailsPage.open();
      await detailsPage.write('On foot', 'Ten minutes along the promenade.');
      api.details.set('seashore', {
        version: 'v2',
        ...tom,
        details: { summary: 'Tom’s summary.' },
      });
      await detailsPage.save();
      await expectMessage(detailsPage.alert, 'line', 'danger', theme);
      for (const width of [390, 1280]) {
        await detailsPage.fit(width);
        await expectActionAtTheEnd(detailsPage.alert, 'Reload');
      }
    });

    test('a collection saved by someone else is the same', async ({ collection, api }) => {
      api.session.collections = true;
      api.collections.rows = sampleCollections();
      await collection.openAt();
      await collection.write('tagline', 'Mine');
      const json = { detail: 'Tom Okafor changed this collection.', actor: 'Tom Okafor' };
      api.collections.refusals.push({
        status: 409,
        json: { ...json, at: new Date().toISOString() },
      });
      await collection.submit();
      await expectMessage(collection.stale, 'line', 'danger', theme);
      await expectActionAtTheEnd(collection.stale, 'Reload');
    });
  });
