// Acceptance Test
// Traces to: L2-405
// Description: Ask on Events writes a checked query from plain words, to copy or to use at once.
import { expect, test } from '../fixtures/admin';

const gta =
  'date >= "2026-06-13" AND date <= "2026-06-13" AND city IN ("Toronto", "Mississauga", "Brampton")';

test.beforeEach(({ api }) => {
  const cities = ['Toronto', 'Mississauga', 'Ottawa', 'Hamilton', 'Brampton'];
  const facts = Object.fromEntries(
    api.data.events.map(({ id }, i) => [
      id,
      {
        activity: i === 1 ? ['pottery'] : ['reading'],
        startTime: i === 2 ? '18:30' : '10:00',
        city: cities[i],
        category: 'Arts',
        price: i === 3 ? 12 : 0,
        minAge: 2,
        maxAge: 12,
        verified: true,
      },
    ]),
  );
  // The print workshop in Mississauga is the day after tomorrow.
  api.data.events[1] = { ...api.data.events[1], isoDate: '2026-06-14' };
  Object.assign(api.data, {
    today: '2026-06-12',
    activities: ['pottery', 'reading'],
    facts,
    // The server names each area's cities that events are in (L2-405 criterion 1).
    areas: [
      {
        name: 'Greater Toronto',
        also: ['GTA', 'Greater Toronto Area'],
        cities: ['Toronto', 'Mississauga', 'Brampton'],
      },
      { name: 'Ottawa & Gatineau', also: ['NCR'], cities: ['Ottawa'] },
    ],
  });
});

test('plain words become tomorrow and the GTA cities, and Use query runs it (criteria 1, 3 and 5)', async ({
  events,
}) => {
  await events.open();
  await expect(events.rows).toHaveCount(5);
  await events.act('Ask');
  await events.askFor('Write a query to find events happening in the GTA tomorrow');
  await expect(events.suggestion).toHaveText(gta);
  await expect(events.ask).toContainText('Tomorrow is Saturday 13 June.');
  await expect(events.ask).toContainText('GTA: 3 cities with events.');
  await events.act('Use query');
  await expect(events.query.input).toHaveValue(gta);
  await expect(events.rows).toHaveCount(2);
  await expect(events.rows).toContainText(['Seashore safari', 'Feeding time']);
});

test('Copy puts the exact query on the clipboard by keyboard and says so (criterion 4)', async ({
  events,
}) => {
  await events.allowClipboard();
  await events.open();
  await events.act('Ask');
  await events.askFor('events happening in the GTA tomorrow');
  await events.copyByKeyboard();
  await expect(events.status.filter({ hasText: 'Query copied.' })).toBeVisible();
  expect(await events.clipboard()).toBe(gta);
});

test('a refused clipboard says how to copy instead (criterion 4)', async ({ events }) => {
  await events.refuseClipboard();
  await events.open();
  await events.act('Ask');
  await events.askFor('free events in the NCR');
  await expect(events.suggestion).toHaveText('city IN ("Ottawa") AND price = 0');
  await events.act('Copy query');
  await expect(events.ask).toContainText('Couldn’t copy. Select the query and copy it instead.');
});

test('days, times, prices, activities and order are read, and unused words are named (criterion 2)', async ({
  events,
}) => {
  await events.open();
  await events.act('Ask');
  await events.askFor(
    'Pottery or reading in Toronto this weekend after 4 pm under $20 for 5 year olds, cheapest first, with a picnic',
  );
  await expect(events.suggestion).toHaveText(
    'date >= "2026-06-13" AND date <= "2026-06-14" AND startTime >= "16:00" AND city IN ("Toronto") AND price < 20 AND age = 5 AND activity IN ("pottery", "reading") ORDER BY price ASC',
  );
  await expect(events.ask).toContainText('Not used: picnic');
});

test('words that make no query suggest nothing (criterion 3)', async ({ events }) => {
  await events.open();
  await events.act('Ask');
  await events.askFor('something nice please');
  await expect(
    events.status.filter({
      hasText:
        'Couldn’t write a query from those words. Try a day, a place, a price or an activity.',
    }),
  ).toBeVisible();
  await expect(events.suggestion).toHaveCount(0);
  await expect(events.copy).toHaveCount(0);
  await expect(events.rows).toHaveCount(5);
});

