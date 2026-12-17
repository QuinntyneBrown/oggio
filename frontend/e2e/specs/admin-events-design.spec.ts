// Acceptance Test
// Traces to: L2-114, L2-115, L2-128
// Description: The event list has the sizes, columns, icons and states of its design at each width.
import { expect, test } from '../fixtures/admin';
import { score } from '../fixtures/admin-scores';

const sizes = [
  { width: 390, title: '30px', picture: [80, 56] },
  { width: 768, title: '40px', picture: [96, 64] },
  { width: 1280, title: '40px', picture: [96, 64] },
];

for (const { width, title, picture } of sizes) {
  test(`at ${width}px the title, pictures and text have the design's sizes`, async ({ events }) => {
    await events.open();
    await events.fit(width);
    await expect(events.title).toHaveCSS('font-size', title);
    for (const name of ['Seashore safari', 'Lantern parade']) {
      const box = await events.box(events.picture(name));
      expect([box.width, box.height]).toEqual(picture);
    }
    const name = events.row('Seashore safari').locator('strong').first();
    await expect(name).toHaveCSS('font-size', width < 768 ? '15px' : '16px');
    const when = events.row('Seashore safari').getByText('Hove Lagoon');
    await expect(when).toHaveCSS('font-size', '14px');
  });
}

test('every filter and its count share one line from MD', async ({ events }) => {
  await events.open();
  for (const width of [768, 1280]) {
    await events.fit(width);
    const first = await events.box(events.tab('All'));
    const last = await events.box(events.tab('Drafts'));
    expect(last.y).toBe(first.y);
  }
  const ink = await events.title.evaluate((h) => getComputedStyle(h).color);
  await expect(events.tab('All')).toHaveCSS('color', ink);
});

test('from XL the columns are 130, 150 and 120 px wide, 24 px apart', async ({ events }) => {
  await events.open();
  await events.fit(1280);
  await expect(events.columns).toHaveCSS('column-gap', '24px');
  const heads = events.columns.locator('span');
  const widths = await heads.evaluateAll((all) =>
    all.slice(1, 4).map((head) => Math.round(head.getBoundingClientRect().width)),
  );
  expect(widths).toEqual([130, 150, 120]);
  for (const row of ['Seashore safari', 'Storytime']) {
    const cells = await events.row(row).locator('.wide').all();
    for (const [i, cell] of cells.entries())
      expect((await events.box(cell)).x).toBe((await events.box(heads.nth(i + 1))).x);
  }
});

test('a long title beside Home keeps its words whole', async ({ events, api }) => {
  const long = 'Seashore safari with the rangers of Hove';
  api.data.events.find((event) => event.id === 'seashore')!.title = long;
  await events.open();
  for (const width of [320, 390, 768, 992, 1200]) {
    await events.fit(width);
    const name = events.row(long).locator('strong').first();
    // Five lines of text at most, and wide enough for "Seashore".
    expect((await events.box(name)).height).toBeLessThanOrEqual(5 * 24);
    expect((await events.box(name)).width).toBeGreaterThanOrEqual(68);
    await expect(events.homeMarker(long)).toBeVisible();
  }
});

test('the status is a dot and a word, and what is missing is red beside an icon', async ({
  events,
  api,
}) => {
  score(api, 'seashore', { number: 71, proposed: 53 });
  score(api, 'print', { number: 88, overridden: true });
  await events.open();
  await events.fit(1280);
  const published = events.publication('Seashore safari', 'Published');
  await expect(published).toHaveCSS('background-color', 'rgba(0, 0, 0, 0)');
  await expect(published).toHaveCSS('font-size', '14px');
  const danger = await events.token('--color-danger-fg');
  for (const words of ['1 missing alt text', '71 → 53']) {
    const note = events.scoreLink('Seashore safari').locator('..').locator('..').getByText(words);
    const shown = note.filter({ visible: true });
    await expect(shown).toHaveCSS('color', danger);
    await expect(shown.locator('og-icon')).toHaveCount(1);
  }
  const overridden = events.scoreLink('Family print workshop').getByText('Overridden');
  await expect(overridden.locator('og-icon')).toHaveCount(1);
});

test('the sidebar is tinted, and 232 then 256 px wide', async ({ events }) => {
  await events.open();
  for (const [width, rail] of [
    [768, 232],
    [1280, 256],
  ]) {
    await events.fit(width);
    expect((await events.box(events.sidebar)).width).toBe(rail);
  }
  await expect(events.sidebar).toHaveCSS('background-color', await events.token('--color-bg-rail'));
  const current = events.sidebar.locator('nav a.active');
  await expect(current).toHaveCSS('background-color', await events.token('--color-bg-surface'));
});

test('the row menu has rounded corners, bold actions and its own picture for the score', async ({
  events,
  page,
}) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await events.open();
  await events.fit(1280);
  await events.openMenu('Lantern parade');
  await expect(events.menu).toHaveCSS('border-radius', '16px');
  expect((await events.box(events.menu)).width).toBe(256);
  for (const item of await events.menu.getByRole('menuitem').all())
    await expect(item).toHaveCSS('font-weight', '600');
  const pictures = await events.menu
    .locator('[role=menuitem] > og-icon:first-child svg')
    .evaluateAll((all) => all.map((svg) => svg.innerHTML));
  expect(new Set(pictures).size).toBe(4);
  // An arrow ends each action that opens something. The last one here is switched off.
  const item = await events.box(events.manage);
  const arrow = await events.box(events.manage.locator('og-icon svg').last());
  expect(item.x + item.width - arrow.x - arrow.width).toBe(12);
  await expect(events.feature.locator('og-icon')).toHaveCount(1);
});

for (const width of [390, 1280]) {
  test(`at ${width}px blank rows are the size of real ones`, async ({ events, api }) => {
    const release = await api.hold('events');
    await events.open();
    await events.fit(width);
    await expect(events.blanks).toHaveCount(6);
    await expect(events.tab('All')).toHaveText(/^\s*All\s*$/);
    const search = await events.box(events.searchBox);
    const blank = await events.box(events.blanks.first());
    const picture = await events.box(events.blanks.first().locator('.thumbnail'));
    release();
    await expect(events.rows.first()).toBeVisible();
    expect(await events.box(events.searchBox)).toEqual(search);
    const real = await events.box(events.rows.first());
    const cover = await events.box(events.picture('Seashore safari'));
    expect([picture.width, picture.height]).toEqual([cover.width, cover.height]);
    if (width === 1280) expect(blank.height).toBe(real.height);
  });
}

test('a failed list says what to do, with the words alone as the alert', async ({ events, api }) => {
  await api.failNext('events');
  await events.open();
  await expect(events.alert).toHaveText(
    /^\s*Couldn’t load events\.\s*Check your connection and try again\.\s*$/,
  );
  await events.retry();
  await expect(events.rows).toHaveCount(5);
});
