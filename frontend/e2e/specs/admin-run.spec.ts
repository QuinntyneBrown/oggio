// Acceptance Test
// Traces to: L2-360, L2-054, L2-085, L2-087, L2-089
// Description: One run in full: whether it worked, what it changed, each source's result, a retry and the details.
import { expect, run, states, test } from '../fixtures/admin-run';
import { appearances } from '../fixtures/reflow';

const open = '/jobs/runs/run0';

test('a run says whether it worked and what it changed', async ({ runs }) => {
  await runs.open(open);
  await expect(runs.title).toHaveText(/^Run of Jun 14, /);
  await expect(runs.how).toHaveText('On schedule · all sources');
  await expect(runs.back).toHaveAttribute('href', '/jobs');
  await expect(runs.headline).toHaveText('2 of 6 sources failed');
  await expect(runs.dot).toHaveCSS('background-color', await runs.token('--color-danger-fg'));
  await expect(runs.about).toHaveText('2 read · 1 partly read · 1 skipped · It took 3 min 27 s');
  await expect(runs.figures).toHaveText([
    /New events\s*5/,
    /Updated\s*10/,
    /No longer listed\s*2/,
    /Events checked\s*120/,
    /Live after the run\s*739/,
  ]);
  await expect(runs.events).toHaveAttribute('href', '/events?run=run0');
});

test('its sources are listed by what needs a person first, and filtered', async ({ runs }) => {
  await runs.open(open);
  await expect(runs.names).toHaveText([
    'The Dome',
    'oldzoo.example',
    'Stanmer Park',
    'Harbour Museum',
    'City Library',
    'City Farm',
  ]);
  await expect(runs.rows.nth(0)).toContainText('Publisher unavailable');
  await expect(runs.rows.nth(0)).toContainText('4 s');
  await expect(runs.rows.nth(2)).toContainText('Partly read');
  await expect(runs.rows.nth(2)).toContainText('21 s');
  await expect(runs.names.nth(0)).toHaveAttribute('href', '/jobs/sources/dome');
  await expect(runs.checked).toHaveCount(3);
  await expect(runs.checked.nth(0)).toHaveAttribute('href', '/events?run=run0&source=park');
  await expect(runs.filters).toHaveText([
    /All\s*6/,
    /Failed\s*2/,
    /Partly read\s*1/,
    /Read\s*2/,
    /Skipped\s*1/,
  ]);
  await runs.filter('Failed');
  await expect(runs.rows).toHaveCount(2);
  await runs.filter('Skipped');
  await expect(runs.names).toHaveText(['City Farm']);
});

for (const [state, headline, token] of [
  ['completed', 'All 2 sources read', '--color-success-fg'],
  ['one source', 'The source was read', '--color-success-fg'],
  ['partly read', '1 of 4 sources partly read', '--color-brand-accent'],
  ['stopped', 'Stopped after 4 of 6 sources', '--color-danger-fg'],
  ['not started', 'The run didn’t start', '--color-danger-fg'],
  ['scoring', '739 events scored', '--color-success-fg'],
] as const)
  test.describe(state, () => {
    test.use({ shown: states[state] });
    test('the headline and its dot say so', async ({ runs }) => {
      await runs.open(open);
      await expect(runs.headline).toHaveText(headline);
      await expect(runs.dot).toHaveCSS('background-color', await runs.token(token));
      await expect(runs.bar).toHaveCount(0);
      await expect(runs.list).toHaveCount(['not started', 'scoring'].includes(state) ? 0 : 1);
      await expect(runs.retry).toHaveCount(['partly read', 'stopped'].includes(state) ? 1 : 0);
    });
  });

test.describe('a run that never started', () => {
  test.use({ shown: states['not started'] });
  test('it gives the reason', async ({ runs }) => {
    await runs.open(open);
    await expect(runs.about).toHaveText('Queue unavailable. Nothing changed for families.');
    await expect(runs.facts).toContainText('StartedNever');
  });
});

test.describe('a run of the score', () => {
  test.use({ shown: states.scoring });
  test('it has its scores in place of sources', async ({ runs }) => {
    await runs.open(open);
    await expect(runs.title).toHaveText(/^Scoring of Jun 14, /);
    await expect(runs.figures).toHaveText([
      /New scores\s*12/,
      /Scored\s*739/,
      /Unchanged\s*701/,
      /Failed\s*0/,
    ]);
    await expect(runs.events).toHaveCount(0);
  });
});

