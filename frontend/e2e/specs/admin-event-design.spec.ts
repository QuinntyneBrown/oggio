// Acceptance Test
// Traces to: L2-116, L2-129, L2-130, L2-085, L2-087, L2-089
// Description: One event's Images and Score pages in Oggio Admin have the notices, badges, icons and spacing of their design.
import { test, expect } from '../fixtures/admin';
import { score } from '../fixtures/admin-scores';
import { appearances } from '../fixtures/reflow';

const note = {
  name: 'Tom Okafor',
  at: '2026-06-08T08:10:00Z',
  reason: 'The crowding complaints are out of date.',
};

for (const width of [320, 390, 768, 1280]) {
  test(`the missing alt text notice stands clear of the tabs at ${width} px`, async ({
    images,
    scorePage,
  }) => {
    await images.view({ width, height: 900 }, appearances[0]);
    await images.visit('seashore');
    const tabs = await images.box(scorePage.tabs);
    const notice = await images.box(images.altNotice);
    const gallery = await images.box(images.gallery);
    expect(notice.y - tabs.y - tabs.height).toBeGreaterThanOrEqual(20);
    expect(gallery.y - notice.y - notice.height).toBeGreaterThanOrEqual(28);
    expect([notice.x, notice.width]).toEqual([tabs.x, tabs.width]);
    if (width === 1280) expect(notice.height).toBeLessThanOrEqual(48);
    await images.fit(width);
  });
}

test('the notice and the photo it is about share the danger colours', async ({ images }) => {
  await images.view({ width: 1280, height: 900 }, appearances[0]);
  await images.visit('seashore');
  await expect(images.altNotice).toHaveCSS('background-color', 'rgb(249, 222, 219)');
  await expect(images.altNotice).toHaveCSS('border-top-width', '0px');
  await expect(images.noAltBadge).toHaveCSS('background-color', 'rgb(179, 38, 30)');
  await expect(images.coverStar).not.toHaveCSS('fill', 'none');
  await expect(images.hint).toHaveCSS('border-top-width', '0px');
  await expect(images.hint).not.toHaveCSS('background-color', 'rgba(0, 0, 0, 0)');
});

test('the way back and the tabs are quiet, and the current tab is ink', async ({
  images,
  scorePage,
}) => {
  await scorePage.view({ width: 1280, height: 900 }, appearances[0]);
  await images.visit('seashore');
  const quiet = await images.textColour(scorePage.scoreTab);
  expect(await images.textColour(images.back)).toBe(quiet);
  expect(await images.textColour(images.addMore)).toBe(quiet);
  const ink = await images.textColour(scorePage.imagesTab);
  expect(ink).not.toBe(quiet);
  await expect(scorePage.imagesTab).toHaveCSS('border-bottom-color', ink);
  await expect(scorePage.imagesTab).toHaveCSS('border-bottom-width', '2px');
});

test('the score card names its source and actions with icons', async ({ scorePage, api }) => {
  score(api, 'seashore');
  score(api, 'print', { number: 88, overridden: true, note });
  await scorePage.view({ width: 1280, height: 900 }, appearances[0]);
  await scorePage.open('seashore');
  await expect(scorePage.icons(scorePage.source)).toHaveCount(1);
  await expect(scorePage.icons(scorePage.override)).toHaveCount(1);
  await expect(scorePage.icons(scorePage.rescore)).toHaveCount(1);
  await expect(scorePage.icons(scorePage.byAi)).toHaveCount(1);
  await expect(scorePage.cardLabel).toHaveCSS('font-size', '14px');
  await scorePage.open('print');
  await expect(scorePage.icons(scorePage.source)).toHaveCount(2);
  await expect(scorePage.icons(scorePage.change)).toHaveCount(1);
  await expect(scorePage.icons(scorePage.revert)).toHaveCount(1);
  await expect(scorePage.source).toContainText('“The crowding complaints are out of date.”');
});

test('history marks what a person did, without numbers', async ({ scorePage, api }) => {
  score(api, 'print', {
    number: 88,
    overridden: true,
    note,
    history: [
      { kind: 'override', number: 88, from: 91, actor: 'Tom Okafor', at: note.at },
      { kind: 'scored', number: 91, from: null, actor: null, at: '2026-06-07T08:10:00Z' },
    ],
  });
  await scorePage.view({ width: 1280, height: 900 }, appearances[0]);
  await scorePage.open('print');
  await expect(scorePage.history).toHaveCount(2);
  await expect(scorePage.history.first()).toHaveCSS('list-style-type', 'none');
  const [person, engine] = await scorePage.historyMarks();
  expect(person).not.toBe('rgba(0, 0, 0, 0)');
  expect(person).not.toBe(engine);
});

for (const width of [320, 390, 768, 1280]) {
  test(`a held score is a tinted notice with whole buttons at ${width} px`, async ({
    scorePage,
    api,
  }) => {
    score(api, 'seashore', { number: 71, proposed: 53, cause: 'Six new reviews since Tuesday.' });
    await scorePage.view({ width, height: 900 }, appearances[0]);
    await scorePage.open('seashore');
    await expect(scorePage.notice).toHaveCSS('background-color', 'rgb(249, 222, 219)');
    await expect(scorePage.notice).toHaveCSS('border-top-width', '0px');
    const [own, accept] = await scorePage.noticeBoxes();
    // Side by side from MD, and one above the other below it.
    if (width < 768) expect(accept.y).toBeGreaterThan(own.y + own.height);
    else expect(accept.y).toBe(own.y);
    expect(own.height).toBe(44);
    expect(accept.height).toBe(44);
    await scorePage.fit(width);
  });
}

test('both pages stay readable in dark', async ({ images, scorePage, api }) => {
  score(api, 'seashore', { number: 71, proposed: 53 });
  await images.view({ width: 390, height: 844 }, appearances[2]);
  await images.visit('seashore');
  await expect(images.altNotice).toBeVisible();
  await images.checkAccessibility();
  await scorePage.open('seashore');
  await expect(scorePage.notice).toBeVisible();
  await scorePage.checkAccessibility();
});
