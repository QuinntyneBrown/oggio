// Acceptance Test
// Traces to: L2-326, L2-327, L2-330, L2-341, L2-343
// Description: Change a collection's name, tagline, introduction, link and hero, save the draft, and never lose what was typed.
import { expect, test } from '../fixtures/admin';
import { sampleCollections, sampleSections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('opens with the saved details and who changed them (L2-326 criteria 1, 2 and 5, L2-341 criterion 4)', async ({
  collection,
}) => {
  await collection.openAt();
  await expect(collection.title).toHaveText('Summer by the Water');
  await expect(collection.facts).toHaveText(
    '18 events · 1,284 subscribers · edited 30 minutes ago by Priya Shah',
  );
  await expect(collection.name).toHaveValue('Summer by the Water');
  await expect(collection.tagline).toHaveValue('Beaches, splash pads and paddling around Ottawa');
  await expect(collection.intro).toHaveValue('Ottawa is a river city.\n\nNew dates every week.');
  await expect(collection.slug).toHaveValue('summer-by-the-water');
  await expect(collection.details).toContainText('oggio.ca/c/');
  await expect(collection.details).toContainText('19 / 60');
  await expect(collection.details).toContainText('One line under the name');
  await expect(collection.details).toContainText(
    'Changing it keeps the old link working as a redirect.',
  );
  await expect(collection.history).toHaveText(['Priya Shah created it · 30 minutes ago']);
  await expect(collection.bar).toBeHidden();
});

test('says nothing about a redirect, and turns emails off in words, for a draft (L2-326 criteria 1 and 5)', async ({
  collection,
}) => {
  await collection.openAt('00000000-0000-4000-8000-000000000003');
  await expect(collection.facts).toHaveText(/^1 event · emails off · edited /);
  await expect(collection.details).not.toContainText('redirect');
  await collection.write('tagline', 'Fossils');
  await expect(collection.bar).toContainText(
    'Unsaved changes · it stays a draft until you publish',
  );
});

test('saves the draft and opens on what was saved (L2-330 criteria 1 and 2)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.write('name', 'Summer on the Water');
  await expect(collection.title).toHaveText('Summer on the Water');
  await collection.write('tagline', ' Beaches and boats ');
  await expect(collection.bar).toContainText(
    'Unsaved changes · the live page won’t change until you publish',
  );
  const release = await api.hold('collections/*');
  await collection.submit();
  await expect(collection.saving).toBeDisabled();
  release();
  await expect(collection.status.filter({ hasText: 'Draft saved' })).toBeVisible();
  await expect(collection.bar).toBeHidden();
  await expect(collection.tagline).toHaveValue('Beaches and boats');
  await expect(collection.history).toHaveCount(2);
  await expect(collection.history.first()).toContainText('changed the tagline · just now');
  expect(api.collections.saved).toEqual([
    {
      version: 1,
      name: 'Summer on the Water',
      tagline: 'Beaches and boats',
      intro: 'Ottawa is a river city.\n\nNew dates every week.',
      slug: 'summer-by-the-water',
      hero: {
        photoId: 's1',
        alt: 'Children with buckets at the water’s edge',
        focus: 'bottom',
      },
      mode: 'picked',
      rule: '',
      eventIds: ['e0', 'e1', 'e2'],
      sections: sampleSections,
      emails: { on: true, every: 'weekly', headline: '', intro: '' },
    },
  ]);
  // The next save carries the version the last one made.
  await collection.write('tagline', 'Boats');
  await collection.submit();
  await expect.poll(() => api.collections.saved.at(-1)?.version).toBe(2);
});

test('keeps what is typed while a save travels, as a new change (L2-330 criterion 1)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.write('tagline', 'Beaches');
  const release = await api.hold('collections/*');
  await collection.submit();
  await collection.write('tagline', 'Beaches and boats');
  release();
  await expect(collection.history).toHaveCount(2);
  await expect(collection.tagline).toHaveValue('Beaches and boats');
  await expect(collection.save).toBeEnabled();
});

