// Acceptance Test
// Traces to: L2-330, L2-343
// Description: Publish a collection or its changes after one question, and see everything that is missing first.
import { expect, test } from '../fixtures/admin';
import { sampleCollections, sampleSections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

const dinosaurs = '00000000-0000-4000-8000-000000000003';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('publishes changes after saying where and to whom (L2-330 criteria 1, 3 and 5)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await expect(collection.foot).toBeHidden();
  await collection.write('slug', 'summer');
  await expect(collection.publish).toHaveText('Publish changes');
  await collection.askToPublish();
  await expect(collection.question).toHaveAccessibleName('Publish your changes?');
  await expect(collection.question).toContainText(
    'The page goes live at oggio.ca/c/summer with 3 events. 1,284 subscribers get the next update as normal.',
  );
  await collection.checkAccessibility();
  await collection.confirmPublish('Cancel');
  await expect(collection.question).toBeHidden();
  await expect(collection.publish).toBeFocused();

  await collection.askToPublish();
  const release = await api.hold('collections/*/publish');
  await collection.confirmPublish();
  await expect(collection.publishing).toBeDisabled();
  release();
  await expect(
    collection.status.filter({ hasText: 'Published · oggio.ca/c/summer' }),
  ).toBeVisible();
  await expect(collection.button('View page')).toBeVisible();
  await expect(collection.question).toBeHidden();
  await expect(collection.foot).toBeHidden();
  await expect(collection.title).toBeFocused();
  await expect(collection.history.first()).toContainText('published it · just now');
  expect(api.collections.saved).toEqual([]);
  expect(api.collections.published).toMatchObject([
    { version: 1, slug: 'summer', eventIds: ['e0', 'e1', 'e2'], sections: sampleSections },
  ]);
});

test('keeps the way to publish once changes are saved (L2-330 criterion 1)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.write('tagline', 'Beaches and boats');
  await collection.submit();
  await expect(collection.foot).toContainText(
    'Unpublished changes · the live page won’t change until you publish',
  );
  await expect(collection.save).toBeHidden();
  await collection.askToPublish();
  await collection.confirmPublish();
  await expect(collection.foot).toBeHidden();
  expect(api.collections.published[0]).toMatchObject({ version: 2, tagline: 'Beaches and boats' });
});

test('lists what is missing, and each line leads to its field (L2-330 criterion 4)', async ({
  api,
  collection,
}) => {
  await collection.openAt(dinosaurs);
  await expect(collection.foot).toContainText('Draft · it stays a draft until you publish');
  await expect(collection.publish).toHaveText('Publish');
  await collection.toggle('Before you go');
  await collection.fillField('Heading', '');
  await collection.askToPublish();
  await expect(collection.question).toBeHidden();
  await expect(collection.toFix).toBeFocused();
  await expect(collection.toFix).toContainText('Fix 3 things before publishing');
  await expect(collection.gaps).toHaveText([
    'Enter a tagline',
    'Choose a hero image',
    'Section 3: Enter a heading',
  ]);
  await expect(collection.tagline).toHaveAccessibleDescription(/Enter a tagline\./);
  await collection.checkAccessibility();

  await collection.fix('Section 3: Enter a heading');
  await expect(collection.field('Heading')).toBeFocused();
  await collection.fillField('Heading', 'Before you go');
  await expect(collection.toFix).toContainText('Fix 2 things before publishing');
  await expect(collection.field('Heading')).toBeFocused();
  // It works from the other tab too.
  await collection.showTab(/Events/);
  await collection.fix('Choose a hero image');
  await expect(collection.chooseHero).toBeFocused();
  await collection.replaceHero();
  await collection.pick('Toddlers stacking blocks');
  await collection.useImage();
  await expect(collection.toFix).toContainText('Fix 1 thing before publishing');
  await collection.fix('Enter a tagline');
  await expect(collection.tagline).toBeFocused();
  await collection.write('tagline', 'Fossils');
  await expect(collection.toFix).toBeHidden();
  expect(api.collections.published).toEqual([]);

  await collection.askToPublish();
  await expect(collection.question).toHaveAccessibleName('Publish Dinosaur Days?');
  await collection.confirmPublish();
  await expect(collection.main).toContainText('Published');
  await expect(collection.foot).toBeHidden();
});

test('a page needs a section that shows something (L2-330 criterion 4)', async ({
  api,
  collection,
}) => {
  api.collections.opensWith = [];
  api.collections.opensWithSections = sampleSections.slice(1, 2);
  await collection.openAt();
  await collection.write('slug', 'summer');
  await collection.askToPublish();
  await collection.fix('No section shows anything yet');
  await expect(collection.addSection).toBeFocused();
});

test('a refused publish leads to the field, and a failed one can be tried again (L2-330 criterion 11)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.write('slug', 'little-ones');
  api.collections.refusals.push(
    { status: 400, json: { field: 'slug', detail: 'That link is taken. Choose another.' } },
    { status: 500 },
  );
  await collection.askToPublish();
  await collection.confirmPublish();
  await expect(collection.question).toBeHidden();
  await expect(collection.slug).toBeFocused();
  await expect(collection.slug).toHaveAccessibleDescription(/That link is taken\./);

  await collection.write('slug', 'summer');
  await collection.askToPublish();
  await collection.confirmPublish();
  await expect(collection.alert.filter({ hasText: 'Couldn’t save. Try again.' })).toBeVisible();
  await expect(collection.slug).toHaveValue('summer');
  await collection.act('Try again');
  await expect(collection.status.filter({ hasText: 'Published · ' })).toBeVisible();
  expect(api.collections.published).toHaveLength(3);
});

test('keeps the three buttons on one row of a phone, as the design does (L2-330 criterion 1)', async ({
  collection,
}) => {
  await collection.view({ width: 390, height: 840 }, appearances[0]);
  await collection.openAt();
  await collection.write('slug', 'summer');
  expect(await collection.barRows()).toBe(1);
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      collection,
    }) => {
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt(dinosaurs);
      await collection.write('tagline', 'A');
      await collection.askToPublish();
      await expect(collection.toFix).toBeVisible();
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallTargets()).toEqual([]);
      await collection.fix('Choose a hero image');
      expect(await collection.covered()).toBe(false);

      await collection.openAt();
      await collection.write('slug', 'a-very-long-address-that-has-to-wrap-inside-the-question');
      expect(await collection.covered()).toBe(false);
      await collection.askToPublish();
      await collection.fit(width);
      await collection.checkAccessibility();
    });
  }
}
