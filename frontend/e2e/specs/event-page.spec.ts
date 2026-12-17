// Acceptance Test
// Traces to: L2-293, L2-294, L2-295, L2-296, L2-298, L2-302
// Description: Anyone opens an event's page: its facts, sections, actions, states and the member's view.
import type { Page } from '@playwright/test';
import { expect, test as app } from '../fixtures/app';
import { bareEvent, eventId, eventSlug, fullEvent, listing } from '../fixtures/event';
import { appearances, setView } from '../fixtures/reflow';
import { row } from '../fixtures/similar';
import { EventPage } from '../pages/event';

const test = app.extend<{ event: EventPage }>({
  event: async ({ api, page }, use) => {
    void api;
    await use(new EventPage(page));
  },
});
const maps = 'https://www.google.com/maps/dir/?api=1&destination=45.4513,-75.6767';

test.describe('a visitor', () => {
  test('sees what Oggio holds, in order, with the invitation (L2-294, L2-296)', async ({
    event,
    page,
  }) => {
    await page.setViewportSize({ width: 1280, height: 900 });
    await event.serve(fullEvent);
    await event.serveSimilar(row(3));
    await event.visit();
    await expect(event.title).toHaveText('Animal tales storytime');
    await expect(event.title).toBeFocused();
    await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
    await expect(page).toHaveTitle('Animal tales storytime · Oggio');
    // L2-296 criteria 1 and 2: the public header, no tabs, and the invitation.
    await expect(event.wordmark).toHaveAttribute('href', '/');
    await expect(event.signIn).toHaveAttribute('href', '/sign-in');
    await expect(event.getPicks).toHaveAttribute('href', '/');
    await expect(event.nav.root).toHaveCount(0);
    await expect(event.back).toHaveCount(0);
    const invite = event.panel('One good thing to do today, picked for your family.');
    await expect(invite).toContainText(
      'Tell us who’s coming and what you’ve got on. Each morning we pick from what’s on nearby.',
    );
    await expect(invite.getByRole('link', { name: 'Get your picks — free' })).toHaveAttribute(
      'href',
      '/',
    );
    // At a glance.
    await expect(event.title).toHaveCSS('font-size', '40px');
    await expect(event.section('About').getByRole('heading')).toHaveCSS('font-size', '24px');
    await expect(event.shared).toHaveCount(0);
    await expect(event.kicker).toHaveText('Stories · Rockcliffe Park');
    await expect(event.summary).toHaveText(fullEvent.details.summary);
    expect(await event.factRows()).toEqual([
      'When: Sat 18 July · 11:00 AM – 11:45 AM',
      'Where: Rockcliffe Park branch | 380 Springfield Road, Ottawa',
      'Ages: Ages 3–8, with a grown-up',
      'Price: Free | No registration. Just drop in.',
    ]);
    await expect(event.main.locator('.event-trust')).toContainText('Oggio score 88');
    await expect(event.main.locator('.event-trust')).toContainText('Favourite');
    await expect(event.main.locator('.event-trust')).toContainText('Checked this morning');
    // Photos: the cover, and thumbnails that choose it.
    await expect(event.cover).toHaveAttribute('alt', fullEvent.photos[0].alt);
    await expect(event.thumbs).toHaveCount(3);
    await expect(event.thumbs.first()).toHaveAttribute('aria-pressed', 'true');
    const second = page.getByRole('button', { name: 'Photo 2: ' + fullEvent.photos[1].alt });
    await second.press('Enter');
    await expect(second).toHaveAttribute('aria-pressed', 'true');
    await expect(event.thumbs.first()).toHaveAttribute('aria-pressed', 'false');
    await expect(event.cover).toHaveAttribute('alt', fullEvent.photos[1].alt);
    await expect(event.cover).toHaveAttribute('src', fullEvent.photos[1].src);
    // Detail sections under their own headings, then the panels and more like this.
    expect(await event.headings(2)).toEqual([
      'About',
      'Good to know',
      'Getting there',
      'Other dates',
      'One good thing to do today, picked for your family.',
      'The Oggio score',
      'Organiser',
      'You may also like',
    ]);
    await expect(event.section('About').getByRole('paragraph')).toHaveText(fullEvent.details.about);
    await expect(event.section('Good to know').getByRole('listitem')).toHaveText(
      fullEvent.details.goodToKnow,
    );
    await expect(event.section('Getting there').getByRole('listitem')).toHaveText([
      'By car: Free parking beside the branch.',
      'By transit: OC Transpo route 7 stops nearby.',
      'By bike: Bike racks at the front door.',
    ]);
    await expect(
      event
        .section('Getting there')
        .getByRole('link', { name: 'Open in Maps (opens in a new tab)' }),
    ).toHaveAttribute('href', maps);
    const dates = event.section('Other dates').getByRole('link');
    await expect(dates).toHaveText(['Sat 25 July · 11:00 AM', 'Sat 1 August · 11:00 AM']);
    await expect(dates.first()).toHaveAttribute('href', '/e/' + fullEvent.otherDates[0].slug);
    await expect(event.panel('The Oggio score')).toContainText('88');
    await expect(event.panel('The Oggio score')).toContainText('Family favourite');
    await expect(event.panel('The Oggio score')).toContainText(
      'From 31 reviews and listings: what families say, how well it’s made for children, value, and whether it runs as listed.',
    );
    await expect(event.panel('Organiser')).toContainText('Ottawa Public Library');
    const host = event
      .panel('Organiser')
      .getByRole('link', { name: 'biblioottawalibrary.ca (opens in a new tab)' });
    await expect(host).toHaveAttribute('href', listing);
    await expect(host).toHaveAttribute('rel', 'noopener noreferrer');
    await expect(event.cards).toHaveCount(3);
    await expect(event.main.locator('.event-foot')).toContainText('oggio.ca/e/' + eventSlug);
    await expect(event.main.locator('.event-foot')).toContainText(
      'Details from Ottawa Public Library. Check their site before you go.',
    );
  });

  test('sees only the title, When, Where, Price and actions of a bare event (L2-294 criterion 11)', async ({
    event,
  }) => {
    await event.serve(bareEvent);
    await event.visit();
    await expect(event.title).toHaveText('Animal tales storytime');
    expect(await event.factRows()).toEqual([
      'When: Sat 18 July · 11:00 AM – 11:45 AM',
      'Where: Rockcliffe Park branch',
      'Price: Check price',
    ]);
    await expect(event.gallery).toHaveCount(0);
    await expect(event.kicker).toHaveCount(0);
    await expect(event.summary).toHaveCount(0);
    await expect(event.main.locator('.event-trust')).toHaveCount(0);
    expect(await event.headings(2)).toEqual([
      'One good thing to do today, picked for your family.',
    ]);
    // With no listing there is no main action and no bottom bar; Share stays in the row.
    await expect(event.bar).toHaveCount(0);
    await expect(event.main.getByRole('link', { name: /organiser’s site/ })).toHaveCount(0);
    await expect(event.share).toBeVisible();
    await expect(event.calendar).toBeVisible();
    await expect(event.directions).toBeVisible();
    await expect(event.main.locator('.event-foot')).toHaveText('oggio.ca/e/' + eventSlug);
  });

  test('reads "end unlisted", a stored age range, a price and markup as plain text', async ({
    event,
  }) => {
    await event.serve({
      ...bareEvent,
      title: 'Build <b>and</b> paint',
      end: undefined as unknown as string,
      price: 6,
      url: listing,
      ages: { min: 4, max: 12 },
      category: 'Arts and crafts',
    });
    await event.visit();
    await expect(event.title).toHaveText('Build <b>and</b> paint');
    await expect(event.kicker).toHaveText('Arts and crafts');
    expect(await event.factRows()).toEqual([
      'When: Sat 18 July · 11:00 AM · end unlisted',
      'Where: Rockcliffe Park branch',
      'Ages: Ages 4–12',
      'Price: From $6',
    ]);
    await expect(event.action('Book on the organiser’s site')).toHaveAttribute('href', listing);
    // An organiser panel with the listing's host alone, and the footer without a name.
    await expect(event.panel('Organiser')).toContainText('biblioottawalibrary.ca');
  });

  test('corrects an old address to the current slug (L2-293 criterion 3)', async ({
    event,
    page,
  }) => {
    await event.serve(fullEvent);
    await event.visit('an-old-name-' + eventId);
    await expect(event.title).toHaveText('Animal tales storytime');
    await expect(page).toHaveURL('/e/' + eventSlug);
    await expect(page).toHaveTitle('Animal tales storytime · Oggio');
    await expect(event.title).toBeFocused();
  });

  test('has the main action in a bottom bar on a phone and under the facts from MD (L2-295)', async ({
    event,
    page,
  }) => {
    await event.serve(fullEvent);
    await event.visit();
    const main = event.action('See it on the organiser’s site');
    // Phone: a fixed bar with the round Share button and the main action.
    await expect(event.bar).toBeVisible();
    await expect(event.bar.getByRole('button')).toHaveAccessibleName('Share this event');
    await expect(main).toHaveCount(1);
    await expect(event.bar.getByRole('link')).toHaveAttribute('href', listing);
    await expect(main).toHaveAttribute('target', '_blank');
    await expect(main).toHaveAttribute('rel', 'noopener noreferrer');
    await expect(event.share).toHaveCount(0);
    await expect(event.calendar).toHaveText('Add to calendar');
    await expect(event.calendar).toHaveAttribute('href', `/api/events/${eventId}/calendar.ics`);
    await expect(event.calendar).toHaveAttribute('download', '');
    await expect(event.directions).toHaveAttribute('href', maps);
    await expect(event.directions).toHaveAttribute('target', '_blank');
    await expect(event.directions).toHaveAttribute('rel', 'noopener noreferrer');
    // The bar is fixed to the bottom, and the page's last content clears it.
    const view = page.viewportSize()!;
    const bar = (await event.bar.boundingBox())!;
    expect(Math.round(bar.y + bar.height)).toBe(view.height);
    await event.scrollToEnd();
    const foot = (await event.main.locator('.event-foot').boundingBox())!;
    expect(foot.y + foot.height).toBeLessThanOrEqual((await event.bar.boundingBox())!.y);
    // The bar never covers the control that has focus (L2-302 criterion 3).
    const controls = event.main
      .locator(':is(a[href], button:enabled):not(.action-bar *)')
      .filter({ visible: true });
    expect(await controls.count()).toBeGreaterThan(8);
    for (const control of await controls.all()) {
      await control.focus();
      const box = (await control.boundingBox())!;
      const top = (await event.bar.boundingBox())!.y;
      expect(
        box.y + box.height,
        'the bar covers ' + (await control.innerText()),
      ).toBeLessThanOrEqual(top + 0.5);
    }
    // MD and wider: no bar; the main action sits under the facts with one row below it.
    await page.setViewportSize({ width: 1024, height: 800 });
    await expect(event.bar).toHaveCount(0);
    await expect(main).toHaveCount(1);
    await expect(event.barShare).toHaveCount(0);
    const row = [event.share, event.calendar, event.directions];
    await expect(event.calendar).toHaveText('Calendar');
    const boxes = await Promise.all(row.map(async (control) => (await control.boundingBox())!));
    expect(new Set(boxes.map((box) => Math.round(box.y))).size).toBe(1);
    expect((await main.boundingBox())!.y).toBeLessThan(boxes[0].y);
    expect((await event.facts.boundingBox())!.y).toBeLessThan((await main.boundingBox())!.y);
  });

  for (const state of [
    {
      status: 'sold-out',
      banner: 'Sold out for this date. Next date with places: Sat 25 July · 11:00 AM.',
      off: 'Sold out',
      muted: false,
      struck: false,
    },
    {
      status: 'cancelled',
      banner: 'Cancelled by the organiser. It runs again Sat 25 July · 11:00 AM.',
      off: 'No longer running',
      muted: true,
      struck: true,
    },
    {
      status: 'past',
      banner: 'This one has finished. It runs again Sat 25 July · 11:00 AM.',
      off: 'No longer running',
      muted: true,
      struck: false,
    },
  ]) {
    test(`says an event is ${state.status} in words (L2-298)`, async ({ event }) => {
      await event.serve({ ...fullEvent, status: state.status });
      await event.visit();
      await expect(event.banner).toHaveText(state.banner);
      await expect(event.banner.locator('svg')).toHaveAttribute('aria-hidden', 'true');
      // Words replace the main action. They are not a link.
      await expect(event.main.getByRole('link', { name: /organiser’s site/ })).toHaveCount(0);
      await expect(event.bar.locator('.event-off')).toHaveText(state.off);
      await expect(event.bar.getByRole('link')).toHaveCount(0);
      await expect(event.page.locator('.photo-gallery--muted')).toHaveCount(state.muted ? 1 : 0);
      await expect(event.main.locator('.event-title--off')).toHaveCount(state.struck ? 1 : 0);
      if (state.status === 'past') {
        await expect(event.main.getByRole('button', { name: 'Add to calendar' })).toBeDisabled();
        await expect(event.calendar).toHaveCount(0);
      } else await expect(event.calendar).toBeVisible();
      expect(await event.accessibilityIssues()).toEqual([]);
    });
  }

  for (const [status, words] of [
    ['sold-out', 'Sold out for this date.'],
    ['cancelled', 'Cancelled by the organiser. No new date yet.'],
    ['past', 'This one has finished. No new date yet.'],
  ]) {
    test(`says "${words}" when no other date is listed (L2-298)`, async ({ event }) => {
      await event.serve({ ...fullEvent, otherDates: undefined, status });
      await event.visit();
      await expect(event.banner).toHaveText(words);
    });
  }

  for (const appearance of appearances) {
    for (const size of [
      { width: 320, height: 640 },
      { width: 1280, height: 800 },
    ]) {
      test(`passes axe and never scrolls sideways at ${size.width} px in ${appearance.name} (L2-302)`, async ({
        event,
        page,
      }) => {
        await setView(page, size, appearance);
        await event.serve({
          ...fullEvent,
          title:
            'Saturday drop-in: build, paint and tell stories with the Ottawa Children’s Festival team and friends from the neighbourhood',
          venue: 'St-Laurent branch, Ottawa Public Library, in the community room beside the arena',
        });
        await event.serveSimilar(row(3));
        await event.visit();
        await expect(event.title).toBeFocused();
        await expect(event.cards).toHaveCount(3);
        expect(await event.sidewaysScroll()).toBe(0);
        expect(await event.accessibilityIssues()).toEqual([]);
        // LG and wider: photos take seven of twelve columns and the facts five.
        if (size.width >= 992) {
          const photos = (await event.gallery.boundingBox())!;
          const facts = (await event.facts.boundingBox())!;
          expect(facts.x).toBeGreaterThan(photos.x + photos.width);
          expect(photos.width / facts.width).toBeGreaterThan(1.3);
          expect(photos.width / facts.width).toBeLessThan(1.5);
        } else {
          // One column in reading order: photos, facts, actions, detail, panels, more like this.
          const tops = await Promise.all(
            [
              event.gallery,
              event.facts,
              event.calendar,
              event.section('About'),
              event.side,
              event.similar,
            ].map(async (part) => (await part.boundingBox())!.y),
          );
          expect(tops).toEqual([...tops].sort((a, b) => a - b));
        }
        await event.button(size.width < 768 ? 'Share this event' : 'Share').click();
        await expect(event.sheet).toBeVisible();
        expect(await event.sidewaysScroll()).toBe(0);
        expect(await event.accessibilityIssues()).toEqual([]);
      });
    }
  }
});

