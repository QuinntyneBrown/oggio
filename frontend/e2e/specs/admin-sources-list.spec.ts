// Acceptance Test
// Traces to: L2-354, L2-085, L2-087, L2-089
// Description: The list of sources filters, queries, selects and runs sources, as columns or cards by its width.
import { expect, test } from '../fixtures/admin-sources';
import { appearances } from '../fixtures/reflow';

test('filters count the sources and narrow the list with the query', async ({ sources }) => {
  await sources.open('/jobs');
  await expect(sources.filters).toHaveText([
    'All 9',
    'Failing 2',
    'To check 3',
    'Healthy 2',
    'Paused 1',
    'Awaiting approval 1',
  ]);
  await sources.filter('To check');
  await expect(sources.results).toHaveCount(3);
  await expect(sources.films).toHaveCount(0);
  await sources.ask('name ~ "park"');
  await expect(sources.results).toHaveCount(1);
  await sources.filter('All');
  await expect(sources.results).toHaveCount(1);
  await sources.clearQuery();
  await expect(sources.results).toHaveCount(9);
  await expect(sources.films).toHaveAttribute('href', '/jobs/films');
});

test('a row says how a source is read and how it goes', async ({ sources }) => {
  await sources.open('/jobs');
  await sources.fit(1280);
  await expect(sources.heads()).toHaveText([
    'Source',
    'Schedule',
    'Last run',
    'Status',
    'Live events',
    'Health',
  ]);
  await expect(sources.row('Harbour Museum')).toContainText('museum.example');
  await expect(sources.cell('Harbour Museum', 'schedule')).toContainText('4 times a day');
  await expect(sources.cell('Harbour Museum', 'last')).toContainText('5 h ago');
  await expect(sources.cell('Harbour Museum', 'last')).toContainText('+3 · 2 updated · 1 rejected');
  await expect(sources.cell('The Dome', 'last')).toContainText('Failed after 30 s');
  await expect(sources.cell('The Dome', 'reason')).toHaveText('Publisher unavailable');
  await expect(sources.cell('The Dome', 'health')).toContainText('72%');
  await expect(sources.cell('Salt Bay Lido', 'health')).toContainText('—');
  await expect(sources.run('The Dome')).toHaveText(/^Retry/);
  await expect(sources.run('Harbour Museum')).toHaveText(/^Run/);
  await expect(sources.run('Summer Fair')).toHaveCount(0);
});

test('at 1280px the columns line up as designed', async ({ sources }) => {
  await sources.open('/jobs');
  await sources.fit(1280);
  const row = await sources.box(sources.row('Harbour Museum'));
  expect(row.width).toBe(912);
  for (const [part, width] of [
    ['schedule', 120],
    ['last', 120],
    ['events', 100],
    ['health', 60],
  ] as const) {
    const one = await sources.box(sources.cell('Harbour Museum', part));
    const two = await sources.box(sources.cell('The Dome', part));
    expect(two.x).toBe(one.x);
    expect(one.width).toBe(width);
  }
  const film = await sources.box(sources.films);
  expect(film.x).toBe((await sources.box(sources.name('Harbour Museum'))).x);
  expect(film.height).toBeLessThan(64);
  await expect(sources.row('The Dome')).toHaveCSS('border-radius', '16px');
  await sources.checkAccessibility();
});

for (const width of [320, 390, 768, 1024])
  test(`at ${width}px each source is a card`, async ({ sources }) => {
    await sources.open('/jobs');
    await sources.fit(width);
    await expect(sources.heads()).toHaveCount(0);
    const name = await sources.box(sources.name('The Dome'));
    const facts = await sources.box(sources.cell('The Dome', 'last'));
    expect(facts.y).toBeGreaterThan(name.y);
    await expect(sources.cell('The Dome', 'last')).toContainText('Last run 5 h ago');
    await expect(sources.cell('The Dome', 'health')).toContainText('72% healthy');
    await sources.checkAccessibility();
  });

test('selected sources run or retry together, after a question', async ({ sources }) => {
  await sources.open('/jobs');
  await expect(sources.selection).toHaveCount(0);
  await sources.pick('The Dome');
  await sources.pick('Harbour Museum');
  await expect(sources.selection).toContainText('2 selected');
  await sources.retrySelected(1);
  await expect(sources.review).toContainText('Run The Dome now?');
  await sources.escape();
  await sources.runSelected();
  await expect(sources.review).toContainText('Run 2 sources now?');
  await expect(sources.review).toContainText('Harbour Museum');
  await sources.escape();
  await sources.clearSelection();
  await expect(sources.selection).toHaveCount(0);
  await sources.pickAll();
  await expect(sources.selection).toContainText('9 selected');
});

test('a mistake in the query is explained and changes nothing', async ({ sources }) => {
  await sources.open('/jobs');
  await sources.ask('status = "Failed" and failures > 2');
  await expect(sources.results).toHaveCount(1);
  await sources.ask('status = Failed');
  await expect(sources.mistake).toContainText('Put text in double quotes.');
  await expect(sources.results).toHaveCount(1);
  await sources.ask('');
  await expect(sources.results).toHaveCount(9);
});

test('the query is coloured and suggests fields, operators and the values in the list', async ({
  sources,
}) => {
  await sources.open('/jobs');
  await sources.field.type('sta');
  await sources.field.choose('status');
  await sources.field.choose('=');
  await sources.field.choose('"Failed"');
  await expect(sources.query).toHaveValue('status = "Failed" ');
  await expect(sources.field.words('field')).toHaveText(['status']);
  await expect(sources.field.words('value')).toHaveText(['"Failed"']);
  await sources.field.key('Enter');
  await expect(sources.results).toHaveCount(2);
  await expect(sources.field.list).toBeHidden();
  await sources.ask('Runs | where job = "Discovery" | order by startedAt DESC');
  await expect(sources.field.words('keyword')).toHaveText(['Runs', 'where', 'order', 'by', 'DESC']);
  await expect(sources.field.words('error')).toHaveCount(0);
});

test('a query is saved by name and used again', async ({ sources }) => {
  await sources.open('/jobs');
  await sources.ask('health < 80 order by health');
  await expect(sources.results).toHaveCount(2);
  await sources.save('Poor health');
  await sources.reload();
  await expect(sources.results).toHaveCount(9);
  await sources.useSaved('Poor health');
  await expect(sources.results).toHaveCount(2);
  await expect(sources.query).toHaveValue('health < 80 | order by health');
});

test('the list passes the accessibility checks in dark with a selection', async ({ sources }) => {
  await sources.view({ width: 1280, height: 900 }, appearances[2]);
  await sources.open('/jobs');
  await sources.pick('The Dome');
  await sources.checkAccessibility();
});
