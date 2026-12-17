// Acceptance Test
// Traces to: L2-087, L2-367
// Description: A picture made with AI carries the label "Illustration" on an event's page and a collection's page.
import { expect, test as app } from '../fixtures/app';
import { collection } from '../fixtures/collection';
import { fullEvent } from '../fixtures/event';
import { appearances, setView } from '../fixtures/reflow';
import { CollectionPage } from '../pages/collection';
import { EventPage } from '../pages/event';

const test = app.extend<{ event: EventPage; collections: CollectionPage }>({
  event: async ({ api, page }, use) => {
    void api;
    await use(new EventPage(page));
  },
  collections: async ({ api, page }, use) => {
    void api;
    await use(new CollectionPage(page));
  },
});
const sizes = [
  { width: 320, height: 640 },
  { width: 1280, height: 800 },
];

test('an uploaded photo and an uploaded hero carry no label (L2-367 criterion 1)', async ({
  event,
  collections,
}) => {
  await event.serve(fullEvent);
  await event.visit();
  await expect(event.cover).toBeVisible();
  await expect(event.illustration).toHaveCount(0);
  await collections.serve();
  await collections.visit();
  await expect(collections.picture).toBeVisible();
  await expect(collections.illustration).toHaveCount(0);
});

test('the label travels with the generated photo only (L2-367 criteria 1 and 3)', async ({
  event,
  page,
}) => {
  const [first, ...rest] = fullEvent.photos;
  await event.serve({ ...fullEvent, photos: [{ ...first, illustration: true }, ...rest] });
  await event.visit();
  await expect(event.illustration).toHaveText(', Illustration');
  // Text over the picture, not part of it, and read once after the alt text.
  await expect(event.gallery).toMatchAriaSnapshot(`
    - img "${first.alt}"
    - text: ", Illustration"
  `);
  await page.getByRole('button', { name: 'Photo 2: ' + rest[0].alt }).click();
  await expect(event.illustration).toHaveCount(0);
  await event.thumbs.first().click();
  await expect(event.illustration).toBeVisible();
});

for (const appearance of appearances) {
  for (const size of sizes) {
    test(`reads on the photo and covers no control at ${size.width} px in ${appearance.name} (L2-367 criterion 3)`, async ({
      event,
      collections,
      page,
    }) => {
      await setView(page, size, appearance);
      const [first, ...rest] = fullEvent.photos;
      await event.serve({ ...fullEvent, photos: [{ ...first, illustration: true }, ...rest] });
      await event.visit();
      await expect(event.illustration).toBeVisible();
      const label = (await event.illustration.boundingBox())!;
      const photo = (await event.cover.boundingBox())!;
      expect(label.x).toBeGreaterThan(photo.x);
      expect(label.y).toBeGreaterThan(photo.y);
      expect(label.y + label.height).toBeLessThan(photo.y + photo.height / 2);
      // The thumbnails stay clear and can be used.
      const thumb = (await event.thumbs.first().boundingBox())!;
      expect(thumb.y).toBeGreaterThan(label.y + label.height);
      expect(await event.sidewaysScroll()).toBe(0);
      expect(await event.accessibilityIssues()).toEqual([]);

      await collections.serve({ ...collection, hero: { ...collection.hero, illustration: true } });
      await collections.visit();
      await expect(collections.illustration).toBeVisible();
      const mark = (await collections.illustration.boundingBox())!;
      const band = (await collections.band.boundingBox())!;
      const picture = (await collections.picture.boundingBox())!;
      // Clear of the name and tagline, and in line with them (criterion 2).
      expect(mark.y).toBeGreaterThan(picture.y);
      expect(mark.y + mark.height).toBeLessThan(band.y);
      const title = (await collections.title.boundingBox())!;
      expect(Math.abs(mark.x - title.x)).toBeLessThan(2);
      expect(await collections.accessibilityIssues()).toEqual([]);
    });
  }
}
