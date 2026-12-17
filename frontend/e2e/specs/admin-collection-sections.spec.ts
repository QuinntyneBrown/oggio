// Acceptance Test
// Traces to: L2-329, L2-343
// Description: Build a collection's page from ordered sections: open, edit, add, move and remove, by mouse or keyboard.
import { expect, test } from '../fixtures/admin';
import { sampleCollections, sampleSections } from '../fixtures/admin-collections';
import { appearances } from '../fixtures/reflow';

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.collections.rows = sampleCollections();
});

test('lists the sections in order with their kind and summary (L2-329 criteria 1 and 2)', async ({
  collection,
}) => {
  await collection.openAt();
  await expect(collection.sections).toContainText(
    'In order, under the hero. Carousels can show this collection, another one, or a query.',
  );
  const opens = collection.block(/./);
  await expect(opens).toHaveText([
    /Featured event\s*Toddler soft play/,
    /Carousel\s*Everything in this collection · from this collection/,
    /Text\s*Before you go/,
    /Carousel\s*For little ones · from Été en famille/,
    /Email signup\s*New dates every week/,
  ]);
  await expect(collection.opened).toHaveText(/Toddler soft play/);
  await expect(collection.sectionControl('Move up: Toddler soft play')).toBeDisabled();
  await expect(collection.sectionControl('Move down: New dates every week')).toBeDisabled();
});

test('opens one section at a time from the keyboard (L2-343 criterion 3)', async ({
  collection,
}) => {
  await collection.openAt();
  await collection.toggle('Before you go');
  await expect(collection.opened).toHaveText(/Before you go/);
  await expect(collection.field('Heading')).toHaveValue('Before you go');
  await collection.toggle('Before you go');
  await expect(collection.opened).toHaveCount(0);
  await expect(collection.bar).toBeHidden();
});

test('edits a carousel and a text, and saves them in order (L2-329 criteria 4 and 6)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.toggle('Everything in this collection');
  await expect(collection.sources).toHaveText([
    'This collection’s events',
    'Collection: Été en famille',
  ]);
  await collection.fillField('Title', 'Gentle outings');
  await collection.show('Collection: Été en famille');
  await collection.fillField('Show up to', '8 events');
  await expect(collection.field('Show up to')).toHaveValue('8');
  await expect(collection.opened).toHaveText(/Gentle outings · from Été en famille/);
  await collection.toggle('Before you go');
  await collection.fillField('Text', 'Pack water.');
  await collection.submit();
  await expect(collection.bar).toBeHidden();
  const [featured, , text, ...rest] = sampleSections;
  expect(api.collections.saved[0].sections).toEqual([
    featured,
    {
      ...sampleSections[1],
      title: 'Gentle outings',
      source: '00000000-0000-4000-8000-000000000002',
      limit: 8,
    },
    { ...text, text: 'Pack water.' },
    ...rest,
  ]);
});

test('features an event found by its title (L2-329 criterion 7)', async ({ api, collection }) => {
  await collection.openAt();
  await collection.fillField('Event', 'story');
  await collection.choose('Storytime in the garden');
  await expect(collection.opened).toHaveText(/Storytime in the garden/);
  await expect(collection.field('Event')).toHaveValue('');
  await expect(collection.field('Event')).toBeFocused();
  await collection.fillField('Why we picked it', 'Quiet, and free.');
  await collection.submit();
  await expect(collection.bar).toBeHidden();
  expect(api.collections.saved[0].sections[0]).toEqual({
    ...sampleSections[0],
    eventId: 'e4',
    why: 'Quiet, and free.',
  });
  await expect(collection.opened).toHaveText(/Storytime in the garden/);
});

test('says when the featured event has ended (L2-329 criterion 7)', async ({ api, collection }) => {
  api.collections.ended.push('e0');
  await collection.openAt();
  await expect(collection.opened).toHaveText(/This event has ended/);
  await expect(collection.sections).toContainText('This event has ended. Choose another.');
  await collection.fillField('Event', 'rhyme');
  await collection.choose('Baby rhyme time');
  await expect(collection.sections).not.toContainText('This event has ended');
});

test('says a signup waits for email updates (L2-329 criterion 8)', async ({ collection }) => {
  const note = 'Email updates are off — turn them on in Email updates';
  await collection.openAt();
  await expect(collection.sections).not.toContainText(note);
  await collection.openAt('00000000-0000-4000-8000-000000000003');
  await expect(collection.blocks.last()).toContainText(note);
});