test.describe('a run under way', () => {
  test.use({ shown: states.running });
  test('the page follows it to the end', async ({ runs, reply }) => {
    await runs.open(open + '?existing=1');
    await expect(
      runs.text('A run was already under way, so this page follows that one.'),
    ).toBeVisible();
    await expect(runs.headline).toHaveText('Reading 4 of 6 sources');
    await expect(runs.bar).toHaveAttribute('aria-valuenow', '4');
    await expect(runs.bar).toHaveAttribute('aria-valuemax', '6');
    await expect(runs.about).toContainText('This page follows it.');
    await expect(runs.figures.last()).toHaveText(/Live after the run\s*—/);
    await expect(runs.retry).toHaveCount(0);
    reply.next = { ...run };
    await expect(runs.headline).toHaveText('2 of 6 sources failed', { timeout: 14500 });
    await expect(runs.bar).toHaveCount(0);
  });
});

test('an owner retries what failed, after a question', async ({ runs, reply }) => {
  await runs.open(open);
  // The zoo is no longer a source, so it cannot be read again.
  await expect(runs.retry).toHaveText('Retry 2 sources');
  await runs.ask();
  await expect(runs.question).toContainText('The Dome');
  await expect(runs.question).toContainText('Stanmer Park');
  expect(reply.started).toEqual([]);
  await runs.confirm();
  await expect(runs.headline).toHaveText('Waiting to start');
  expect(reply.started).toMatchObject([{ all: false, sources: ['dome', 'park'] }]);
});

test('an editor reads a run that an owner asked for', async ({ api, runs, reply }) => {
  api.session.me = api.members[1];
  reply.next = { trigger: 'Manual', actor: 'someone' };
  await runs.open(open);
  await expect(runs.how).toHaveText('Asked for by an owner · all sources');
  await expect(runs.retry).toHaveCount(0);
});

test('the details hold the times, in UTC on request, and every number', async ({ runs }) => {
  await runs.open(open);
  await runs.showUtc();
  await expect(runs.title).toHaveText('Run of 2026-06-14 08:02 UTC');
  await expect(runs.facts).toContainText('Asked for2026-06-14 08:00 UTC');
  await expect(runs.facts).toContainText('Ended2026-06-14 08:05 UTC');
  await expect(runs.facts).toContainText('Runrun0');
  await expect(runs.facts).toContainText('Version2026.06.12.3');
  await expect(runs.facts).toContainText('Executionoggio-discovery-x7k2p');
  await expect(runs.numbers).toBeHidden();
  await runs.openNumbers();
  await expect(runs.numbers).toContainText('Harbour Museum3224120 KB2026-06-14 12:00 UTC');
});

test('a run that cannot load can be tried again', async ({ runs, reply }) => {
  reply.status = 500;
  await runs.open(open);
  await expect(runs.alert).toContainText('Couldn’t load this run.');
  reply.status = 200;
  await runs.tryAgain();
  await expect(runs.headline).toHaveText('2 of 6 sources failed');
});

test('a run that does not exist says so', async ({ runs, reply }) => {
  reply.status = 404;
  await runs.open(open);
  await expect(runs.title).toHaveText('This run isn’t here.');
  await expect(runs.link('Back to Sources')).toHaveAttribute('href', '/jobs');
});

for (const [width, columns] of [
  [320, false],
  [390, false],
  [768, false],
  [1024, false],
  [1280, true],
  [1440, true],
] as const)
  for (const appearance of appearances)
    test(`fits ${width} px, ${appearance.name}`, async ({ runs }) => {
      await runs.view({ width, height: 900 }, appearance);
      await runs.open(open);
      await expect(runs.rows).toHaveCount(6);
      await runs.fit(width);
      expect(await runs.heads.isVisible()).toBe(columns);
      await runs.openNumbers();
      await runs.fit(width);
      const card = await runs.box(runs.outcome);
      expect((await runs.box(runs.list)).x).toBe(card.x);
      await runs.checkAccessibility();
    });
