// Acceptance Test
// Traces to: L2-395, L2-396
// Description: Staff find events, restaurants and films by tag on one page: all or any of several tags, tags to leave out, a query in the picker language, and the Tags field on each result.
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
  // Tags sits in the navigation with Collections.
  api.session.collections = true;
  api.restaurants = [row('1', 'Pasta Corner'), row('2', 'Bangkok Table')];
  api.tags = {
    'event/seashore': ['Date Night', 'Hidden gem'],
    'event/lanterns': ['Rainy day'],
    'restaurant/1': ['Date Night', '18+', 'Expensive'],
    'restaurant/2': ['18+'],
    'film/5': ['Date Night', '18+'],
  };
});

test('lists everything tagged, from "Tags" in the navigation (L2-395)', async ({ tagsPage }) => {
  await tagsPage.view({ width: 1280, height: 900 }, appearances[0]);
  await tagsPage.open();
  await expect(tagsPage.navLink).toHaveAttribute('aria-current', 'page');
  await expect(tagsPage.title).toHaveText('Tags');
  await expect(tagsPage.facts).toHaveText(
    'Admin only · 5 tags across events, restaurants and films',
  );
  await expect(tagsPage.expression).toHaveText('No tags chosen. Showing everything tagged.');
  await expect(tagsPage.count).toHaveText('5 things');
  await expect(tagsPage.results).toHaveCount(5);
  // Each result says what it is, and its title opens it in Admin.
  const film = tagsPage.result('The Kite Makers');
  await expect(tagsPage.kindOf(film)).toHaveText('Film');
  await expect(tagsPage.kindOf(tagsPage.result('Pasta Corner'))).toHaveText('Restaurant');
  await expect(tagsPage.kindOf(tagsPage.result('Seashore safari'))).toHaveText('Event');
  await expect(tagsPage.titleLink('Seashore safari')).toHaveAttribute(
    'href',
    /\/events\/seashore\/details$/,
  );
  await expect(tagsPage.titleLink('Pasta Corner')).toHaveAttribute('href', /\/restaurants\/1$/);
  await expect(tagsPage.titleLink('The Kite Makers')).toHaveAttribute('href', /\/jobs\/films$/);
});

test('reaches Tags from More on a phone (L2-395)', async ({ tagsPage }) => {
  await tagsPage.view({ width: 390, height: 844 }, appearances[0]);
  await tagsPage.open('?tags=Rainy day');
  await tagsPage.openMore();
  await expect(tagsPage.moreLink).toHaveAttribute('aria-current', 'page');
  await tagsPage.followMore();
  await expect(tagsPage.title).toHaveText('Tags');
});

test('finds by all or any of several tags and leaves tags out (L2-395)', async ({ tagsPage }) => {
  await tagsPage.open();
  const { find } = tagsPage;
  // The most used tags are offered first.
  await expect(find.inUse.first()).toHaveText('18+3');
  await find.need('Date Night');
  await expect(tagsPage.count).toHaveText('3 things tagged with “Date Night”');
  await find.need('18+');
  await expect(find.way('All of them · AND')).toBeChecked();
  await expect(find.chosen).toHaveText(['Date Night', 'and18+']);
  await expect(tagsPage.count).toHaveText('2 things tagged with all of “Date Night” and “18+”');
  await expect(tagsPage.results).toHaveText([/Pasta Corner/, /The Kite Makers/]);
  await expect(tagsPage.expression).toHaveText('tag = "Date Night" AND tag = "18+"');
  // The tags that were searched for are marked on each result.
  await expect(tagsPage.marked(tagsPage.result('Pasta Corner'))).toHaveText(['Date Night', '18+']);
  await expect.poll(() => tagsPage.address()).toBe('?tags=Date Night,18+');

  await find.choose('Any of them · OR');
  await expect(tagsPage.count).toHaveText('4 things tagged with any of “Date Night” or “18+”');
  await expect(find.chosen).toHaveText(['Date Night', 'or18+']);
  await find.leaveOut('Expensive');
  await expect(tagsPage.results).toHaveCount(3);
  await expect(tagsPage.expression).toHaveText(
    '(tag = "Date Night" OR tag = "18+") AND NOT tag = "Expensive"',
  );
  await expect
    .poll(() => tagsPage.address())
    .toBe('?tags=Date Night,18+&notTags=Expensive&match=any');
  await tagsPage.reload();
  await expect(tagsPage.results).toHaveCount(3);
  await expect(find.way('Any of them · OR')).toBeChecked();
});