test('a link from a share email says who sent it, above the photo (L2-296 criterion 6)', async ({
  event,
  page,
}) => {
  await event.serve(fullEvent);
  await event.serveSender('Maya');
  await page.goto(event.path + '?from=signed');
  await expect(event.shared).toContainText('Maya shared this with you');
  for (const width of [390, 1280]) {
    await page.setViewportSize({ width, height: 900 });
    const line = (await event.shared.boundingBox())!;
    const cover = (await event.cover.boundingBox())!;
    expect(line.x).toBe(cover.x);
    expect(line.y + line.height).toBeLessThan(cover.y);
  }
  expect(await event.accessibilityIssues()).toEqual([]);
});

test.describe('a household that finished setup', () => {
  test.use({ complete: true });
  const fit = { reason: 'Ada loves animals, a 6-minute drive away.', minutes: 6, mode: 'car' };

  test('sees the family shell, Back and why it fits (L2-296 criteria 3 and 4)', async ({
    event,
    page,
  }) => {
    await event.serve(fullEvent);
    await event.serveFit(fit);
    await event.serveSender('Maya');
    await page.goto(event.path + '?from=signed');
    await expect(event.title).toHaveText('Animal tales storytime');
    await expect(event.shared).toHaveCount(0);
    await expect(event.nav.tab('Today')).toHaveAttribute('aria-current', 'page');
    await expect(event.wordmark).toHaveCount(0);
    await expect(event.signIn).toHaveCount(0);
    await expect(event.side.getByText('Get your picks — free')).toHaveCount(0);
    const panel = event.panel('Why it fits your family');
    await expect(panel).toContainText(fit.reason);
    await expect(panel).toContainText('6 min drive from home');
    // Back is not the browser's blue.
    await expect(event.back).not.toHaveCSS('color', 'rgb(0, 0, 238)');
    // The bar sits above the tab bar.
    const bar = (await event.bar.boundingBox())!;
    expect(Math.round(bar.y + bar.height)).toBe(Math.round((await event.tabBar()).top));
    expect(await event.accessibilityIssues()).toEqual([]);
    // Opened directly, Back goes to Today.
    await event.back.click();
    await expect(page).toHaveURL('/today');
  });

  test('words a walk, and leaves the panel out when the event does not fit or the call fails', async ({
    event,
  }) => {
    await event.serve(fullEvent);
    await event.serveFit({ ...fit, minutes: 14, mode: 'walk' });
    await event.visit();
    await expect(event.panel('Why it fits your family')).toContainText('14 min walk from home');
    await event.page.unroute('**/api/events/' + eventId + '/fit');
    await event.serveFit(204);
    await event.visit();
    await expect(event.title).toHaveText('Animal tales storytime');
    await expect(event.panel('The Oggio score')).toBeVisible();
    await expect(event.panel('Why it fits your family')).toHaveCount(0);
    await expect(event.side.getByText('Get your picks — free')).toHaveCount(0);
  });
});

