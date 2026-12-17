// Acceptance Test
// Traces to: L2-353, L2-085, L2-087
// Description: Sources says how reading is going, charts it, and lists what needs a person, as designed at each width.
import { dashboard, expect, sources as all, test } from '../fixtures/admin-sources';
import { appearances } from '../fixtures/reflow';

test('the title, its line and the actions are those of the design', async ({ sources }) => {
  await sources.open('/jobs');
  await expect(sources.title).toHaveText('Sources');
  await expect(sources.action('Run all')).toBeVisible();
  await expect(sources.action('Add source')).toBeVisible();
  await expect(sources.action('Import events')).toBeVisible();
  await expect(
    sources.action(
      'Where Oggio’s events come from. Each one is read on a schedule and checked on every run.',
    ),
  ).toBeVisible();
});

test('the summary counts what fails, what to check and what is live', async ({ sources }) => {
  await sources.open('/jobs');
  await expect(sources.summary).toContainText('2 failing, 3 to check');
  await expect(sources.summary).toContainText(
    '2 healthy · 1 awaiting approval · 1 paused · 753 live events',
  );
  await expect(sources.dot).toHaveCSS('background-color', await sources.token('--color-danger-fg'));
});

test('the chart totals 14 days, splits them by type and switches measure', async ({ sources }) => {
  await sources.open('/jobs');
  await expect(sources.chart).toContainText('Last 14 days');
  await expect(sources.chart).toContainText('1,400 events read');
  await expect(sources.chart).toContainText('Up 25% a day on the 14 days before');
  await expect(sources.bars).toHaveCount(14);
  await expect(sources.legend).toHaveText(['Web page', 'iCal feed', 'Open data', 'RSS feed']);
  await expect(sources.segments).toHaveCount(4);
  expect(await sources.colours(sources.segments)).toEqual(await sources.colours(sources.keys));
  expect(new Set(await sources.colours(sources.segments)).size).toBe(4);
  await sources.byType.uncheck();
  await expect(sources.segments).toHaveCount(1);
  await expect(sources.legend).toHaveCount(0);
  await sources.range(7).click();
  await expect(sources.range(7)).toHaveAttribute('aria-pressed', 'true');
  await expect(sources.bars).toHaveCount(7);
  await expect(sources.chart).toContainText('700 events read');
  await sources.measure.selectOption('Failed reads');
  await expect(sources.chart).toContainText('4 failed reads');
  await sources.measure.selectOption('Run time');
  await expect(sources.chart).toContainText('1 min average run');
});

test('a table holds every number in the chart', async ({ sources }) => {
  await sources.open('/jobs');
  await sources.showNumbers();
  await expect(sources.days).toHaveCount(14);
  await expect(sources.firstDay).toHaveText(['50', '30', '15', '5', '100']);
});

test('failures come first, then sources to check, then approvals', async ({ sources }) => {
  await sources.open('/jobs');
  await expect(sources.problemNames).toHaveText([
    'The Very Long Name of the Brighton and Hove Bat Group',
    'The Dome',
    'Stanmer Park',
    'Arts Data',
    'City Farm',
  ]);
  await expect(sources.problem('The Dome')).toContainText('Publisher unavailable');
  await expect(sources.problem('The Dome')).toContainText('2 runs in a row');
  await expect(sources.problem('City Farm')).toContainText('Not read yet');
  await sources.retry('The Dome').click();
  await expect(sources.review).toContainText('The Dome');
  await sources.escape();
  await sources.button('See all 6').click();
  await expect(sources.results).toHaveCount(6);
});

test('from LG the chart takes eight columns of twelve and the list four', async ({ sources }) => {
  await sources.open('/jobs');
  await sources.fit(1280);
  const chart = await sources.box(sources.chart);
  const attention = await sources.box(sources.attention);
  expect(attention.y).toBe(chart.y);
  expect(attention.height).toBe(chart.height);
  expect(attention.x - chart.x - chart.width).toBe(24);
  expect([chart.width, attention.width]).toEqual([600, 288]);
  await expect(sources.chart).toHaveCSS('padding-top', '24px');
  await expect(sources.chart).toHaveCSS('border-radius', '24px');
  const name = await sources.box(sources.problemNames.first());
  const retry = await sources.box(sources.retry('Bat Group'));
  expect(retry.x).toBeGreaterThanOrEqual(name.x + name.width);
  await sources.fit(1024);
  const narrow = await sources.box(sources.problemNames.first());
  const below = await sources.box(sources.retry('Bat Group'));
  expect(below.y).toBeGreaterThanOrEqual(narrow.y + narrow.height);
});

for (const width of [320, 390, 768])
  test(`at ${width}px the chart and the list stack`, async ({ sources }) => {
    await sources.open('/jobs');
    await sources.fit(width);
    const chart = await sources.box(sources.chart);
    const attention = await sources.box(sources.attention);
    expect(attention.x).toBe(chart.x);
    expect(attention.y - chart.y - chart.height).toBeCloseTo(24);
    await expect(sources.chart).toHaveCSS('padding-top', width < 768 ? '20px' : '24px');
    await sources.checkAccessibility();
  });

test('the page passes the accessibility checks in dark', async ({ sources }) => {
  await sources.view({ width: 1280, height: 900 }, appearances[2]);
  await sources.open('/jobs');
  await expect(sources.bars).toHaveCount(14);
  expect(new Set(await sources.colours(sources.segments)).size).toBe(4);
  await sources.checkAccessibility();
});

test.describe('everything running', () => {
  test.use({ board: { sources: all.filter((s) => s.status === 'Healthy') } });
  test('says so beside a green dot', async ({ sources }) => {
    await sources.open('/jobs');
    await expect(sources.summary).toContainText('Everything’s running');
    await expect(sources.dot).toHaveCSS(
      'background-color',
      await sources.token('--color-success-fg'),
    );
    await expect(sources.attention).toContainText(
      'Nothing right now. Failed runs and new sources show up here.',
    );
  });
});

test.describe('waiting for approval', () => {
  test.use({ board: { sources: all.filter((s) => ['museum', 'lido'].includes(s.id)) } });
  test('an owner can review the source', async ({ sources }) => {
    await sources.open('/jobs');
    await expect(sources.summary).toContainText('Everything’s running');
    await expect(sources.reviewLink('Salt Bay Lido')).toHaveAttribute(
      'href',
      '/jobs/sources/lido/edit',
    );
  });
});

test.describe('during a run', () => {
  const live = { ...dashboard.runs[0], id: 'now', status: 'Running', progress: 4, checked: null };
  test.use({ board: { runs: [live as never, ...dashboard.runs] } });
  test('the summary follows it', async ({ sources }) => {
    await sources.open('/jobs');
    await expect(sources.link('Reading 4 of 9 sources now')).toHaveAttribute(
      'href',
      '/jobs/runs/now',
    );
  });
});

test.describe('without sources', () => {
  test.use({ board: { sources: [], runs: [], read: [] } });
  test('the page says there are none', async ({ sources }) => {
    await sources.open('/jobs');
    await expect(sources.heading('No sources yet')).toBeVisible();
    await expect(sources.chart).toHaveCount(0);
    await expect(sources.action('Add source').first()).toBeVisible();
  });
});

test('a failed load keeps the title and offers another try', async ({ sources, broken }) => {
  broken.on = true;
  await sources.open('/jobs');
  await expect(sources.heading('Couldn’t load sources.')).toBeVisible();
  await expect(sources.title).toHaveText('Sources');
  broken.on = false;
  await sources.retryLoad.click();
  await expect(sources.bars).toHaveCount(14);
});
