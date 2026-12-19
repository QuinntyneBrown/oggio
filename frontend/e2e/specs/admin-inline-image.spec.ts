// Acceptance Test
// Traces to: L2-410
// Description: An editor generates an event's image from its row in the Events list or from the Swipe card, previews it, and saves or discards it without opening the event.
import { expect, test } from '../fixtures/admin-films';
import { appearances } from '../fixtures/reflow';

const drafted =
  'Natural photograph of families at “Lantern parade”, at Hove Park, children in the foreground, soft daylight, documentary style';
const preview = '/api/admin/photos/g1';

test.beforeEach(({ api }) => {
  Object.assign(api.data, {
    today: '2026-06-13',
    activities: [],
    facts: Object.fromEntries(
      api.data.events.map(({ id }) => [id, { activity: [], startTime: '10:00', price: 0 }]),
    ),
  });
  api.session.imageGeneration = true;
});

test('offers no button where image generation is not set up', async ({ api, inline }) => {
  api.session.imageGeneration = false;
  await inline.open('/events');
  await expect(inline.events).toHaveCount(5);
  await expect(inline.controls).toHaveCount(0);
  await inline.show('Swipe');
  await expect(inline.cardTitle).toBeVisible();
  await expect(inline.controls).toHaveCount(0);
});

test('each row names its button for its event, outside the link that opens it', async ({
  inline,
}) => {
  await inline.open('/events');
  await expect(inline.onRow('Lantern parade').make).toHaveText('Generate image for Lantern parade');
  await expect(inline.onRow('Lantern parade').make).toHaveAccessibleName(
    'Generate image for Lantern parade',
  );
  await expect(inline.onRow('Seashore safari').make).toHaveAccessibleName(
    'Regenerate image for Seashore safari',
  );
  await expect(inline.controls).toHaveCount(5);
  await expect(inline.controlsInLinks).toHaveCount(0);
});

test('generates one picture for a row, previews it and saves it as the cover', async ({
  api,
  inline,
}) => {
  const lanterns = api.data.events[2];
  await inline.open('/events');
  const row = inline.onRow('Lantern parade');
  const other = inline.onRow('Seashore safari');
  await expect(inline.events).toHaveCount(5);
  const list = inline.countListReads();
  const release = await api.hold('generated-images');
  try {
    await row.generate();
    // That row alone is working. Its button says so and its picture is veiled.
    await expect(row.make).toHaveText('Generating… for Lantern parade');
    await expect(row.make).toBeDisabled();
    await expect(row.place).toHaveClass(/veiled/);
    await expect(row.status).toHaveText('Generating…');
    await expect(other.make).toBeEnabled();
    await expect(other.place).not.toHaveClass(/veiled/);
  } finally {
    release();
  }
  await expect(row.shown).toHaveAttribute('src', preview);
  // One picture, from the prompt the Images page drafts. No prompt was shown.
  expect(api.generations).toEqual([{ kind: 'event', prompt: drafted, count: 1 }]);
  await expect(row.status).toHaveText('Preview. Not saved yet.');
  await expect(row.save).toBeFocused();
  await expect(row.save).toHaveAccessibleName('Save image for Lantern parade');
  await expect(row.drop).toHaveAccessibleName('Discard the preview for Lantern parade');
  await expect(row.place).not.toHaveClass(/veiled/);
  expect(lanterns.images).toEqual([]);

  await row.keep();
  await expect(row.status).toHaveText('Image saved');
  await expect(row.make).toHaveAccessibleName('Regenerate image for Lantern parade');
  await expect(row.make).toBeFocused();
  await expect(row.shown).toHaveAttribute('src', preview);
  expect(lanterns.coverId).toBe('g1');
  expect(lanterns.images).toMatchObject([
    { id: 'g1', alt: 'Families carrying paper lanterns at dusk', origin: 'generated' },
  ]);
  // The list was not read again.
  expect(list.reads).toBe(0);
  // "Image saved" leaves after a moment.
  await expect(row.status).toHaveText('');

  // The picture shows on the card, and behind the card before it.
  await inline.show('Swipe');
  await expect(inline.behindPictures.first()).toHaveAttribute('src', preview);
  await inline.act('Skip Seashore safari');
  await inline.act('Skip Family print workshop');
  await expect(inline.onCard.shown).toHaveAttribute('src', preview);
});

test('a cover with no sentence of its own is described by the event’s title, and earlier images stay', async ({
  api,
  inline,
}) => {
  const [first] = api.data.events;
  api.generated = [{ id: 'g2', src: '/api/admin/photos/g2', alt: '' }];
  await inline.open('/events');
  const row = inline.onRow('Seashore safari');
  await row.generate();
  await row.keep();
  await expect(row.status).toHaveText('Image saved');
  expect(first.coverId).toBe('g2');
  expect(first.images.map((image) => image.id)).toEqual(['s1', 's2', 's3', 'g2']);
  expect(first.images[3].alt).toBe('Illustration for Seashore safari');
});

