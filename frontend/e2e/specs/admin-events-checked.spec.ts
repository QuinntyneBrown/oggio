// Acceptance Test
// Traces to: L2-115, L2-390
// Description: An Admin Events row says when its source last listed the event, at every width.
import { expect, test } from '../fixtures/admin';
import { includeConcert } from '../fixtures/admin-events';

test('each row from a source says when it was last checked', async ({ events, api }) => {
  includeConcert(api);
  const fact = {
    activity: [],
    startTime: '18:45',
    city: 'Toronto',
    category: 'Arts',
    price: 0,
    minAge: 0,
    maxAge: 120,
    verified: false,
  };
  Object.assign(api.data, {
    today: '2026-12-18',
    facts: {
      // Not read for three days, and still listed.
      print: { ...fact, lastChecked: '2026-12-15' },
      lanterns: { ...fact, lastChecked: '2026-12-18' },
      // Checked before the turn of the year.
      seashore: { ...fact, lastChecked: '2025-12-30' },
      // The original concert comes from no source.
      original: { ...fact, lastChecked: null },
    },
  });
  await events.open();
  for (const width of [320, 390, 768, 992, 1280]) {
    await events.fit(width);
    await expect(events.row('Family print workshop')).toContainText('Hove Museum · Checked Dec 15');
    await expect(events.row('Lantern parade')).toContainText('Hove Park · Checked Dec 18');
    await expect(events.row('Seashore safari')).toContainText('Checked Dec 30, 2025');
    // Rows are taller with their tags (L2-405), so bring the row into view before checking nothing cuts it off.
    await events.checked('Family print workshop', 'Checked Dec 15').scrollIntoViewIfNeeded();
    await expect(events.checked('Family print workshop', 'Checked Dec 15')).toBeInViewport({
      ratio: 1,
    });
  }
  await expect(events.row('Charlie Brown Christmas')).not.toContainText('Checked');
  // A row whose facts did not arrive says nothing rather than guessing.
  await expect(events.row('Storytime')).not.toContainText('Checked');
  await events.checkAccessibility();
});
