// Acceptance Test
// Traces to: L2-398, L2-399, L2-400
// Description: Staff see every tag with how much it is used on "Manage tags", and rename, recolour, merge and delete a tag on every item at once.
import { expect, test } from '../fixtures/admin';
import { appearances } from '../fixtures/reflow';

const row = (id: string, name: string) => ({
  id,
  slug: name.toLowerCase().replaceAll(' ', '-'),
  name,
  cuisine: 'Italian',
  area: 'Centretown',
  priceRange: 2,
  address: '1 Main St',
  status: 'published',
  updatedAt: '2026-12-18T09:00:00Z',
});

test.beforeEach(({ api }) => {
  api.session.collections = true;
  api.restaurants = [row('1', 'Pasta Corner'), row('2', 'Bangkok Table')];
  api.tags = {
    'event/seashore': ['Date Night', 'Hidden gem'],
    'event/lanterns': ['Rainy day', 'Hidden gem'],
    'restaurant/1': ['Date Night', '18+', 'Expensive'],
    'restaurant/2': ['18+', 'New and exciting'],
    'film/5': ['Date Night', '18+'],
  };
  api.tagStyles = {
    'date night': { colour: 'rose', meaning: 'Good for parents on a night off.' },
    'rainy day': { colour: 'sky', meaning: 'Indoors, or mostly covered.' },
    'new and exciting': { colour: 'sun', meaning: '' },
  };
  api.tagAdded = {
    'rainy day': { by: 'Ellie Marsh', at: '2026-06-12T10:00:00Z' },
    'hidden gem': { by: 'Tom Okafor', at: '2026-05-09T10:00:00Z' },
  };
});

test('lists every tag with its colour, meaning, counts and who first added it (L2-398)', async ({
  manageTags,
}) => {
  await manageTags.view({ width: 1280, height: 900 }, appearances[0]);
  await manageTags.open();
  await expect(manageTags.tab('Find by tag')).toHaveAttribute('aria-selected', 'true');
  await manageTags.choose('Manage tags');
  await expect(manageTags.tab('Manage tags')).toHaveAttribute('aria-selected', 'true');
  expect(manageTags.address()).toContain('tab=manage');

  // Most used first, then by name.
  await expect(manageTags.names).toHaveText([
    '18+',
    'Date Night',
    'Hidden gem',
    'Expensive',
    'New and exciting',
    'Rainy day',
  ]);
  await expect(manageTags.headings).toHaveText([
    'Tag',
    'Events',
    'Restaurants',
    'Films',
    'Made by',
  ]);
  await expect(manageTags.chip('Date Night')).toHaveClass(/\btag--rose\b/);
  await expect(manageTags.rowMeaning('Date Night')).toHaveText('Good for parents on a night off.');
  await expect(manageTags.rowMeaning('18+')).toHaveText('No description');
  await expect(manageTags.counts('Date Night')).toHaveText([/^1/, /^1/, /^1/]);
  await expect(manageTags.counts('Hidden gem')).toHaveText([/^2/, /^0/, /^0/]);
  await expect(manageTags.counts('Hidden gem').nth(1)).toHaveClass(/tagrow__count--none/);
  await expect(manageTags.madeBy('Rainy day')).toHaveText('Ellie Marsh · 12 Jun');
  await expect(manageTags.action('18+', 'Rename or edit')).toBeVisible();
  await expect(manageTags.action('18+', 'Merge')).toBeVisible();
  await expect(manageTags.action('18+', 'Delete')).toBeVisible();

  // The address opens the same tab, and a tag's chip finds what carries it.
  await manageTags.reload();
  await expect(manageTags.tab('Manage tags')).toHaveAttribute('aria-selected', 'true');
  await manageTags.openFind('Hidden gem');
  await expect(manageTags.tab('Find by tag')).toHaveAttribute('aria-selected', 'true');
  await expect(manageTags.results).toHaveCount(2);
  expect(manageTags.address()).toContain('tags=Hidden gem');
});