test('adds a section last and opens it, up to twelve (L2-329 criterion 3)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.startAdding();
  await expect(collection.kinds).toHaveText([
    'Carousel',
    'Text',
    'Featured event',
    /Email signup\s*This page already has one/,
  ]);
  await expect(collection.kinds.first()).toBeFocused();
  await expect(collection.kinds.last()).toBeDisabled();
  await collection.pickKind('Text');
  await expect(collection.blocks).toHaveCount(6);
  await expect(collection.opened).toHaveText(/Text/);
  await expect(collection.field('Heading')).toBeFocused();
  for (const kind of ['Carousel', 'Featured event', 'Text', 'Text', 'Text', 'Text'])
    await collection.addKind(kind);
  await expect(collection.blocks).toHaveCount(12);
  await expect(collection.addSection).toBeHidden();
  await expect(collection.sections).toContainText('A page can have 12 sections.');
  await collection.submit();
  await expect(collection.bar).toBeHidden();
  expect(api.collections.saved[0].sections.map((item) => item.kind).slice(5, 8)).toEqual([
    'text',
    'carousel',
    'featured',
  ]);
});

test('moves and removes with the keyboard, and keeps focus nearby (L2-343 criterion 4)', async ({
  collection,
}) => {
  await collection.openAt();
  await collection.pressSection('Move down: Toddler soft play');
  await expect(collection.block(/./).nth(1)).toHaveText(/Toddler soft play/);
  await expect(collection.opened).toHaveText(/Toddler soft play/);
  await expect(collection.sectionControl('Move down: Toddler soft play')).toBeFocused();
  await expect(collection.announced).toHaveText('Toddler soft play is now 2 of 5');
  await collection.pressSection('Move up: Toddler soft play');
  await expect(collection.sectionControl('Move down: Toddler soft play')).toBeFocused();
  await expect(collection.bar).toBeHidden();

  await collection.pressSection('Remove: Before you go');
  await expect(collection.sectionControl('Remove: For little ones')).toBeFocused();
  await expect(collection.announced).toHaveText('Before you go removed');
  await expect(collection.opened).toHaveText(/Toddler soft play/);
  for (const name of ['New dates every week', 'For little ones', 'Everything in this collection'])
    await collection.pressSection('Remove: ' + name);
  // A page keeps one section at least.
  await expect(collection.sectionControl('Remove: Toddler soft play')).toBeDisabled();
  await expect(collection.block('Toddler soft play')).toBeFocused();
  await collection.discard();
  await expect(collection.blocks).toHaveCount(5);
});

test('a refused save opens the section with the problem (L2-330 criterion 2)', async ({
  api,
  collection,
}) => {
  await collection.openAt();
  await collection.toggle('For little ones');
  await collection.fillField('Show up to', '31');
  await collection.toggle('Before you go');
  await collection.showTab(/Events/);
  await collection.submit();
  await expect(collection.field('Show up to')).toBeFocused();
  await expect(collection.alert).toHaveText('Show 1 to 30 events.');
  expect(api.collections.saved).toHaveLength(0);

  await collection.fillField('Show up to', '30');
  await expect(collection.alert).toHaveCount(0);
  const detail = 'This event can’t be shown. Choose another.';
  api.collections.refusals.push({ status: 400, json: { field: 'sections.0.eventId', detail } });
  await collection.submit();
  await expect(collection.field('Event')).toBeFocused();
  await expect(collection.alert).toHaveText(detail);
});

for (const width of [320, 768, 1280]) {
  for (const appearance of appearances) {
    test(`fits ${width}px in ${appearance.name} (L2-343 criteria 1, 7 and 8)`, async ({
      collection,
    }) => {
      await collection.view({ width, height: 840 }, appearance);
      await collection.openAt();
      for (const name of ['For little ones', 'Before you go', 'New dates every week']) {
        await collection.toggle(name);
        await collection.fit(width);
        await collection.checkAccessibility();
        expect(await collection.smallTargets()).toEqual([]);
      }
      await collection.toggle('Toddler soft play');
      await collection.fillField('Event', 'story');
      await expect(collection.sections).toContainText('Bilingual story time');
      await collection.startAdding();
      await collection.fit(width);
      await collection.checkAccessibility();
      expect(await collection.smallTargets()).toEqual([]);
    });
  }
}
