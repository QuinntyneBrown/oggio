// Acceptance Test
// Traces to: L2-400
// Description: Oggio Admin shows each tag in the colour chosen for it, with what it means as its title, on list rows, in the Tags field and in the Tags filter.
import { expect, test } from '../fixtures/admin-films';

test.beforeEach(({ api }) => {
  api.restaurants = [
    {
      id: '1',
      slug: 'pasta-corner',
      name: 'Pasta Corner',
      cuisine: 'Italian',
      area: 'Centretown',
      priceRange: 2,
      address: '1 Main St',
      status: 'published',
      updatedAt: '2026-12-18T09:00:00Z',
    },
  ];
  // A film keeps Rainy day in use after the restaurant drops it, so it stays a suggestion.
  api.tags = { 'restaurant/1': ['Date Night', 'Rainy day', 'Expensive'], 'film/5': ['Rainy day'] };
  api.tagStyles = {
    'date night': { colour: 'rose', meaning: 'Good for parents on a night off.' },
    'rainy day': { colour: 'sky', meaning: '' },
  };
});

test('a list row and the Tags filter show each tag in its colour (L2-400)', async ({
  tagFilter,
}) => {
  await tagFilter.open('/restaurants');
  const row = tagFilter.restaurants.first();
  await expect(tagFilter.chip(row, 'Date Night')).toHaveClass(/\btag--rose\b/);
  await expect(tagFilter.chip(row, 'Date Night')).toHaveAttribute(
    'title',
    'Good for parents on a night off.',
  );
  await expect(tagFilter.chip(row, 'Rainy day')).toHaveClass(/\btag--sky\b/);
  // A tag with no colour chosen is Sand, the plain chip, and has no title.
  await expect(tagFilter.chip(row, 'Expensive')).not.toHaveClass(/\btag--/);
  await expect(tagFilter.chip(row, 'Expensive')).not.toHaveAttribute('title');

  await expect(tagFilter.tags.chip('Date Night')).toHaveClass(/\btag--rose\b/);
  await tagFilter.tags.need('Date Night');
  // A searched-for tag keeps its ring over its colour, and a left-out one its line-through.
  await expect(tagFilter.chip(row, 'Date Night')).toHaveClass(/\btag--marked\b/);
  await expect(tagFilter.chip(row, 'Date Night')).toHaveCSS('box-shadow', /inset/);
  await expect(tagFilter.tags.chosenChip('Date Night')).toHaveClass(/\btag--rose\b/);
  await tagFilter.tags.leaveOut('Rainy day');
  await expect(tagFilter.tags.chosenChip('Rainy day')).toHaveClass(/\btag--not\b/);
  await expect(tagFilter.tags.chosenChip('Rainy day')).toHaveCSS(
    'text-decoration-line',
    'line-through',
  );
});

test('the Tags field and its suggestions show each tag in its colour (L2-400)', async ({
  tagField,
}) => {
  await tagField.open('/restaurants/1');
  const { tags } = tagField;
  await expect(tags.chip('Date Night')).toHaveClass(/\btag--rose\b/);
  await expect(tags.chip('Date Night')).toHaveAttribute(
    'title',
    'Good for parents on a night off.',
  );
  await expect(tags.chip('Expensive')).not.toHaveClass(/\btag--/);
  await tags.remove('Rainy day');
  await tags.type('rain');
  await expect(tags.option('Rainy day')).toHaveClass(/\btag--sky\b/);
});