test('finds a tag by its name or meaning and sorts the list (L2-398)', async ({ manageTags }) => {
  await manageTags.open('?tab=manage');
  await manageTags.findTag('NIGHT');
  await expect(manageTags.names).toHaveText(['Date Night']);
  await manageTags.findTag('indoors');
  await expect(manageTags.names).toHaveText(['Rainy day']);
  await manageTags.findTag('zebra');
  await expect(manageTags.rows).toHaveCount(0);
  await expect(manageTags.none).toHaveText('No tag matches “zebra”.');
  await manageTags.findTag('');

  await manageTags.sortBy('A–Z');
  await expect(manageTags.names).toHaveText([
    '18+',
    'Date Night',
    'Expensive',
    'Hidden gem',
    'New and exciting',
    'Rainy day',
  ]);
  await manageTags.sortBy('Newest');
  await expect(manageTags.names.first()).toHaveText('Rainy day');
  await expect(manageTags.names.nth(1)).toHaveText('Hidden gem');
});

test('renames a tag everywhere and gives it a colour and a meaning (L2-399, L2-400)', async ({
  api,
  manageTags,
}) => {
  await manageTags.open('?tab=manage');
  await manageTags.start('Expensive', 'Rename or edit');
  await expect(manageTags.dialog).toContainText('Edit “Expensive”');
  await expect(manageTags.name).toHaveValue('Expensive');
  await expect(manageTags.name).toBeFocused();
  await expect(manageTags.dialog).toContainText('9/60');
  await expect(manageTags.dialog).toContainText('Up to 60 characters. Matching ignores capitals.');
  await expect(manageTags.dialog).toContainText('Renames it on 1 item');
  await expect(manageTags.swatch('Sand')).toBeChecked();

  // A name that breaks a rule says why and can't be saved.
  await manageTags.rename('Pricey, fancy');
  await expect(manageTags.problemSaid).toHaveText('A tag can’t contain a comma or a line break.');
  await expect(manageTags.dialogButton('Save')).toBeDisabled();

  await manageTags.rename('Pricey');
  await manageTags.pick('Ink');
  await expect(manageTags.preview()).toHaveClass(/\btag--ink\b/);
  await expect(manageTags.preview()).toHaveText('Pricey');
  await manageTags.describe('Costs more than most.');
  await manageTags.answer('Save');
  await expect(manageTags.dialog).toBeHidden();
  await expect(manageTags.toastText).toContainText(
    'Saved “Pricey”. Every tagged item shows the new name.',
  );
  expect(api.tagChanges).toEqual([
    { change: 'rename', body: { from: 'Expensive', to: 'Pricey' } },
    { change: 'styles', body: { tag: 'Pricey', colour: 'ink', meaning: 'Costs more than most.' } },
  ]);
  expect(api.tags['restaurant/1']).toEqual(['Date Night', '18+', 'Pricey']);
  await expect(manageTags.chip('Pricey')).toHaveClass(/\btag--ink\b/);
  await expect(manageTags.rowMeaning('Pricey')).toHaveText('Costs more than most.');

  // Only the colour changes: nothing is renamed.
  api.tagChanges = [];
  await manageTags.start('18+', 'Rename or edit');
  await manageTags.pick('Leaf');
  await manageTags.answer('Save');
  await expect(manageTags.toastText).toContainText('Saved “18+”.');
  expect(api.tagChanges).toEqual([
    { change: 'styles', body: { tag: '18+', colour: 'leaf', meaning: '' } },
  ]);
});

test('a new name already in use merges the two (L2-399)', async ({ api, manageTags }) => {
  await manageTags.open('?tab=manage');
  await manageTags.start('Hidden gem', 'Rename or edit');
  await manageTags.rename('new and exciting');
  await expect(manageTags.dialog).toContainText(
    '“new and exciting” is already a tag. Saving merges the two.',
  );
  await manageTags.answer('Save');
  await expect(manageTags.toastText).toContainText('Merged “Hidden gem” into “New and exciting”.');
  expect(api.tagChanges.map((one) => one.change)).toEqual(['rename']);
  await expect(manageTags.names).not.toContainText(['Hidden gem']);
});

