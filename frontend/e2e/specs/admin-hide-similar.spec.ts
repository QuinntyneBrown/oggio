// Acceptance Test
// Traces to: L2-404
// Description: An editor hides an event and others of its kind from Admin Events in one action, reviews the titles first, and gets them back by removing one query condition.
import { expect, test } from '../fixtures/admin';

// Recurring drop-ins at a recreation centre, with a one-off tournament, a class of another kind and a concert.
const listings: [title: string, count: number, category: string, activity: string[]][] = [
  ['Leisure Swim', 3, 'Sport', ['Swimming']],
  ['Leisure Skate', 2, 'Sport', ['Skating']],
  ['Basketball', 2, 'Sport', []],
  ['Volleyball', 2, 'Sport', []],
  ['Track', 2, 'Sport', []],
  ['Open Gym', 1, 'Sport', []],
  ['Winter Hockey Tournament', 1, 'Sport', ['Hockey']],
  ['Pottery class', 2, 'Arts', ['Pottery']],
  ['Charlie Brown Christmas', 1, 'Music', ['Music']],
];
const total = listings.reduce((sum, [, count]) => sum + count, 0);

test.beforeEach(({ api }) => {
  const [first] = api.data.events;
  const events = listings.flatMap(([title, count]) =>
    Array.from({ length: count }, (_, n) => ({
      ...first,
      id: title.toLowerCase().replaceAll(' ', '-') + '-' + n,
      title,
      venue: 'Birch Community Centre',
    })),
  );
  const facts = Object.fromEntries(
    events.map(({ id, title }) => {
      const [, , category, activity] = listings.find(([name]) => name === title)!;
      return [id, { category, activity, city: 'Toronto', price: 0 }];
    }),
  );
  Object.assign(api.data, { events, facts, today: '2026-06-13' });
});

test('hides Leisure Swim and the drop-ins like it, and brings them back (L2-404)', async ({
  events,
  api,
}) => {
  const { hiding } = events;
  await events.open();
  await expect(events.shown).toHaveText(`${total} of ${total}`);
  const before = api.requests.length;

  // Criteria 1 and 2: the action is in each row's menu, after Details, and proposes titles of the same kind.
  await events.openMenuOf('Charlie Brown Christmas');
  await expect(events.menuItems).toHaveText([
    'Manage images',
    'Score and override',
    'Details',
    'Hide similar',
    /home page/,
  ]);
  await events.pressEscape();
  const dialog = await events.hideSimilar('Leisure Swim');
  await expect(dialog).toBeVisible();
  const titles = hiding.titles(dialog);
  await expect(titles).toHaveCount(6);
  for (const [n, title] of [
    'Leisure Swim',
    'Basketball',
    'Leisure Skate',
    'Track',
    'Volleyball',
    'Open Gym',
  ].entries()) {
    await expect(titles.nth(n)).toHaveAccessibleName(title);
    await expect(titles.nth(n)).toBeChecked();
  }

  // Criterion 3: untick one to keep it. The button and the preview follow the ticks.
  await hiding.title(dialog, 'Volleyball').uncheck();
  await expect(
    hiding.says(
      dialog,
      'NOT title IN ("Leisure Swim", "Basketball", "Leisure Skate", "Track", "Open Gym")',
    ),
  ).toBeVisible();
  await hiding.choose(dialog, 'Hide 5 titles');

  // Criterion 4: the hidden events leave the list and the counts, and Undo puts them back.
  await expect(dialog).toBeHidden();
  await expect(events.shown).toHaveText(`${total - 10} of ${total}`);
  await expect(events.row('Volleyball')).toHaveCount(2);
  await expect(events.row('Leisure Swim')).toHaveCount(0);
  await expect(events.tab('All')).toHaveAccessibleName('All ' + (total - 10));
  await expect(events.words('Hid 5 titles. Remove the chip to bring them back.')).toBeVisible();
  await events.act('Undo');
  await expect(events.shown).toHaveText(`${total} of ${total}`);
  await events.hideSimilar('Leisure Swim');
  await hiding.title(dialog, 'Volleyball').uncheck();
  await hiding.choose(dialog, 'Hide 5 titles');
  await expect(events.shown).toHaveText(`${total - 10} of ${total}`);

  // Criterion 5: one ordinary condition, shown as a chip with every title in its name.
  await expect(
    events.chip('Remove Not Leisure Swim, Basketball, Leisure Skate, Track, Open Gym'),
  ).toBeVisible();
  await expect(events.words('Not Leisure Swim, Basketball +3')).toBeVisible();

  // Criteria 6 and 9: nothing else is of the class's kind, and hiding it joins the same condition.
  const pottery = await events.hideSimilar('Pottery class');
  await expect(
    hiding.says(
      pottery,
      'Couldn’t find events like this one, so only “Pottery class” will be hidden.',
    ),
  ).toBeVisible();
  await expect(hiding.titles(pottery)).toHaveCount(1);
  await hiding.choose(pottery, 'Hide 1 title');
  await expect(events.row('Pottery class')).toHaveCount(0);
  await events.act('Query');
  await expect(events.query.input).toHaveValue(
    'NOT title IN ("Leisure Swim", "Basketball", "Leisure Skate", "Track", "Open Gym", "Pottery class") ORDER BY startTime ASC',
  );

  // Criterion 7: the condition stays after opening an event and coming back, and after a reload.
  await events.openEvent('Volleyball');
  await events.expectAddress(/\/events\/volleyball-0\/images/);
  await events.back();
  await events.expectAddress(/\/events\?/);
  await expect(events.shown).toHaveText(`${total - 12} of ${total}`);
  await events.reload();
  await expect(events.shown).toHaveText(`${total - 12} of ${total}`);
  await expect(events.row('Leisure Swim')).toHaveCount(0);

  // Criterion 5: removing the condition brings every event back.
  await events.act('Filters');
  await events.removeChip(/^Remove Not Leisure Swim/);
  await expect(events.shown).toHaveText(`${total} of ${total}`);

  // Criterion 8: nothing was written. Only pages were read.
  expect(api.requests.slice(before).filter((request) => !request.startsWith('GET '))).toEqual([]);
});

test('Cancel and Escape change nothing, and the action works by keyboard (L2-404)', async ({
  events,
}) => {
  const { hiding } = events;
  await events.open();
  const dialog = await events.hideSimilarByKeyboard('Charlie Brown Christmas');
  await expect(dialog).toBeVisible();
  await events.pressEscape();
  await expect(dialog).toBeHidden();
  await expect(events.shown).toHaveText(`${total} of ${total}`);

  await events.hideSimilar('Charlie Brown Christmas');
  await hiding.titles(dialog).uncheck();
  await expect(hiding.button(dialog, 'Hide titles')).toBeDisabled();
  await expect(hiding.says(dialog, 'Nothing, tick a title to hide it')).toBeVisible();
  await hiding.choose(dialog, 'Cancel');
  await expect(events.shown).toHaveText(`${total} of ${total}`);
  await expect(events.words(/^Not /)).toHaveCount(0);
});
