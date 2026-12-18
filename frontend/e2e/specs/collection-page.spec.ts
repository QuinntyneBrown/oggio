// Acceptance Test
// Traces to: L2-332, L2-333, L2-334, L2-343
// Description: Anyone opens a collection's page: its hero, introduction, sections, footer, states and share sheet.
import type { Locator, Page } from '@playwright/test';
import { expect, test as app } from '../fixtures/app';
import { canoe, collection, collectionSlug, sections } from '../fixtures/collection';
import { bareEvent, photo } from '../fixtures/event';
import { appearances, setView } from '../fixtures/reflow';
import { expectFullTargets } from '../fixtures/targets';
import { CollectionPage } from '../pages/collection';
import { EventPage } from '../pages/event';

const test = app.extend<{ collections: CollectionPage }>({
  collections: async ({ api, page }, use) => {
    void api;
    await use(new CollectionPage(page));
  },
});
const address = 'https://oggio.ca/c/' + collectionSlug;
const box = async (part: Locator) => (await part.boundingBox())!;

test.describe('a visitor', () => {
  test('sees the places to eat the team added, after the events (L2-383)', async ({
    collections,
    page,
  }) => {
    await collections.serve();
    await page.route('**/api/collections/' + collectionSlug + '/restaurants', (route) =>
      route.fulfill({
        json: {
          restaurants: [
            {
              slug: 'pasta-corner',
              name: 'Pasta Corner',
              cuisine: 'Italian',
              priceRange: 2,
              openNow: true,
            },
          ],
        },
      }),
    );
    await collections.visit();
    const eat = page.getByRole('region', { name: 'Places to eat' });
    await expect(eat).toContainText('Pasta Corner');
    await expect(eat).toContainText('Open now · Italian · $$');
    await expect(eat.getByRole('link')).toHaveAttribute('href', '/r/pasta-corner');
  });

  test('sees the hero, the introduction and the sections in the team’s order (L2-332)', async ({
    collections,
    page,
  }) => {
    await collections.serve();
    await collections.visit();
    await expect(collections.title).toHaveText('Summer by the Water');
    await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
    await expect(page).toHaveTitle('Summer by the Water · Oggio');
    // Criterion 2: the visitor's header, and no app tabs.
    await expect(collections.header.getByRole('link', { name: 'Oggio' })).toHaveAttribute(
      'href',
      '/',
    );
    await expect(collections.getPicks).toHaveAttribute('href', '/');
    await expect(collections.today).toHaveCount(0);
    await expect(collections.nav.root).toHaveCount(0);
    // Criterion 3: the hero.
    await expect(collections.count).toHaveText('Collection · 8 events');
    await expect(collections.tagline).toHaveText(collection.tagline);
    await expect(collections.picture).toHaveAttribute('alt', collection.hero.alt);
    await expect(collections.picture).toHaveAttribute(
      'srcset',
      `${photo}?w=640 640w, ${photo}?w=1280 1280w, ${photo}?w=2400 2400w`,
    );
    await expect(collections.picture).toHaveCSS('object-position', '50% 100%');
    await expect(collections.intro.getByRole('paragraph')).toHaveText(collection.intro);
    // Nothing offers updates while there is no signup box to lead to (criterion 4).
    await expect(page.getByText('Get updates')).toHaveCount(0);
    // Criterion 5: the team's order.
    expect(await page.getByRole('heading', { level: 2 }).allTextContents()).toEqual([
      'Paddle a canoe: first try',
      'Everything in this collection',
      'Before you go',
    ]);
    // Criterion 6: the featured event.
    await expect(collections.pick).toContainText('Our pick');
    await expect(collections.pick).toContainText(sections.featured.why);
    await expect(collections.pick.getByRole('listitem')).toHaveText([
      'Sat 18 Jul · 3:30 PM',
      'Mooney’s Bay Beach',
    ]);
    await expect(
      collections.pick.getByRole('link', { name: /^See the event ?: Paddle a canoe: first try$/ }),
    ).toHaveAttribute('href', '/e/' + canoe.slug);
    // Criteria 5, 7 and 9: cards, their words and their links.
    await expect(collections.carousel).toContainText('8 events');
    await expect(collections.cards).toHaveCount(8);
    const [first, second, third] = [0, 1, 2].map((n) => collections.cards.nth(n));
    await expect(first.locator('.when')).toHaveText('Sat 18 Jul · 3:30 PM');
    await expect(first.locator('.where')).toHaveText('Mooney’s Bay Beach · $10 · Ages 6+');
    await expect(second.locator('.where')).toHaveText('Brewer Park · $12.50 · Ages 4–10');
    await expect(third.locator('.where')).toHaveText('Brewer Park · Check price · All ages');
    await expect(
      first.getByRole('link', {
        name: 'Paddle a canoe: first try, Saturday 18 July, 3:30 PM, Mooney’s Bay Beach, $10, Ages 6+',
      }),
    ).toHaveAttribute('href', '/e/' + canoe.slug);
    const listing = first.getByRole('link', {
      name: 'Paddle a canoe: first try on the organiser’s site (opens in a new tab)',
    });
    await expect(listing).toHaveAttribute('href', canoe.url);
    await expect(listing).toHaveAttribute('rel', 'noopener noreferrer');
    await expect(second.getByRole('link')).toHaveCount(1);
    // The team's words are text, never markup (L2-341 criterion 3).
    await expect(collections.advice.getByRole('paragraph')).toHaveText(sections.text.paragraphs);
    // Criterion 8: the footer.
    await expect(collections.foot).toContainText('oggio.ca/c/' + collectionSlug);
    await expect(collections.foot).toContainText('Chosen by the Oggio team. Updated 10 July.');
    await expect(
      collections.foot.getByRole('link', { name: 'See all collections' }),
    ).toHaveAttribute('href', '/collections');
  });

  test('opens an event in the same tab and comes back', async ({ collections, page }) => {
    const event = new EventPage(page);
    await event.serve({ ...bareEvent, ...canoe, photos: [] }, canoe.id);
    await event.serveSimilar([], canoe.id);
    await collections.serve();
    await collections.visit();
    await collections.cards.first().getByRole('link').first().click();
    await expect(page).toHaveURL('/e/' + canoe.slug);
    await page.goBack();
    await expect(collections.title).toHaveText('Summer by the Water');
  });

  test('is moved to the current address from an old one, with its query kept (L2-333 criterion 3)', async ({
    collections,
    page,
  }) => {
    await collections.serve(collection, 'water-days');
    await collections.serve();
    await page.goto('/c/water-days?from=email');
    await expect(page).toHaveURL('/c/' + collectionSlug + '?from=email');
    await expect(collections.title).toHaveText('Summer by the Water');
  });

  test('shares the page with the event’s share sheet (L2-334)', async ({ collections, page }) => {
    await page.context().grantPermissions(['clipboard-read', 'clipboard-write']);
    await collections.serve();
    await collections.visit();
    await collections.share.click();
    const { sheet } = collections;
    await expect(sheet.locator('img')).toHaveAttribute('src', photo + '?share');
    await expect(sheet.locator('.share-sheet__preview p')).toHaveText([
      'oggio.ca',
      'Summer by the Water',
      collection.tagline + ' · 8 events',
    ]);
    await expect(sheet.getByLabel('Link')).toHaveValue('oggio.ca/c/' + collectionSlug);
    const words = `Summer by the Water — ${collection.tagline}\n${address}`;
    await expect(sheet.getByRole('link', { name: 'WhatsApp' })).toHaveAttribute(
      'href',
      'https://wa.me/?text=' + encodeURIComponent(words),
    );
    await expect(sheet.getByRole('link', { name: 'Email' })).toHaveAttribute(
      'href',
      `mailto:?subject=Summer%20by%20the%20Water&body=${encodeURIComponent(words)}`,
    );
    await sheet.getByRole('button', { name: 'Copy' }).click();
    await expect(sheet).toBeHidden();
    await expect(collections.message).toContainText('Link copied');
    expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(address);
  });
});

