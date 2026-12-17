// Acceptance Test
// Traces to: L2-265, L2-266, L2-268, L2-276
// Description: Import events has the drop target, destinations, notes and progress card of its design.
import { test, expect } from '../fixtures/admin-import';
import { appearances } from '../fixtures/reflow';

test('the target, the destinations and the notes follow the design', async ({ imports }) => {
  await imports.view({ width: 1280, height: 900 }, appearances[0]);
  await imports.open('/jobs/import');
  const title = await imports.box(imports.title);
  expect((await imports.box(imports.template)).x).toBeGreaterThan(title.x + title.width);
  const target = await imports.box(imports.target);
  const notes = await imports.box(imports.notes);
  expect(notes.x).toBeGreaterThan(target.x + target.width);
  expect(notes.y).toBe(target.y);
  expect(target.width / notes.width).toBeGreaterThan(1.9);
  await expect(imports.target).toHaveCSS('border-top-left-radius', '24px');
  await expect(imports.target).toHaveCSS('border-top-style', 'dashed');

  const ring = /0px 0px 0px 2px/;
  await expect(imports.option(imports.drafts)).toHaveCSS('box-shadow', ring);
  await expect(imports.option(imports.live)).not.toHaveCSS('box-shadow', ring);
  await imports.chooseLive();
  await expect(imports.option(imports.live)).toHaveCSS('box-shadow', ring);

  await imports.hover();
  await expect(imports.heading('Drop to upload')).toBeVisible();
});

for (const appearance of appearances) {
  test(`one card stands for a file on its way in ${appearance.name}`, async ({ imports }) => {
    await imports.view({ width: 390, height: 844 }, appearance);
    await imports.open('/jobs/import');
    const release = await imports.holdNextPart();
    await imports.choose('events.json', 40 * 1024);
    await expect(imports.card).toContainText('Uploading');
    await expect(imports.card).toContainText('events.json');
    await expect(imports.card).toContainText('0 KB of 40 KB');
    await expect(imports.card).toContainText('0%');
    await expect(imports.progress).toHaveCSS('height', '10px');
    await expect(imports.drafts).toBeHidden();
    await expect(imports.notes).toBeHidden();
    await imports.checkAccessibility();
    release();
    await expect(imports.found).toBeVisible();
    await expect(imports.drafts).toBeDisabled();

    await imports.chooseAnother();
    await imports.dropNextPart();
    await imports.choose('events.json', '[{}]');
    await expect(imports.heading('The connection dropped')).toBeVisible();
    await expect(imports.notes).toBeHidden();
    await imports.checkAccessibility();
    for (const width of [320, 768, 1280]) await imports.fit(width);
  });
}
