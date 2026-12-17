// Acceptance Test
// Traces to: L2-117, L2-248, L2-085, L2-087, L2-089
// Description: The Home page in Oggio Admin has the preview panel, event rows and publish bar of its design.
import { test, expect } from '../fixtures/admin';
import { appearances } from '../fixtures/reflow';

for (const width of [320, 390, 768, 1280]) {
  test(`the preview is a card on a tinted panel at ${width} px`, async ({ home }) => {
    await home.view({ width, height: 900 }, appearances[0]);
    await home.open();
    await expect(home.previewTitle).toBeVisible();
    const panel = await home.box(home.panel);
    const card = await home.box(home.card);
    expect(card.x - panel.x).toBeGreaterThanOrEqual(12);
    expect(panel.x + panel.width - card.x - card.width).toBeGreaterThanOrEqual(12);
    expect((await home.box(home.date)).height).toBeLessThan(48);
    await home.switchPreview('Phone');
    const phone = Math.min(260, Math.round(card.width));
    await expect.poll(async () => Math.round((await home.box(home.card)).width)).toBe(phone);
    expect((await home.box(home.date)).height).toBeLessThan(80);
    expect((await home.box(home.dateNumber)).height).toBeLessThan(24);
    await home.fit(width);
  });
}

test('one field finds an event and opens the picker', async ({ home, picker }) => {
  await home.view({ width: 1280, height: 900 }, appearances[0]);
  await home.open();
  const field = await home.box(home.finder);
  const opener = await home.box(home.opener);
  expect(opener.x).toBeGreaterThan(field.x);
  expect(opener.x + opener.width).toBeLessThanOrEqual(field.x + field.width);
  expect(opener.height).toBeGreaterThanOrEqual(44);
  await picker.start();
  await expect(picker.dialog).toBeVisible();

  await home.open();
  const picture = await home.box(home.picture('Seashore safari'));
  expect([picture.width, picture.height]).toEqual([64, 48]);
  await expect(home.picture('Lantern parade')).toHaveCSS('opacity', '0.5');
  const events = await home.box(home.events);
  const preview = await home.box(home.preview);
  expect(events.x).toBeGreaterThan(preview.x + preview.width);
});

for (const [width, bottom] of [
  [390, 844],
  [1280, 900],
]) {
  test(`the bar to publish spans the page at ${width} px`, async ({ home }) => {
    await home.view({ width, height: bottom }, appearances[0]);
    await home.open();
    await home.select('Family print workshop');
    const bar = await home.box(home.replacing);
    const main = await home.box(home.main);
    expect([bar.x, bar.width]).toEqual([main.x, main.width]);
    expect(bar.y + bar.height).toBeGreaterThan(bottom - 100);
    await home.fit(width);
  });
}

for (const appearance of appearances) {
  test(`the Home page is accessible in ${appearance.name}`, async ({ home }) => {
    await home.view({ width: 390, height: 844 }, appearance);
    await home.open();
    await home.select('Family print workshop');
    await home.checkAccessibility();
  });
}