test('Discard brings the earlier cover back and stores nothing', async ({ api, inline }) => {
  const [first] = api.data.events;
  await inline.open('/events');
  const row = inline.onRow('Seashore safari');
  await row.generate();
  await expect(row.shown).toHaveAttribute('src', preview);
  await row.discard();
  await expect(row.shown).toHaveAttribute('src', '/api/admin/photos/s1');
  await expect(row.make).toHaveAccessibleName('Regenerate image for Seashore safari');
  await expect(row.make).toBeFocused();
  await expect(row.save).toHaveCount(0);
  expect(first.coverId).toBe('s1');
  expect(first.images).toHaveLength(3);
});

test('says why a picture could not be made, and keeps the earlier one', async ({ api, inline }) => {
  await inline.open('/events');
  const row = inline.onRow('Seashore safari');
  for (const [status, detail, message] of [
    [422, '', 'Nano Banana wouldn’t make this one. Open the event to write your own prompt.'],
    [
      429,
      'You can generate 3 times a minute. Try again in 20 seconds.',
      'You can generate 3 times a minute. Try again in 20 seconds.',
    ],
    [503, 'Image generation isn’t set up.', 'Couldn’t generate an image. Try again.'],
  ] as const) {
    await api.failNext('generated-images', status, detail);
    await row.generate();
    await expect(row.alert).toHaveText(message);
    await expect(row.shown).toHaveAttribute('src', '/api/admin/photos/s1');
    await expect(row.make).toHaveAccessibleName('Regenerate image for Seashore safari');
    await expect(row.make).toBeEnabled();
  }
  // Another press clears the alert and works.
  await row.generate();
  await expect(row.alert).toHaveCount(0);
  await expect(row.shown).toHaveAttribute('src', preview);
});

test('a failed save keeps the preview, and an expired one drops it', async ({ api, inline }) => {
  const lanterns = api.data.events[2];
  await inline.open('/events');
  const row = inline.onRow('Lantern parade');
  await row.generate();
  await api.failNext('events/lanterns/images/generated', 500);
  await row.keep();
  await expect(row.alert).toHaveText('Image wasn’t saved. Try again.');
  await expect(row.shown).toHaveAttribute('src', preview);
  expect(lanterns.images).toEqual([]);

  await api.failNext(
    'events/lanterns/images/generated',
    409,
    'These options have expired. Generate again.',
  );
  await row.keep();
  await expect(row.alert).toHaveText('This preview has expired. Generate again.');
  await expect(row.shown).toHaveCount(0);
  await expect(row.make).toHaveAccessibleName('Generate image for Lantern parade');
  expect(lanterns.images).toEqual([]);

  await row.generate();
  await row.keep();
  await expect(row.status).toHaveText('Image saved');
  expect(lanterns.coverId).toBe('g1');
});

test('rows work on their own, and each request is counted', async ({ api, inline }) => {
  await inline.open('/events');
  const [one, two] = [inline.onRow('Lantern parade'), inline.onRow('Seashore safari')];
  const release = await api.hold('generated-images');
  try {
    await one.generate();
    await expect(one.make).toBeDisabled();
  } finally {
    await two.generate();
    release();
  }
  await expect(one.status).toHaveText('Preview. Not saved yet.');
  await expect(two.status).toHaveText('Preview. Not saved yet.');
  expect(api.generations).toHaveLength(2);
  await one.discard();
  await expect(two.save).toBeVisible();
  await expect(one.save).toHaveCount(0);
});

test('a preview on a row survives scrolling away, and leaves with the view', async ({
  api,
  inline,
}) => {
  api.data.events = Array.from({ length: 300 }, (_, i) => ({
    ...api.data.events[2],
    id: String(i + 1),
    title: 'Event ' + (i + 1),
  }));
  await inline.open('/events');
  const row = inline.onRow('Event 1');
  await row.generate();
  await expect(row.shown).toHaveAttribute('src', preview);
  // A row that holds the focus stays in the page, so the focus leaves it first.
  await inline.leaveFocus();
  await inline.scrollToEnd();
  await expect(inline.row('Event 1')).toHaveCount(0);
  await inline.scrollToStart();
  await expect(row.shown).toHaveAttribute('src', preview);
  await expect(row.save).toBeVisible();

  // Switching the view drops it, without a warning.
  await inline.show('Swipe');
  await expect(inline.onCard.make).toHaveAccessibleName('Generate image for Event 1');
  await expect(inline.onCard.shown).toHaveCount(0);
  await inline.show('List');
  await expect(row.save).toHaveCount(0);
  await expect(row.shown).toHaveCount(0);
});