test('merges one tag into another (L2-399)', async ({ api, manageTags }) => {
  await manageTags.open('?tab=manage');
  await manageTags.start('Hidden gem', 'Merge');
  await expect(manageTags.dialog).toContainText('Merge tags');
  await manageTags.mergeInto('Rainy day');
  await expect(manageTags.dialog).toContainText(
    'The 2 items tagged “Hidden gem” will be tagged “Rainy day” instead, and “Hidden gem” goes away.',
  );
  await manageTags.answer('Merge');
  await expect(manageTags.toastText).toContainText('Merged “Hidden gem” into “Rainy day”.');
  expect(api.tagChanges).toEqual([
    { change: 'rename', body: { from: 'Hidden gem', to: 'Rainy day' } },
  ]);
  expect(api.tags['event/seashore']).toEqual(['Date Night', 'Rainy day']);
  await expect(manageTags.counts('Rainy day')).toHaveText([/^2/, /^0/, /^0/]);
});

test('deletes a tag from every item after asking (L2-399)', async ({ api, manageTags }) => {
  await manageTags.open('?tab=manage');
  await manageTags.start('18+', 'Delete');
  await expect(manageTags.dialog).toContainText('Delete “18+”?');
  await expect(manageTags.dialog).toContainText(
    'It comes off 0 events, 2 restaurants and 1 film. A query that uses it finds nothing for that part.',
  );
  await manageTags.answer('Keep it');
  await expect(manageTags.dialog).toBeHidden();
  expect(api.tagChanges).toEqual([]);

  await manageTags.start('18+', 'Delete');
  await manageTags.answer('Delete tag');
  await expect(manageTags.toastText).toContainText('Deleted “18+”.');
  expect(api.tagChanges).toEqual([{ change: 'delete', body: { tag: '18+' } }]);
  await expect(manageTags.names).toHaveCount(5);
  expect(api.tags['film/5']).toEqual(['Date Night']);
});

test('a failed change keeps the dialog open, and a tag gone meanwhile reloads the list (L2-399)', async ({
  api,
  manageTags,
}) => {
  await manageTags.open('?tab=manage');
  api.tagChangeFail = true;
  await manageTags.start('Expensive', 'Delete');
  await manageTags.answer('Delete tag');
  await expect(manageTags.problemSaid).toHaveText('Couldn’t save the change. Try again.');
  await expect(manageTags.dialog).toBeVisible();
  await manageTags.answer('Keep it');

  // Someone else took the tag off its last item.
  await manageTags.start('Expensive', 'Rename or edit');
  api.tags['restaurant/1'] = ['Date Night', '18+'];
  await manageTags.rename('Pricey');
  await manageTags.answer('Save');
  await expect(manageTags.problemSaid).toHaveText('Nobody uses “Expensive” any more.');
  await manageTags.answer('Cancel');
  await expect(manageTags.names).not.toContainText(['Expensive']);
});

test('shows loading, a failed load and nothing tagged (L2-398)', async ({ api, manageTags }) => {
  let release = () => {};
  api.tagItemsHeld = new Promise<void>((done) => (release = done));
  api.tagItemsFail = true;
  await manageTags.open('?tab=manage');
  await expect(manageTags.loading).toBeAttached();
  release();
  await expect(manageTags.empty).toHaveText('Couldn’t load tags.');
  api.tagItemsFail = false;
  api.tagItemsHeld = null;
  api.tags = {};
  await manageTags.act('Try again');
  await expect(manageTags.empty).toHaveText('Nothing is tagged yet.');
});

for (const [name, size] of [
  ['390 px', { width: 390, height: 844 }],
  ['768 px', { width: 768, height: 1024 }],
  ['1280 px', { width: 1280, height: 900 }],
] as const)
  for (const appearance of [appearances[0], appearances[2]])
    test(`Manage tags fits at ${name} in the ${appearance.name} theme (L2-398)`, async ({
      manageTags,
    }) => {
      await manageTags.view(size, appearance);
      await manageTags.open('?tab=manage');
      await expect(manageTags.rows).toHaveCount(6);
      await manageTags.fits();
      await manageTags.action('Rainy day', 'Delete').scrollIntoViewIfNeeded();
      await expect(manageTags.action('Rainy day', 'Delete')).toBeInViewport();
      await manageTags.start('Date Night', 'Rename or edit');
      await expect(manageTags.name).toBeFocused();
      await manageTags.fits();
    });
