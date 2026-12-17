// Acceptance Test
// Traces to: L2-087, L2-088, L2-363, L2-364, L2-365
// Description: Generate two pictures from a prompt, change one, and add it to an event or use it as a hero.
import { expect, test } from '../fixtures/admin';
import { sampleCollections } from '../fixtures/admin-collections';

const drafted =
  'Natural photograph of families at “Lantern parade”, at Hove Park, children in the foreground, soft daylight, documentary style';

test.beforeEach(({ api }) => {
  api.session.imageGeneration = true;
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('offers no generation where the server has no key (L2-363 criterion 1)', async ({
  api,
  images,
}) => {
  api.session.imageGeneration = false;
  await images.visit('lanterns');
  await expect(images.empty).toBeVisible();
  await expect(images.emptyUpload).toBeVisible();
  await expect(images.generateButton).toBeHidden();
  await expect(images.generateOne).toBeHidden();
  await expect(images.main).toContainText('Drop photos here, or upload them.');
  await images.visit('seashore');
  await expect(images.addMore).toBeVisible();
  await images.startUpload();
  await expect(images.upload.dialog).toBeVisible();
  await expect(images.generateInstead).toBeHidden();
});

test('generates two options for an event, waits honestly, and adds the picked one (L2-363 criteria 2 to 4, L2-364)', async ({
  api,
  images,
}) => {
  const { generate } = images;
  await images.visit('lanterns');
  await expect(images.main).toContainText(
    'Upload a photo, or generate an illustration from the event details.',
  );
  await images.generateOne.click();
  await expect(generate.dialog).toBeVisible();
  await expect(generate.prompt).toHaveValue(drafted);
  await expect(generate.field).toContainText('4:3');
  await expect(generate.field).toContainText(
    'Drafted from the event. Say who’s in it, where, the light and the mood. No logos or real people.',
  );
  await expect(generate.note).toContainText(
    'Made by Nano Banana (Gemini 2.5 Flash Image) through Oggio’s server. Images carry Google’s SynthID watermark and are marked “Illustration” on the event’s page.',
  );
  await generate.write(' ');
  await expect(generate.start).toBeDisabled();
  await generate.write('Families with paper lanterns at dusk');
  await images.checkAccessibility();

  const release = await api.hold('generated-images');
  try {
    await generate.generate();
    await expect(generate.pulses).toHaveCount(2);
    await expect(generate.progress).toContainText(/Generating two options… \d+s/);
    await expect(generate.status).toHaveText('Generating two options…');
    await expect(generate.prompt).toHaveAttribute('readonly', '');
    await expect(generate.start).toBeHidden();
  } finally {
    release();
  }
  await expect(generate.options).toHaveCount(2);
  await expect(generate.option(1)).toHaveAttribute('aria-pressed', 'true');
  await expect(generate.option(1)).toBeFocused();
  await expect(generate.status).toHaveText(
    'Pick one. You can change it with a short instruction before using it.',
  );
  expect(api.generations).toEqual([
    { kind: 'event', prompt: 'Families with paper lanterns at dusk' },
  ]);
  await images.checkAccessibility();

  await generate.pick(2);
  await expect(generate.option(2)).toHaveAttribute('aria-pressed', 'true');
  await expect(generate.option(1)).toHaveAttribute('aria-pressed', 'false');
  await generate.pick(1);
  await generate.use('Add to event').click();
  await expect(generate.dialog).toBeHidden();
  await expect(images.notice).toContainText('Generated image added. Check its alt text.');
  await expect(images.heading('1 image')).toBeVisible();
  const tile = images.photo('Families carrying paper lanterns at dusk — Cover — Generated');
  await expect(tile).toContainText('Generated');
  await expect(tile).toHaveAttribute('aria-pressed', 'true');
  await expect(images.alt).toHaveValue('Families carrying paper lanterns at dusk');
  await expect(images.origin).toHaveText('Generated');
  await expect(images.madeWith).toContainText('Made with Nano Banana');
  await expect(images.madeWith).toContainText('Families see it labelled “Illustration”.');
  await expect(images.madeWith).toContainText('Prompt: Families with paper lanterns at dusk');
  await images.checkAccessibility();
});

test('changes only the picked option, and asks for new ones (L2-363 criteria 5 and 6)', async ({
  api,
  images,
}) => {
  const { generate } = images;
  await images.visit('seashore');
  await images.generateButton.click();
  await generate.generate();
  await expect(generate.options).toHaveCount(2);
  await expect(generate.apply).toBeDisabled();
  await generate.pick(2);
  const other = await generate.picture(1).getAttribute('src');

  const release = await api.hold('generated-images/g2/change');
  try {
    await generate.change('warmer light');
    await expect(generate.pulses).toHaveCount(1);
    await expect(generate.progress).toContainText(/Changing option 2… \d+s/);
    await expect(generate.picture(1)).toHaveAttribute('src', other!);
    await expect(generate.use('Add to event')).toBeDisabled();
    await expect(generate.again).toBeDisabled();
  } finally {
    release();
  }
  await expect(generate.picture(2)).toHaveAttribute('src', '/api/admin/photos/g3');
  await expect(generate.picture(1)).toHaveAttribute('src', other!);
  await expect(generate.instruction).toHaveValue('');
  await expect(generate.option(2)).toBeFocused();
  expect(api.generations.at(-1)).toEqual({ id: 'g2', instruction: 'warmer light' });

  await generate.again.click();
  await expect(generate.picture(2)).toHaveAttribute('src', '/api/admin/photos/g2');
  expect(api.generations).toHaveLength(3);

  // The picked option after a change is the changed one.
  await generate.pick(2);
  await generate.change('more children');
  await expect(generate.picture(2)).toHaveAttribute('src', '/api/admin/photos/g3');
  await generate.use('Add to event').click();
  await expect(images.heading('4 images')).toBeVisible();
  await expect(images.photo('Lanterns in warmer light — Generated')).toBeVisible();
});

test('shows one option when only one came back (L2-363 criterion 4)', async ({ api, images }) => {
  api.generated = [api.generated[1]];
  await images.visit('seashore');
  await images.generateTile.click();
  await images.generate.generate();
  await expect(images.generate.options).toHaveCount(1);
  await expect(images.generate.status).toHaveText(
    'One option came back. You can change it with a short instruction before using it.',
  );
  // With no sentence from the model, the picture arrives without alt text and is not the cover.
  await images.generate.use('Add to event').click();
  await expect(images.photo('Image 4 without alt text — Generated — No alt')).toBeVisible();
});

test('says when the model declines, a limit is reached or the options are gone (L2-363 criteria 7 and 8)', async ({
  api,
  images,
}) => {
  const { generate } = images;
  await images.visit('seashore');
  await images.startUpload();
  await images.generateInstead.click();
  await expect(images.upload.dialog).toBeHidden();
  await expect(generate.dialog).toBeVisible();

  await api.failNext('generated-images', 422, 'Nano Banana wouldn’t make this one.');
  await generate.generate();
  await expect(generate.alert).toContainText('Nano Banana wouldn’t make this one');
  await expect(generate.alert).toContainText(
    'The prompt may ask for a logo or a real person. Describe the scene instead, then try again.',
  );
  await expect(generate.prompt).toBeFocused();
  await expect(generate.options).toHaveCount(0);
  await images.checkAccessibility();

  await api.failNext(
    'generated-images',
    429,
    'You can generate 3 times a minute. Try again in 42 seconds.',
  );
  await generate.generate();
  await expect(generate.alert).toHaveText(
    'You can generate 3 times a minute. Try again in 42 seconds.',
  );

  await api.failNext('generated-images', 500);
  await generate.generate();
  await expect(generate.alert).toHaveText('Couldn’t generate an image. Try again.');

  await generate.generate();
  await expect(generate.alert).toBeHidden();
  await expect(generate.options).toHaveCount(2);

  // A declined change keeps the options.
  await api.failNext('generated-images/g1/change', 422);
  await generate.change('add the mayor');
  await expect(generate.alert).toContainText('Nano Banana wouldn’t make this one');
  await expect(generate.options).toHaveCount(2);
  await expect(generate.instruction).toHaveValue('add the mayor');

  // Drafts that are gone cannot be used: the panel starts again.
  await api.failNext(
    'events/seashore/images/generated',
    409,
    'These options have expired. Generate again.',
  );
  await generate.use('Add to event').click();
  await expect(generate.alert).toHaveText('These options have expired. Generate again.');
  await expect(generate.options).toHaveCount(0);
  await expect(generate.start).toBeVisible();
  await expect(images.heading('3 images')).toBeVisible();
});

test('generates a hero in the Hero image sheet and uses it (L2-365)', async ({ api, collection }) => {
  const { generate } = collection;
  await collection.openAt();
  await collection.replaceHero();
  await expect(collection.generateHero).toBeVisible();
  await collection.checkAccessibility();
  await collection.generateHero.click();
  await expect(collection.generateSheet).toBeVisible();
  await expect(collection.use).toBeHidden();
  await expect(generate.prompt).toHaveValue(
    /^Wide panoramic photograph for a collection of family outings called “.+”: families outdoors together, open sky on the left for the title, bright natural light$/,
  );
  await expect(generate.field).toContainText('21:9');
  await expect(generate.field).toContainText('Drafted from the collection.');
  await expect(generate.note).toContainText('Nano Banana Pro (Gemini 3 Pro Image)');
  await expect(generate.note).toContainText('on the collection’s page');

  await collection.backToLibrary.click();
  await expect(collection.sheet).toBeVisible();
  await collection.generateHero.click();
  await generate.generate();
  await expect(generate.options).toHaveCount(2);
  expect(api.generations[0].kind).toBe('hero');
  await collection.checkAccessibility();
  await generate.pick(2);
  await generate.use('Use as hero').click();

  await expect(collection.sheet).toBeVisible();
  await expect(collection.images).toHaveCount(4);
  await expect(collection.images.first()).toContainText('Generated');
  await expect(collection.chosen).toHaveAccessibleName(/A wide beach at low tide/);
  await collection.useImage();
  await expect(collection.sheet).toBeHidden();
  await expect(collection.alt).toHaveValue('A wide beach at low tide');
  await expect(collection.focusOn('Middle')).toHaveAttribute('aria-pressed', 'true');
  await expect(collection.bar).toBeVisible();
});

test('marks a generated hero in the library (L2-365 criterion 5)', async ({ api, collection }) => {
  Object.assign(api.collections.library[1], { generated: true });
  await collection.openAt();
  await collection.replaceHero();
  await expect(collection.images.nth(1)).toContainText('Generated');
  await expect(collection.images.nth(0)).not.toContainText('Generated');
});