// These answers fail on purpose, which the browser logs. The tests route the API themselves.
test.describe('an event that cannot be shown', () => {
  test.use({ mocked: false });
  async function household(page: Page, finished: boolean) {
    await page.clock.setFixedTime(new Date('2026-07-11T12:00:00Z'));
    await page.route('**/api/household', (route) =>
      finished
        ? route.fulfill({ json: { next: null, returnToHousehold: false, steps: [] } })
        : route.fulfill({ status: 401 }),
    );
  }

  test('announces loading, then offers to try again when the facts fail (L2-294 criterion 12)', async ({
    event,
    page,
  }) => {
    await household(page, false);
    let calls = 0;
    let release = () => {};
    await page.route('**/api/events/' + eventId, async (route) => {
      if (++calls === 1) {
        await new Promise<void>((done) => (release = done));
        return route.abort();
      }
      return route.fulfill({ json: fullEvent });
    });
    await event.visit();
    await expect(event.status).toHaveText('Opening…');
    await expect(event.main.locator('[aria-busy=true]')).toBeVisible();
    release();
    await expect(event.title).toHaveText('We couldn’t open this event.');
    await expect(event.alert).toBeVisible();
    await event.button('Try again').click();
    await expect(event.title).toHaveText('Animal tales storytime');
  });

  test('is told when the event cannot be found (L2-298 criterion 4)', async ({ event, page }) => {
    await household(page, false);
    await page.route('**/api/events/' + eventId, (route) =>
      route.fulfill({ status: 404, body: '' }),
    );
    await event.visit();
    await expect(event.title).toHaveText('We can’t find that event');
    await expect(event.title).toBeFocused();
    await expect(event.main).toContainText(
      'The link may be mistyped, or the organiser took the event down. Events stay here for a month after they finish.',
    );
    await expect(event.link('See what’s on near you')).toHaveAttribute('href', '/explore');
    await expect(event.wordmark).toBeVisible();
    // An address with no ID asks the server nothing.
    await event.visit('not-an-event');
    await expect(event.title).toHaveText('We can’t find that event');
  });

  test('is offered the way back to today when the event cannot be found', async ({
    event,
    page,
  }) => {
    await household(page, true);
    await page.route('**/api/today**', (route) => route.fulfill({ status: 204 }));
    await page.route('**/api/events/' + eventId, (route) =>
      route.fulfill({ status: 404, body: '' }),
    );
    await event.visit();
    await expect(event.title).toHaveText('We can’t find that event');
    await expect(event.link('See what’s on near you')).toHaveCount(0);
    await expect(event.link('Back to today')).toHaveAttribute('href', '/today');
    await expect(event.nav.tab('Today')).toBeVisible();
  });
});