test('keeps only letters, digits and hyphens in the link, where they were typed (L2-326 criterion 4)', async ({
  collection,
}) => {
  await collection.openAt();
  await collection.typeInSlug('É/ 2_B!', 6);
  await expect(collection.slug).toHaveValue('summere2b-by-the-water');
  expect(await collection.caret()).toBe(9);
});

test('says what is wrong beside its field and sends nothing (L2-326 criteria 2 and 4)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.write('name', '  ');
  await collection.write('slug', '-a');
  await collection.submit();
  await expect(collection.name).toHaveAccessibleDescription('Enter a name.');
  await expect(collection.slug).toHaveAccessibleDescription(/Use 3 to 60 characters\.$/);
  await expect(collection.name).toBeFocused();
  expect(api.collections.saved).toEqual([]);
  await collection.checkAccessibility();

  await collection.write('name', 'Summer');
  await expect(collection.name).toHaveAccessibleDescription('');
  await collection.write('slug', 'little-ones');
  api.collections.refusals.push({
    status: 400,
    json: { field: 'slug', detail: 'That link is taken. Choose another.' },
  });
  await collection.submit();
  await expect(collection.slug).toHaveAccessibleDescription(
    /That link is taken\. Choose another\.$/,
  );
  await expect(collection.slug).toBeFocused();
  await expect(collection.slug).toHaveValue('little-ones');
});

test('keeps what was typed when someone else saved first (L2-341 criterion 5)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.write('tagline', 'Mine');
  api.collections.refusals.push({
    status: 409,
    json: {
      detail: 'Tom Okafor changed this collection.',
      actor: 'Tom Okafor',
      at: new Date(Date.now() - 2 * 60_000 - 1_000).toISOString(),
    },
  });
  await collection.submit();
  await expect(collection.stale).toContainText('Tom Okafor changed this collection 2 minutes ago.');
  await expect(collection.stale).toBeFocused();
  await expect(collection.tagline).toHaveValue('Mine');
  await expect(collection.bar).toBeVisible();
  await collection.checkAccessibility();

  await collection.act('Reload');
  await expect(collection.tagline).toHaveValue('Beaches, splash pads and paddling around Ottawa');
  await expect(collection.stale).toBeHidden();
  await expect(collection.bar).toBeHidden();
});

test('keeps every value and offers to try again when a save fails (L2-330 criterion 11)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.write('tagline', 'Boats');
  api.collections.refusals.push({ status: 500 });
  await collection.submit();
  await expect(collection.alert.filter({ hasText: 'Couldn’t save. Try again.' })).toBeVisible();
  await expect(collection.tagline).toHaveValue('Boats');
  await collection.act('Try again');
  await expect(collection.status.filter({ hasText: 'Draft saved' })).toBeVisible();
  expect(api.collections.saved).toHaveLength(2);
});

test('goes back to the saved version, and asks before leaving it (L2-330 criterion 8)', async ({
  collection,
}) => {
  await collection.openAt();
  await collection.write('tagline', 'Boats');
  await collection.discard();
  await expect(collection.tagline).toHaveValue('Beaches, splash pads and paddling around Ottawa');
  await expect(collection.bar).toBeHidden();
  await expect(collection.title).toBeFocused();

  await collection.write('tagline', 'Boats');
  await collection.goBackToList();
  await expect(collection.leaving).toBeVisible();
  await collection.checkAccessibility();
  await collection.answer('Keep editing');
  await expect(collection.tagline).toHaveValue('Boats');
  await collection.goBackToList();
  await collection.answer('Discard changes');
  await expect(collection.title).toHaveText('Collections');
});

