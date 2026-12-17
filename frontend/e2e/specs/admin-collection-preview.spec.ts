// Acceptance Test
// Traces to: L2-329, L2-342, L2-343
// Description: See the page in miniature beside the editor, following every edit before it is saved.
import { expect, test } from '../fixtures/admin';
import { sampleCollections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('shows the address, the hero and each section in miniature (L2-329 criterion 11)', async ({
  collection,
}) => {
  await collection.openAt();
  await expect(collection.preview).toContainText('oggio.ca/c/summer-by-the-water');
  await expect(collection.preview).toContainText('Beaches, splash pads and paddling around Ottawa');
  await expect(collection.previewHero).toHaveAttribute('src', '/api/admin/photos/s1');
  await expect(collection.previewHero).toHaveCSS('object-position', '50% 100%');
  await expect(collection.previewBlocks).toHaveText([
    'Toddler soft play',
    /^\s*Everything in this collection · 3\s*$/,
    /Before you go\s*Pack sunscreen/,
    /^\s*For little ones · 6\s*$/,
    'New dates every week',
  ]);
  await expect(collection.thumbs('Everything in this collection')).toHaveCount(3);
  await expect(collection.thumbs('For little ones')).toHaveCount(5);
});

test('follows every edit before it is saved (L2-329 criterion 11)', async ({ api, collection }) => {
  await collection.openAt();
  await collection.write('name', 'Splash');
  await collection.write('tagline', '');
  await collection.write('slug', 'splash');
  await collection.keep('Top');
  await expect(collection.preview).toContainText('oggio.ca/c/splash');
  await expect(collection.preview).toContainText('Splash');
  await expect(collection.preview).not.toContainText('Beaches');
  await expect(collection.previewHero).toHaveCSS('object-position', '50% 0%');
  await collection.write('name', ' ');
  await expect(collection.preview).toContainText('Untitled');

  await collection.toggle('For little ones');
  await collection.fillField('Show up to', '2');
  await expect(collection.previewBlocks.nth(3)).toContainText('For little ones · 2');
  await expect(collection.thumbs('For little ones')).toHaveCount(2);
  await collection.show('This collection’s events');
  await collection.pressSection('Move up: For little ones');
  await expect(collection.previewBlocks.nth(2)).toContainText('For little ones · 2');

  await collection.showTab(/Events/);
  await collection.pressControl('Remove Toddler soft play');
  await collection.pressControl('Remove Baby rhyme time');
  await expect(collection.previewBlocks.nth(2)).toContainText('For little ones · 1');
  await collection.pressControl('Remove Parent and tot swim');
  await expect(collection.previewBlocks.nth(2)).toHaveText(/For little ones · 0\s*No events/);

  await collection.discard();
  await expect(collection.preview).toContainText('oggio.ca/c/summer-by-the-water');
  expect(api.collections.saved).toHaveLength(0);
});

test('leaves out what families won’t see (L2-329 criterion 9)', async ({ api, collection }) => {
  api.collections.ended.push('e0');
  api.collections.rows[0].subscribers = null;
  await collection.openAt();
  await expect(collection.previewBlocks).toHaveText([
    /Everything in this collection/,
    /Before you go/,
    /For little ones/,
  ]);
});

test('a page with no hero keeps its name in the band', async ({ collection }) => {
  await collection.openAt('00000000-0000-4000-8000-000000000003');
  await expect(collection.preview).toContainText('Dinosaur Days');
  await expect(collection.previewHero).toHaveCount(0);
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1 and 8)`, async ({
      api,
      collection,
    }) => {
      api.collections.rows[0].name = 'Unbelievablylongcollectionnamewithoutspaces for everyone';
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt();
      await expect(collection.thumbs('For little ones')).toHaveCount(5);
      expect(await collection.previewPlace()).toBe(width < 992 ? 'under' : 'beside');
      await collection.fit(width);
      await collection.checkAccessibility();
      // Beside the form it stays in view while the form scrolls.
      if (width >= 992) expect(await collection.previewInView()).toBeGreaterThanOrEqual(0);
    });
  }
}