test.describe('the layout', () => {
  for (const { width, ratio, title, gap, card } of [
    { width: 390, ratio: 4 / 3, title: '32px', gap: 48, card: 240 },
    { width: 768, ratio: 16 / 9, title: '48px', gap: 64, card: 260 },
    { width: 1024, ratio: 21 / 8, title: '48px', gap: 64, card: 260 },
    { width: 1440, ratio: 21 / 8, title: '56px', gap: 64, card: 260 },
  ]) {
    test(`follows the design at ${width} px (L2-332, L2-343)`, async ({ collections, page }) => {
      await page.setViewportSize({ width, height: 900 });
      await collections.serve();
      await collections.visit();
      await expect(collections.title).toHaveCSS('font-size', title);
      // The band lies across the bottom of the picture, from edge to edge.
      const [picture, band] = await Promise.all([box(collections.picture), box(collections.band)]);
      expect(picture.x).toBe(0);
      expect(picture.width).toBe(width);
      expect(picture.width / picture.height).toBeCloseTo(ratio, 1);
      expect(band.width).toBe(width);
      expect(band.y).toBeGreaterThan(picture.y + picture.height / 3);
      expect(band.y + band.height).toBeCloseTo(picture.y + picture.height, 0);
      // One left edge runs down the page.
      const heading = await box(collections.title);
      const words = await box(collections.intro.getByRole('paragraph').first());
      const share = await box(collections.share);
      const pick = await box(collections.pick);
      const row = await box(collections.carousel.getByRole('heading'));
      const cards = await box(collections.cards.first());
      for (const part of [words, pick, row, cards]) expect(part.x).toBeCloseTo(heading.x, 0);
      // Share sits under the words on a phone and at the far edge beside them from SM.
      if (width < 576) expect(share.y).toBeGreaterThan(words.y + words.height);
      else {
        expect(share.y).toBeLessThan(words.y + words.height);
        expect(share.x + share.width).toBeCloseTo(width - heading.x, 0);
      }
      // The team's pick: picture over words, then seven columns beside five from MD.
      const art = await box(collections.pick.locator('.art'));
      const why = await box(collections.pick.getByRole('heading'));
      if (width < 768) expect(why.y).toBeGreaterThan(art.y + art.height);
      else {
        expect(why.x).toBeGreaterThan(art.x + art.width);
        expect(art.width / pick.width).toBeCloseTo(0.57, 1);
      }
      const carousel = await box(collections.carousel);
      expect(carousel.y - (pick.y + pick.height)).toBeCloseTo(gap, 0);
      expect(cards.width).toBe(card);
      expect(await collections.sidewaysScroll()).toBe(0);
    });
  }

  for (const appearance of appearances) {
    for (const size of [
      { width: 320, height: 640 },
      { width: 1280, height: 800 },
    ]) {
      test(`passes axe with long words at ${size.width} px in ${appearance.name} (L2-343)`, async ({
        collections,
        page,
      }) => {
        await setView(page, size, appearance);
        await collections.serve({
          ...collection,
          name: 'Everything wonderful to do beside, on and under the water now',
          tagline:
            'Beaches, splash pads, pools, rivers and paddling all around Ottawa and the Gatineau hills nearby',
        });
        await collections.visit();
        await expect(collections.cards).toHaveCount(8);
        expect(await collections.sidewaysScroll()).toBe(0);
        // A long name makes the picture taller. It never spills out of the band.
        const [hero, band, title] = await Promise.all([
          box(collections.hero),
          box(collections.band),
          box(collections.title),
        ]);
        expect(band.y).toBeGreaterThanOrEqual(hero.y - 1);
        expect(title.y).toBeGreaterThan(band.y);
        expect(await worstContrast(page)).toBeGreaterThanOrEqual(4.5);
        expect(await collections.accessibilityIssues()).toEqual([]);
        await collections.share.click();
        await expect(collections.sheet).toBeVisible();
        expect(await collections.accessibilityIssues()).toEqual([]);
      });
    }
  }

  test('has full press targets and buttons that scroll the row (L2-343)', async ({
    collections,
    page,
  }) => {
    await page.setViewportSize({ width: 1024, height: 900 });
    await collections.serve();
    await collections.visit();
    await expect(collections.cards).toHaveCount(8);
    await expectFullTargets(collections, 'Collection', ['Share', 'Get your picks']);
    const back = collections.carousel.getByRole('button', {
      name: 'Scroll Everything in this collection back',
    });
    const on = collections.carousel.getByRole('button', {
      name: 'Scroll Everything in this collection forward',
    });
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await collections.carousel.locator('ul').evaluate((list) => list.scrollTo({ left: 0 }));
    await expect(back).toBeDisabled();
    await on.click();
    await expect(back).toBeEnabled();
    await expect
      .poll(() => collections.carousel.locator('ul').evaluate((list) => list.scrollLeft))
      .toBeGreaterThan(500);
  });
});