test('Ask passes the accessibility checks with a suggestion shown', async ({ events }) => {
  await events.open();
  await events.act('Ask');
  await events.askFor('events in the GTA tomorrow');
  await expect(events.copy).toBeVisible();
  await events.checkAccessibility();
});

const free = 'price = 0 ORDER BY title ASC';

test('Ask starts from the query already filled in and adds to it (criteria 8 and 9)', async ({
  events,
}) => {
  await events.open();
  await events.act('Query');
  await events.query.apply(free);
  await events.act('Ask');
  await expect(events.starting).toHaveText(free);
  await events.askFor('in the GTA tomorrow');
  await expect(events.suggestion).toHaveText(
    'price = 0 AND date >= "2026-06-13" AND date <= "2026-06-13" AND city IN ("Toronto", "Mississauga", "Brampton") ORDER BY title ASC',
  );
  await events.act('Query');
  await expect(events.query.input).toHaveValue(free);
});

test('new words replace the conditions on a field the query already has (criterion 9)', async ({
  events,
}) => {
  await events.open();
  await events.act('Query');
  await events.query.apply('price = 0 AND city IN ("Ottawa")');
  await events.act('Ask');
  await events.askFor('in Toronto, cheapest first');
  await expect(events.suggestion).toHaveText(
    'price = 0 AND city IN ("Toronto") ORDER BY price ASC',
  );
});

test('Start fresh writes a new query from the words alone and keeps Query until Use query (criterion 10)', async ({
  events,
}) => {
  await events.open();
  await events.act('Query');
  await events.query.apply(free);
  await events.act('Ask');
  await events.typeWords('free events tomorrow');
  await events.act('Start fresh');
  await expect(events.starting).toHaveCount(0);
  await expect(events.prompt).toHaveValue('');
  await expect(events.prompt).toBeFocused();
  await events.askFor('in Toronto');
  await expect(events.suggestion).toHaveText('city IN ("Toronto")');
  await events.act('Query');
  await expect(events.query.input).toHaveValue(free);
});

test('the words typed in Ask are kept when switching to Query and back (criterion 11)', async ({
  events,
}) => {
  await events.open();
  await events.act('Ask');
  await events.typeWords('free events tomorrow');
  await events.act('Query');
  await events.act('Ask');
  await expect(events.prompt).toHaveValue('free events tomorrow');
});

// Issue 790: "Family Day Out" is a tag, not the category "Family".
test.describe('tags', () => {
  test.beforeEach(({ api }) => {
    const [first, second, third] = api.data.events;
    api.tags = {
      ['event/' + first.id]: ['Family Day Out', '18+'],
      ['event/' + second.id]: ['Family Day Out'],
      ['event/' + third.id]: ['Rainy day'],
    };
    // A category inside the tag's name must not win.
    const { facts } = api.data as unknown as { facts: Record<string, { category: string }> };
    facts[first.id].category = 'Family';
  });

  test('a tag named in the words is checked with tag, not read as a category (criterion 6)', async ({
    events,
  }) => {
    await events.open();
    await events.act('Ask');
    await events.askFor('Events TOronto with Family Day Out Tag');
    await expect(events.suggestion).toHaveText('city IN ("Toronto") AND tag = "Family Day Out"');
    await expect(events.ask).not.toContainText('Not used');
    await events.act('Use query');
    await expect(events.eventRows).toHaveCount(1);
  });

  test('a misspelt tag is found and the line under the query says so (criterion 7)', async ({
    events,
  }) => {
    await events.open();
    await events.act('Ask');
    await events.askFor('Famly Day Out tag, not tagged 18+');
    await expect(events.suggestion).toHaveText('tag = "Family Day Out" AND NOT tag IN ("18+")');
    await expect(events.ask).toContainText('“famly day out” is read as the tag “Family Day Out”.');
    await events.act('Use query');
    await expect(events.eventRows).toHaveCount(1);
  });

  test('a tag that no event has writes no category in its place (criterion 7)', async ({
    events,
  }) => {
    await events.open();
    await events.act('Ask');
    await events.askFor('Toronto events with the Family Picnic tag');
    await expect(events.suggestion).toHaveText('city IN ("Toronto")');
    await expect(events.ask).toContainText('Not used: family, picnic, tag');
  });
});