test('generates and saves from the Swipe card without swiping it', async ({ api, inline }) => {
  const lanterns = api.data.events[2];
  await inline.open('/events?view=swipe&show=needs-images');
  await inline.act('Skip Seashore safari');
  await expect(inline.cardTitle).toHaveText('Lantern parade');
  const card = inline.onCard;
  await expect(card.make).toHaveAccessibleName('Generate image for Lantern parade');
  const release = await api.hold('generated-images');
  try {
    await card.generate();
    await expect(card.make).toBeDisabled();
    await expect(card.place).toHaveClass(/veiled/);
  } finally {
    release();
  }
  await expect(card.shown).toHaveAttribute('src', preview);
  await expect(card.status).toHaveText('Not saved');
  await expect(card.save).toBeFocused();

  // The swipe keys and a drag from the control leave the card where it is.
  for (const key of ['>', '<', 'u', 'ArrowRight']) await inline.keyOn(card.save, key);
  const drag = await inline.drag(200, card.save);
  await drag.release();
  await expect(inline.cardTitle).toHaveText('Lantern parade');
  await expect(inline.progress).toHaveText('2 of 3');
  await expect(card.status).toHaveText('Not saved');

  await card.keep();
  await expect(card.status).toHaveText('Image saved');
  await expect(card.make).toHaveAccessibleName('Regenerate image for Lantern parade');
  await expect(card.make).toBeFocused();
  await expect(card.shown).toHaveAttribute('src', preview);
  expect(lanterns.coverId).toBe('g1');
  // The deck keeps its place, though the event no longer needs images.
  await expect(inline.cardTitle).toHaveText('Lantern parade');
  await expect(inline.progress).toHaveText('2 of 3');
});

test('a preview is dropped when its card is swiped away, and so is a picture still being made', async ({
  api,
  inline,
}) => {
  const [first] = api.data.events;
  await inline.open('/events?view=swipe');
  const card = inline.onCard;
  await card.generate();
  await expect(card.status).toHaveText('Not saved');
  await inline.act('Skip Seashore safari');
  await expect(inline.cardTitle).toHaveText('Family print workshop');
  await inline.undo();
  await expect(inline.cardTitle).toHaveText('Seashore safari');
  await expect(card.shown).toHaveAttribute('src', '/api/admin/photos/s1');
  await expect(card.save).toHaveCount(0);

  const release = await api.hold('generated-images');
  try {
    await card.generate();
    await expect(card.make).toBeDisabled();
    await inline.act('Skip Seashore safari');
    await expect(inline.cardTitle).toHaveText('Family print workshop');
  } finally {
    release();
  }
  await inline.undo();
  await expect(inline.cardTitle).toHaveText('Seashore safari');
  await expect(card.make).toHaveAccessibleName('Regenerate image for Seashore safari');
  await expect(card.make).toBeEnabled();
  await expect(card.save).toHaveCount(0);
  await expect(card.shown).toHaveAttribute('src', '/api/admin/photos/s1');
  expect(first.images).toHaveLength(3);
});

for (const [name, size] of [
  ['390 px', { width: 390, height: 844 }],
  ['1280 px', { width: 1280, height: 900 }],
] as const)
  for (const appearance of [appearances[0], appearances[2]])
    test(`the control fits a row and the card at ${name} in the ${appearance.name} theme (L2-410)`, async ({
      inline,
    }) => {
      await inline.view(size, appearance);
      await inline.open('/events');
      const row = inline.onRow('Lantern parade');
      const idle = await inline.rowHeight('Lantern parade');
      await row.generate();
      await expect(row.status).toHaveText('Preview. Not saved yet.');
      await inline.fits();
      // The row grows by no more than the control's own lines: none beside the tags, two under them.
      expect((await inline.rowHeight('Lantern parade')) - idle).toBeLessThanOrEqual(
        size.width < 576 ? 76 : 0,
      );
      for (const control of [row.save, row.drop])
        expect((await inline.box(control)).height).toBeGreaterThanOrEqual(44);
      await inline.checkAccessibility();
      await row.discard();
      await expect.poll(() => inline.rowHeight('Lantern parade')).toBe(idle);

      await inline.show('Swipe');
      const card = inline.onCard;
      expect((await inline.box(card.make)).height).toBeGreaterThanOrEqual(44);
      await card.generate();
      await expect(card.status).toHaveText('Not saved');
      for (const control of [card.save, card.drop])
        expect((await inline.box(control)).height).toBeGreaterThanOrEqual(44);
      await inline.fits();
      await inline.checkAccessibility();
    });