/** The band's text against the lightest and the darkest picture that could lie behind it. */
function worstContrast(page: Page) {
  return page.evaluate(() => {
    const brush = new OffscreenCanvas(1, 1).getContext('2d', { willReadFrequently: true })!;
    const paint = (...colours: string[]) => {
      for (const colour of colours) {
        brush.fillStyle = colour;
        brush.fillRect(0, 0, 1, 1);
      }
      const [r, g, b] = [...brush.getImageData(0, 0, 1, 1).data].map((value) => {
        const part = value / 255;
        return part <= 0.04045 ? part / 12.92 : ((part + 0.055) / 1.055) ** 2.4;
      });
      return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    };
    const band = document.querySelector('og-collection-hero .band')!;
    const shade = getComputedStyle(band).backgroundColor;
    return Math.min(
      ...['#fff', '#000'].flatMap((behind) =>
        [...band.children].map((words) => {
          const ground = paint(behind, shade);
          const text = paint(behind, shade, getComputedStyle(words).color);
          return (Math.max(ground, text) + 0.05) / (Math.min(ground, text) + 0.05);
        }),
      ),
    );
  });
}

test.describe('a household that finished setup', () => {
  test.use({ complete: true });

  test('gets Today to go back, and the same page (L2-332 criterion 2)', async ({
    collections,
    page,
  }) => {
    await collections.serve();
    await collections.visit();
    await expect(collections.today).toHaveAttribute('href', '/today');
    await expect(collections.getPicks).toHaveCount(0);
    await expect(collections.nav.root).toHaveCount(0);
    await expect(collections.title).toHaveText('Summer by the Water');
    await expect(collections.cards).toHaveCount(8);
    await collections.today.click();
    await expect(page).toHaveURL('/today');
  });
});