test('hides a kind and narrows by text (L2-395)', async ({ tagsPage }) => {
  await tagsPage.open();
  await expect(tagsPage.kind('Events')).toHaveText(/2$/);
  await expect(tagsPage.kind('Restaurants')).toHaveText(/2$/);
  await expect(tagsPage.kind('Films')).toHaveText(/1$/);
  await tagsPage.toggle('Restaurants');
  await expect(tagsPage.kind('Restaurants')).toHaveAttribute('aria-pressed', 'false');
  await expect(tagsPage.results).toHaveCount(3);
  await expect.poll(() => tagsPage.address()).toBe('?hide=restaurant');
  await tagsPage.searchFor('rainy');
  await expect(tagsPage.results).toHaveCount(1);
  await tagsPage.searchFor('KITE');
  await expect(tagsPage.results).toHaveText([/The Kite Makers/]);
  await tagsPage.reload();
  await expect(tagsPage.results).toHaveText([/The Kite Makers/]);
  await expect(tagsPage.search).toHaveValue('KITE');
});

test('says when nothing carries the tags, and offers any of them (L2-395)', async ({
  tagsPage,
}) => {
  await tagsPage.open('?tags=Rainy day,Expensive');
  await expect(tagsPage.empty).toHaveText('Nothing has all of those tags');
  await expect(tagsPage.count).toHaveText(
    '0 things tagged with all of “Rainy day” and “Expensive”',
  );
  await tagsPage.act('Match any of them instead');
  await expect(tagsPage.results).toHaveCount(2);
  await tagsPage.open('?tags=Nobody,Nothing&match=any');
  await expect(tagsPage.empty).toHaveText('Nothing has any of those tags');
});

test('edits the tags as a query in the picker language (L2-395, L2-396)', async ({ tagsPage }) => {
  await tagsPage.open('?tags=Date Night,18%2B');
  await tagsPage.act('Edit as query');
  await expect(tagsPage.query).toHaveValue('tag = "Date Night" AND tag = "18+"');
  await expect(tagsPage.results).toHaveCount(2);
  await tagsPage.ask('tag = "18+" AND NOT tag IN ("Expensive", "Date Night")');
  await expect(tagsPage.results).toHaveText([/Bangkok Table/]);
  await expect(tagsPage.count).toHaveText('1 thing');
  // The query is coloured by its parts, as in every picker.
  await expect(tagsPage.coloured('field')).toHaveText(['tag', 'tag']);
  await expect(tagsPage.coloured('keyword')).toHaveText(['AND', 'NOT']);
  await expect.poll(() => tagsPage.address()).toContain('query=tag = "18+" AND NOT tag IN');
  // A query that cannot be read shows the problem and its column.
  await tagsPage.ask('tag = "Date Night" AND tags');
  await expect(tagsPage.problem).toHaveText(/\(column 24\)$/);
  await expect(tagsPage.query).toHaveAttribute('aria-invalid', 'true');
  await expect(tagsPage.empty).toHaveText('Fix the query to see results');
  await tagsPage.act('Back to tags');
  await expect(tagsPage.find.chosen).toHaveText(['Date Night', 'and18+']);
  await expect(tagsPage.results).toHaveCount(2);
});

test('changes a result’s tags in place (L2-395)', async ({ api, tagsPage }) => {
  await tagsPage.open();
  await tagsPage.editTags('Bangkok Table');
  const { field } = tagsPage;
  await expect(field.box).toBeFocused();
  await expect(field.chips).toHaveText(['18+']);
  await field.type('Brand new');
  await field.key('Enter');
  await expect.poll(() => api.tags['restaurant/2']).toEqual(['18+', 'Brand new']);
  // The counts follow at once.
  await expect(tagsPage.facts).toHaveText(
    'Admin only · 6 tags across events, restaurants and films',
  );
  await tagsPage.act('Done');
  await expect(tagsPage.editButton('Bangkok Table')).toBeFocused();
  await expect(tagsPage.result('Bangkok Table')).toContainText('Brand new');
});

test('shows loading, a failed load and nothing tagged (L2-395)', async ({ api, tagsPage }) => {
  let release = () => {};
  api.tagItemsHeld = new Promise<void>((done) => (release = done));
  api.tagItemsFail = true;
  await tagsPage.open();
  await expect(tagsPage.loading).toBeAttached();
  release();
  await expect(tagsPage.empty).toHaveText('Couldn’t load tags.');
  api.tagItemsFail = false;
  api.tagItemsHeld = null;
  api.tags = {};
  await tagsPage.act('Try again');
  await expect(tagsPage.empty).toHaveText('Nothing is tagged yet.');
  await expect(tagsPage.main).toContainText(
    'Add a tag to an event, a restaurant or a film to find it here.',
  );
});

for (const [name, size] of [
  ['390 px', { width: 390, height: 844 }],
  ['768 px', { width: 768, height: 1024 }],
  ['1280 px', { width: 1280, height: 900 }],
] as const)
  for (const appearance of [appearances[0], appearances[2]])
    test(`the Tags page fits at ${name} in the ${appearance.name} theme (L2-395)`, async ({
      tagsPage,
    }) => {
      await tagsPage.view(size, appearance);
      await tagsPage.open('?tags=Date Night,18%2B&notTags=Expensive&match=any');
      await expect(tagsPage.results).toHaveCount(3);
      await tagsPage.fits();
      await tagsPage.editTags('Bangkok Table');
      await expect(tagsPage.field.box).toBeFocused();
      await tagsPage.fits();
    });