test('shows the hero as the page crops it, and changes what stays in view (L2-327 criteria 1 and 7)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await expect(collection.picture).toHaveAccessibleName(
    'Children with buckets at the water’s edge',
  );
  await expect(collection.picture).toHaveCSS('object-position', '50% 100%');
  await expect(collection.focusOn('Bottom')).toHaveAttribute('aria-pressed', 'true');
  await expect(collection.alt).toHaveAccessibleDescription('Read aloud by screen readers');
  await collection.keep('Top');
  await expect(collection.picture).toHaveCSS('object-position', '50% 0%');
  await expect(collection.focusOn('Bottom')).toHaveAttribute('aria-pressed', 'false');
  await collection.write('alt', '');
  await expect(collection.alt).toHaveAccessibleDescription('Required before publishing');
  await collection.submit();
  await expect(collection.bar).toBeHidden();
  expect(api.collections.saved[0].hero).toEqual({ photoId: 's1', alt: '', focus: 'top' });
});

test('takes a hero and its words from the library (L2-327 criteria 2 and 5)', async ({
  collection,
}) => {
  await collection.openAt();
  await collection.replaceHero();
  await expect(collection.sheet).toContainText(
    'Shown wide at the top of the page and in link previews. At least 2400 × 1000 px; keep faces away from the edges.',
  );
  await expect(collection.images).toHaveCount(3);
  await expect(collection.chosen).toHaveAccessibleName('Children with buckets at the water’s edge');
  await collection.checkAccessibility();
  await collection.pick('Toddlers stacking blocks');
  await expect(collection.chosen).toHaveAccessibleName('Toddlers stacking blocks');
  await collection.cancelSheet();
  await expect(collection.sheet).toBeHidden();
  await expect(collection.bar).toBeHidden();

  // It opens on the hero in use again, and Use this image changes nothing until another is picked.
  await collection.replaceHero();
  await expect(collection.chosen).toHaveAccessibleName('Children with buckets at the water’s edge');
  await collection.pick('Toddlers stacking blocks');
  await collection.useImage();
  await expect(collection.sheet).toBeHidden();
  await expect(collection.alt).toHaveValue('Toddlers stacking blocks');
  await expect(collection.focusOn('Middle')).toHaveAttribute('aria-pressed', 'true');
  await expect(collection.bar).toBeVisible();
});

test('uploads a hero with no words yet, and says why a file was refused (L2-327 criteria 3 to 5)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.replaceHero();
  await collection.upload('notes.txt', 'text/plain');
  await expect(collection.refusal).toHaveText('Choose a JPEG or PNG.');
  await collection.upload('huge.jpg', 'image/jpeg', 8 * 1024 * 1024 + 1);
  await expect(collection.refusal).toHaveText('This image is over 8 MB.');
  const small = 'This image is 1600 × 900. Choose one at least 2400 × 1000.';
  api.collections.refusals.push({ status: 400, json: { detail: small } });
  await collection.upload('small.jpg', 'image/jpeg');
  await expect(collection.refusal).toHaveText(small);
  await expect(collection.chosen).toHaveAccessibleName('Children with buckets at the water’s edge');
  await collection.checkAccessibility();

  const release = await api.hold('collections/heroes');
  await collection.upload('canoe-at-dawn.jpg', 'image/jpeg');
  await expect(collection.uploading).toBeDisabled();
  await expect(collection.use).toBeDisabled();
  release();
  await expect(collection.chosen).toHaveAccessibleName('canoe-at-dawn.jpg, just uploaded');
  await expect(collection.refusal).toBeHidden();
  await collection.useImage();
  await expect(collection.alt).toHaveValue('');
  await expect(collection.alt).toHaveAccessibleDescription('Required before publishing');
});

test('starts with no hero, and nothing to crop or describe (L2-327 criterion 1)', async ({
  collection,
}) => {
  await collection.openAt('00000000-0000-4000-8000-000000000003');
  await expect(collection.hero).toContainText('No hero image yet');
  await expect(collection.alt).toBeHidden();
  await collection.replaceHero();
  await expect(collection.chosen).toHaveCount(0);
  await expect(collection.use).toBeDisabled();
  await collection.pick('Toddlers stacking blocks');
  await collection.useImage();
  await expect(collection.picture).toBeVisible();
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} with changes to save (L2-343 criteria 1, 7 and 8)`, async ({
      collection,
    }) => {
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt();
      await collection.write('slug', 'summer');
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallTargets()).toEqual([]);
      expect(await collection.covered()).toBe(false);
    });
  }
}