test.describe('a collection with nothing to draw', () => {
  test.use({ mocked: false });
  async function household(page: Page, finished: boolean) {
    await page.clock.setFixedTime(new Date('2026-07-11T12:00:00Z'));
    await page.route('**/api/household', (route) =>
      finished
        ? route.fulfill({ json: { next: null, returnToHousehold: false, steps: [] } })
        : route.fulfill({ status: 401 }),
    );
  }

  for (const finished of [false, true])
    test(`is not available to a ${finished ? 'household' : 'visitor'} (L2-333 criteria 1 and 2)`, async ({
      collections,
      page,
    }) => {
      await household(page, finished);
      await collections.serve(404);
      await collections.visit();
      await expect(collections.title).toHaveText('This collection isn’t available');
      await expect(page).toHaveTitle('This collection isn’t available · Oggio');
      await expect(collections.main).toContainText(
        'It may not be published yet, or it’s been retired. Have a look at what’s on near you instead.',
      );
      await expect(collections.link('See what’s on')).toHaveCount(finished ? 0 : 1);
      if (finished)
        await expect(collections.link('Back to today')).toHaveAttribute('href', '/today');
      else await expect(collections.link('See what’s on')).toHaveAttribute('href', '/explore');
      expect(await collections.accessibilityIssues()).toEqual([]);
    });

  test('shows placeholders, then offers to try again when it fails (L2-333 criterion 4)', async ({
    collections,
    page,
  }) => {
    await household(page, false);
    let calls = 0;
    let release = () => {};
    await page.route('**/api/collections/' + collectionSlug, async (route) => {
      if (++calls > 1) return route.fulfill({ json: collection });
      await new Promise<void>((done) => (release = done));
      return route.abort();
    });
    await collections.visit();
    await expect(collections.status).toHaveText('Loading…');
    await expect(collections.main).toHaveAttribute('aria-busy', 'true');
    await expect(page.locator('og-collection-carousel')).toHaveCount(2);
    expect(await collections.accessibilityIssues()).toEqual([]);
    // Acceptance Test. Traces to: L2-085 criterion 1
    await page.setViewportSize({ width: 320, height: 780 });
    const enlarged = await page.addStyleTag({ content: ':root { font-size: 200% }' });
    await expect.poll(() => collections.sidewaysScroll()).toBe(0);
    await enlarged.evaluate((style) => (style as Element).remove());
    release();
    await expect(collections.title).toHaveText('Couldn’t load this collection');
    expect(await collections.accessibilityIssues()).toEqual([]);
    await collections.button('Try again').click();
    await expect(collections.title).toHaveText('Summer by the Water');
  });

  test('says nothing is coming up when every section is empty (L2-333 criterion 5)', async ({
    collections,
    page,
  }) => {
    await household(page, false);
    await collections.serve({ ...collection, count: 0, sections: [] });
    await collections.visit();
    await expect(collections.count).toHaveText('Collection · 0 events');
    await expect(collections.intro).toBeVisible();
    await expect(page.getByRole('heading', { level: 2 })).toHaveText(
      'Nothing’s coming up in Summer by the Water right now.',
    );
    await expect(collections.main).toContainText('New dates are added as they’re announced.');
    expect(await collections.accessibilityIssues()).toEqual([]);
  });
});
