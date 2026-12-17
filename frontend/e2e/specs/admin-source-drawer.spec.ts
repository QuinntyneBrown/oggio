// Acceptance Test
// Traces to: L2-355, L2-085, L2-087, L2-089
// Description: A source opens in a drawer over the list, with its problem, facts, recent runs and actions.
import { expect, sources as all, test } from '../fixtures/admin-sources';
import { appearances } from '../fixtures/reflow';

test('a source opens over the list and gives it back as it was', async ({ sources }) => {
  await sources.open('/jobs');
  await sources.filter('Failing');
  await sources.pick('The Dome');
  await sources.openSource('The Dome');
  await sources.expectPath('/jobs/sources/dome');
  await expect(sources.panel).toBeVisible();
  const place = await sources.scrolled();
  expect(place).toBeGreaterThan(0);
  await expect(sources.results).toHaveCount(2);
  await sources.escape();
  await sources.expectPath('/jobs');
  await expect(sources.panel).toBeHidden();
  await expect(sources.name('The Dome')).toBeFocused();
  expect(await sources.scrolled()).toBe(place);
  await expect(sources.results).toHaveCount(2);
  await expect(sources.selection).toContainText('1 selected');
});

test('the drawer gives the problem, the facts and the recent runs', async ({ sources }) => {
  await sources.open('/jobs/sources/dome');
  await expect(sources.drawerHeading('The Dome')).toBeVisible();
  await expect(sources.drawerLink('https://dome.example/events')).toHaveAttribute(
    'href',
    'https://dome.example/events',
  );
  await expect(sources.notice).toContainText('Publisher unavailable');
  await expect(sources.notice).toContainText('Last read well 29 h ago');
  await expect(sources.notice).toContainText('2 runs in a row');
  await expect(sources.facts).toContainText('TypeWeb page');
  await expect(sources.facts).toContainText('CreditThe Dome');
  await expect(sources.facts).toContainText('Schedule4 times a day');
  await expect(sources.facts).toContainText('Live events20');
  await expect(sources.facts).toContainText('Health, 30 days72% of reads worked');
  await expect(sources.facts).toContainText('Last run5 h ago · 30 s');
  await expect(sources.pastRuns).toHaveCount(6);
  await expect(sources.pastRuns.nth(0)).toContainText('Publisher unavailable');
  await expect(sources.pastRuns.nth(2)).toContainText(
    '+1 new · 5 updated · 2 removed · 3 rejected',
  );
  await expect(sources.pastRuns.nth(3)).toContainText('12 s');
  await expect(sources.pastRunLink(3)).toHaveAttribute('href', '/jobs/runs/run3');
  await sources.choose('All its runs');
  await sources.expectPath('/jobs');
  await expect(sources.query).toHaveValue('SourceRuns | where source = "dome"');
});

for (const [width, panel] of [
  [320, 320],
  [390, 390],
  [768, 520],
  [1280, 520],
])
  test(`at ${width}px the drawer is ${panel}px wide`, async ({ sources }) => {
    await sources.open('/jobs/sources/dome');
    await sources.fit(width);
    await sources.settle();
    const box = await sources.box(sources.panel);
    expect(box.width).toBe(panel);
    expect(box.x + box.width).toBe(width);
    expect(box.y).toBe(0);
    const footer = await sources.box(sources.footer);
    expect(footer.y + footer.height).toBeCloseTo(box.height);
    if (width > 320) expect(footer.height, 'one row of buttons').toBeLessThan(96);
    await expect(sources.pastRuns).toHaveCount(6);
    await sources.checkAccessibility();
  });

test('an owner retries, pauses and resumes from the drawer', async ({ sources, history }) => {
  await sources.open('/jobs/sources/dome');
  await expect(sources.drawerLink('Edit')).toHaveAttribute('href', '/jobs/sources/dome/edit');
  await sources.choose('Retry now');
  await expect(sources.question).toContainText('Run The Dome now?');
  await sources.escape();
  await expect(sources.panel).toBeVisible();
  await sources.choose('Pause');
  await expect(sources.panel).toContainText('Paused. Oggio will not read it until you resume it.');
  await expect(sources.inDrawer('Retry now')).toHaveCount(0);
  await sources.choose('Resume');
  await expect(sources.panel).toContainText('Resumed. Oggio reads it on the next run.');
  await expect(sources.inDrawer('Retry now')).toBeVisible();
  expect(history.saved).toEqual(['pause dome 3', 'resume dome 3']);
});

test('a source awaiting approval leads to its review', async ({ sources }) => {
  await sources.open('/jobs/sources/lido');
  await expect(sources.notice).toContainText('Awaiting approval');
  await expect(sources.drawerLink('Review and approve')).toHaveAttribute(
    'href',
    '/jobs/sources/lido/edit',
  );
  await expect(sources.facts).toContainText('Live events—');
  await expect(sources.facts).toContainText('Last runNever');
  await expect(sources.past).toHaveCount(0);
  await expect(sources.inDrawer('Run now')).toHaveCount(0);
});

test('runs that cannot load offer another try', async ({ sources, history }) => {
  history.broken = true;
  await sources.open('/jobs/sources/dome');
  await expect(sources.past).toContainText('Couldn’t load its runs.');
  history.broken = false;
  await sources.choose('Try again');
  await expect(sources.pastRuns).toHaveCount(6);
});

test('a source that has gone says so', async ({ sources }) => {
  await sources.open('/jobs/sources/unknown');
  await expect(sources.panel).toContainText('Oggio no longer reads this source.');
  await sources.closeDrawer();
  await sources.expectPath('/jobs');
  await expect(sources.results).toHaveCount(all.length);
});

test('the drawer passes the accessibility checks in dark', async ({ sources }) => {
  await sources.view({ width: 1280, height: 900 }, appearances[2]);
  await sources.open('/jobs/sources/dome');
  await expect(sources.pastRuns).toHaveCount(6);
  await sources.checkAccessibility();
});
