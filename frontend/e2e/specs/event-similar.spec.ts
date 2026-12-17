// Acceptance Test
// Traces to: L2-320, L2-321, L2-322, L2-324
// Description: An event page ends with events like it: swiped or scrolled, loading and failing on their own, and hidden by a household.
import { expect, test as app } from '../fixtures/app';
import { eventId, eventSlug, fullEvent, photo } from '../fixtures/event';
import { appearances, setView } from '../fixtures/reflow';
import { row, similar, suggestions } from '../fixtures/similar';
import { EventPage } from '../pages/event';

const test = app.extend<{ event: EventPage }>({
  event: async ({ api, page }, use) => {
    void api;
    const event = new EventPage(page);
    await event.serve(fullEvent);
    await use(event);
  },
});
const address = '**/api/events/' + eventId + '/recommendations';
const wide = { width: 1280, height: 900 };

test.describe('a visitor', () => {
  test('sees the events in the server’s order, each with its reason and facts (L2-320)', async ({
    event,
    page,
  }) => {
    await page.setViewportSize(wide);
    await page
      .context()
      .addCookies([{ name: 'oggio-test', value: '1', url: 'http://127.0.0.1:4782' }]);
    await event.serveSimilar([
      similar(3, { title: 'Last by name', price: 6, ages: { min: 4, max: 99 } }, 'Also at Hall'),
      similar(1, { title: 'Pyjama storytime', photo: undefined }),
      similar(2, {
        price: 12.5,
        ages: undefined,
        place: undefined,
        start: '2026-09-30T10:00:00-04:00',
      }),
      similar(4, { price: undefined, photo: '/images/not-there.jpg' }),
    ]);
    await page.route('**/images/not-there.jpg', (route) =>
      route.fulfill({ contentType: 'image/jpeg', body: '' }),
    );
    const asked = page.waitForRequest(address);
    await event.visit();
    expect(await (await asked).headerValue('cookie')).toBeNull();
    await expect(event.similar.getByRole('heading', { level: 2 })).toHaveText('You may also like');
    await expect(event.similar).toContainText('4 events like this one');
    await expect(event.similar).not.toContainText('picked for your family');
    await expect(event.similar.getByRole('listitem')).toHaveCount(4);
    // L2-324 criterion 2: one link a card, named in this order.
    const names = [
      'Last by name, Also at Hall, Sun 19 Jul, Ottawa, $6, ages 4+',
      'Pyjama storytime, More books & stories in Ottawa, Sun 19 Jul, Ottawa, Free, ages 2–6',
      'Story 2, More books & stories in Ottawa, Wed 30 Sept, $12.50',
      'Story 4, More books & stories in Ottawa, Sun 19 Jul, Ottawa, Check price, ages 2–6',
    ];
    for (const [i, name] of names.entries())
      await expect(event.cards.nth(i)).toHaveAccessibleName(name);
    await expect(event.cards.first()).toContainText('Sun 19 Jul · Ottawa');
    await expect(event.cards.first()).toContainText('$6 · ages 4+');
    // No photo, or one that fails, shows Oggio's own art.
    await expect(event.cards.first().locator('img')).toHaveAttribute('src', photo);
    await expect(event.cards.nth(1).locator('img')).toHaveCount(0);
    await expect(event.cards.nth(1).locator('og-landscape')).toBeVisible();
    await event.cards.nth(3).scrollIntoViewIfNeeded();
    await expect(event.cards.nth(3).locator('og-landscape')).toBeVisible();
    await expect(page.getByRole('button', { name: /Not interested/ })).toHaveCount(0);
    await expect(page.getByText('More like this nearby')).toHaveCount(0);
    // It sits under the detail and above the footer.
    const top = async (part: import('@playwright/test').Locator) => (await part.boundingBox())!.y;
    expect(await top(event.similar)).toBeGreaterThan(await top(event.section('Other dates')));
    expect(await top(event.main.locator('.event-foot'))).toBeGreaterThan(await top(event.similar));
  });

  test('opens another event with its own row, never the old one (L2-320, L2-321)', async ({
    event,
    page,
  }) => {
    await event.serveSimilar(row(5));
    await event.visit();
    const next = row(5)[1].event;
    let release = () => {};
    const held = new Promise<void>((done) => (release = done));
    await event.serve({ ...fullEvent, id: next.id, slug: next.slug, title: next.title }, next.id);
    await page.route('**/api/events/' + next.id + '/recommendations', async (route) => {
      await held;
      return route.fulfill({ json: suggestions([similar(7), similar(8), similar(9)], next.id) });
    });
    await event.cards.nth(1).click();
    await expect(page).toHaveURL('/e/' + next.slug);
    await expect(event.title).toHaveText(next.title);
    await expect(event.similar).toHaveAttribute('aria-busy', 'true');
    await expect(event.cards).toHaveCount(0);
    release();
    await expect(event.cards).toHaveCount(3);
    await expect(event.cards.first()).toContainText('Story 7');
  });

  test('scrolls by four fifths with buttons that stop at the ends (L2-320, L2-324)', async ({
    event,
    page,
  }) => {
    await page.setViewportSize(wide);
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await event.serveSimilar(row(15));
    await event.visit();
    const list = event.similar.getByRole('list');
    const at = () => list.evaluate((track) => track.scrollLeft);
    await expect(event.scrollBack).toBeDisabled();
    for (const button of [event.scrollBack, event.scrollOn]) {
      const box = (await button.boundingBox())!;
      expect(Math.min(box.width, box.height)).toBeGreaterThanOrEqual(44);
    }
    // The one drawing of an arrow is turned round for "back". Without a box it would not turn.
    const arrow = event.scrollBack.locator('og-icon');
    await expect(arrow).toHaveCSS('rotate', '180deg');
    await expect(arrow).not.toHaveCSS('display', 'contents');
    await event.scrollOn.click();
    const width = await list.evaluate((track) => track.clientWidth);
    // Four fifths, then to the start of the nearest card: 260 px and a 16 px gap.
    expect(Math.abs((await at()) - 0.8 * width)).toBeLessThanOrEqual(138);
    expect((await at()) % 276).toBeLessThanOrEqual(1);
    await expect(event.scrollBack).toBeEnabled();
    await list.evaluate((track) =>
      track.scrollTo({ left: track.scrollWidth, behavior: 'instant' }),
    );
    await expect(event.scrollOn).toBeDisabled();
    await expect(event.cards.last()).toBeInViewport({ ratio: 1 });
    // Three cards fit, so there is nothing to scroll.
    await event.serveSimilar(row(3));
    await event.visit();
    await expect(event.cards).toHaveCount(3);
    await expect(event.scrollOn).toHaveCount(0);
    await expect(event.scrollBack).toHaveCount(0);
    // A phone swipes instead.
    await event.serveSimilar(row(15));
    await page.setViewportSize({ width: 390, height: 844 });
    await event.visit();
    await expect(event.cards).toHaveCount(15);
    await expect(event.scrollOn).toBeHidden();
    expect((await event.cards.nth(1).boundingBox())!.x).toBeLessThan(390);
  });

  test('brings each card fully into view from the keyboard (L2-324)', async ({ event, page }) => {
    await page.setViewportSize(wide);
    await event.serveSimilar(row(8));
    await event.visit();
    await event.scrollOn.focus();
    for (let i = 0; i < 8; i++) {
      await page.keyboard.press('Tab');
      await expect(event.cards.nth(i)).toBeFocused();
      await expect(event.cards.nth(i)).toHaveCSS('outline-width', '2px');
      await expect(event.cards.nth(i)).toBeInViewport({ ratio: 1 });
    }
  });

  for (const count of [0, 2]) {
    test(`leaves the section out with ${count} suggestions (L2-321)`, async ({ event, page }) => {
      await event.serveSimilar(row(count));
      const answered = page.waitForResponse(address);
      await event.visit();
      await answered;
      await expect(event.main.locator('.event-foot')).toBeVisible();
      await expect(page.getByText('You may also like')).toHaveCount(0);
      await expect(event.main.locator('og-similar-events')).toBeHidden();
    });
  }

  test('keeps the page complete while suggestions load, fail and are asked for again (L2-321)', async ({
    event,
    page,
  }) => {
    let calls = 0;
    const holds: (() => void)[] = [];
    await page.route(address, async (route) => {
      const call = ++calls;
      await new Promise<void>((done) => holds.push(done));
      // A body that cannot be read fails without the browser logging an error.
      return route.fulfill(call === 1 ? { body: 'offline' } : { json: suggestions(row(4)) });
    });
    await event.visit();
    await expect(event.title).toHaveText(fullEvent.title);
    await expect(event.section('About')).toBeVisible();
    await expect(event.similar).toHaveAttribute('aria-busy', 'true');
    await expect(event.similar.locator('og-skeleton .skeleton--card')).toHaveCount(5);
    expect(await event.accessibilityIssues()).toEqual([]);
    holds[0]();
    const alert = event.similar.getByRole('alert');
    await expect(alert).toHaveText('We couldn’t load suggestions just now.');
    await expect(event.similar).not.toHaveAttribute('aria-busy', 'true');
    await expect(event.section('About')).toBeVisible();
    expect(await event.accessibilityIssues()).toEqual([]);
    await event.similar.getByRole('button', { name: 'Try again' }).press('Enter');
    await expect(event.similar).toHaveAttribute('aria-busy', 'true');
    await expect(alert).toHaveCount(0);
    expect(
      await event.similar.evaluate((section) => section.contains(document.activeElement)),
    ).toBe(true);
    holds[1]();
    await expect(event.cards).toHaveCount(4);
    expect(calls).toBe(2);
  });

  for (const appearance of appearances) {
    for (const size of [
      { width: 320, height: 640 },
      { width: 768, height: 900 },
      { width: 1440, height: 900 },
    ]) {
      test(`only the row scrolls sideways at ${size.width} px in ${appearance.name} (L2-324)`, async ({
        event,
        page,
      }) => {
        await setView(page, size, appearance);
        await event.serveSimilar([
          similar(
            1,
            {
              title:
                'Saturday drop-in: build, paint and tell stories with the whole neighbourhood team',
              place: 'Salaberry-de-Valleyfield–Saint-Timothée',
            },
            'Also at St-Laurent branch, Ottawa Public Library, in the community room',
          ),
          ...row(8).slice(1),
        ]);
        await event.visit();
        await expect(event.cards).toHaveCount(8);
        await event.similar.scrollIntoViewIfNeeded();
        expect(await event.sidewaysScroll()).toBe(0);
        const boxes = await Promise.all(
          [0, 1].map(async (i) => (await event.cards.nth(i).boundingBox())!),
        );
        expect(boxes.map((box) => Math.round(box.width))).toEqual(
          size.width < 576 ? [240, 240] : [260, 260],
        );
        // A long title does not push its neighbours out of line.
        expect(Math.round(boxes[0].height)).toBe(Math.round(boxes[1].height));
        expect(await event.accessibilityIssues()).toEqual([]);
      });
    }
  }
});

test.describe('a household that finished setup', () => {
  test.use({ complete: true });

  test('hides an event from its own row, which refills quietly, and Undo brings it back (L2-322)', async ({
    event,
    page,
  }) => {
    await page.setViewportSize(wide);
    // The answer can come before the browser draws the busy sheet. Focus must not depend on that frame.
    await page.addInitScript(() => {
      const send = window.fetch.bind(window);
      window.fetch = async (input, init) => {
        if (!String(input).endsWith('/not-interested')) return send(input, init);
        const answer = new XMLHttpRequest();
        answer.open('POST', String(input), false);
        new Headers(init?.headers).forEach((value, name) => answer.setRequestHeader(name, value));
        answer.send(init?.body as string);
        return new Response(answer.responseText, { status: answer.status });
      };
      // The timers that follow also run before the next frame.
      const later = window.setTimeout.bind(window);
      const { port1, port2 } = new MessageChannel();
      const due: (() => void)[] = [];
      port1.onmessage = () => due.shift()?.();
      window.setTimeout = ((run: () => void, wait?: number) => {
        if (wait) return later(run, wait);
        due.push(run);
        port2.postMessage(0);
        return 0;
      }) as typeof setTimeout;
    });
    let hidden: object[] = [];
    let hold = Promise.resolve();
    let calls = 0;
    const own = {
      mode: 'mix',
      level: {},
      only: [],
      priceMax: null,
      timesOfDay: [],
      setting: 'any',
      discovery: 'balanced',
      mutedOrganisers: [],
      travel: 30,
      activities: [],
    };
    await event.serveFit(204);
    await page.route(address, async (route) => {
      calls++;
      const answer = hidden.length ? [...row(5).slice(1), similar(6)] : row(5);
      await hold;
      return route.fulfill({ json: suggestions(answer) });
    });
    const first = row(1)[0].event;
    await page.route('**/api/personalisation/reasons/' + first.id, (route) =>
      route.fulfill({
        json: {
          title: first.title,
          venue: 'Hall',
          start: null,
          imagePath: null,
          choices: [{ id: 'once', label: 'Just not this one', effect: 'Hides this only' }],
        },
      }),
    );
    await page.route('**/api/personalisation/not-interested', (route) => {
      expect(route.request().postDataJSON()).toEqual({ eventId: first.id, reason: 'once' });
      // The household's record keeps the whole ID.
      hidden = [
        {
          id: first.id.padEnd(64, '0'),
          title: first.title,
          reason: 'once',
          detail: '',
          at: '2026-07-11T12:00:00Z',
        },
      ];
      return route.fulfill({
        json: {
          message: 'Hidden. We won’t suggest it again.',
          personalisation: { ...own, canUndo: true, hidden },
        },
      });
    });
    await page.route('**/api/personalisation/undo', (route) => {
      hidden = [];
      return route.fulfill({ json: { ...own, canUndo: false, hidden } });
    });
    await event.visit();
    await expect(event.similar).toContainText('5 events like this one, picked for your family');
    const hide = (n: number) =>
      event.similar.getByRole('button', { name: `Not interested: Story ${n}`, exact: true });
    await expect(event.similar.getByRole('button', { name: /^Not interested/ })).toHaveCount(5);
    const box = (await hide(1).boundingBox())!;
    expect(Math.min(box.width, box.height)).toBeGreaterThanOrEqual(44);
    expect(await event.accessibilityIssues()).toEqual([]);
    const circle = (await hide(1).locator('og-icon').boundingBox())!;
    expect([circle.width, circle.height]).toEqual([36, 36]);
    // The card and its button are separate stops, in that order.
    await event.cards.first().focus();
    await page.keyboard.press('Tab');
    await expect(hide(1)).toBeFocused();

    let release = () => {};
    hold = new Promise<void>((done) => (release = done));
    await page.keyboard.press('Enter');
    await page.getByRole('button', { name: 'Hide it' }).click();
    // The card has gone and the count follows before the next answer, with no placeholders.
    await expect(event.similar).toContainText('4 events like this one, picked for your family');
    await expect(hide(1)).toHaveCount(0);
    await expect(event.similar).not.toHaveAttribute('aria-busy', 'true');
    await expect(event.similar.locator('og-skeleton')).toHaveCount(0);
    await expect(event.similar.getByRole('heading', { level: 2 })).toBeFocused();
    release();
    await expect(hide(6)).toBeVisible();
    await expect(event.similar).toContainText('5 events');
    await page.getByRole('button', { name: 'Undo' }).click();
    await expect(hide(1)).toBeVisible();
    await expect(hide(6)).toHaveCount(0);
    expect(calls).toBe(3);
    await expect(page).toHaveURL('/e/' + eventSlug);
  });

  test('loses the section when a hide leaves two, and keeps the rest if the next answer fails (L2-322)', async ({
    event,
    page,
  }) => {
    await page.setViewportSize(wide);
    await event.serveFit(204);
    let count = 4;
    let calls = 0;
    await page.route(address, (route) =>
      route.fulfill(++calls === 1 ? { json: suggestions(row(count)) } : { body: 'offline' }),
    );
    const hidden: object[] = [];
    await page.route('**/api/personalisation/reasons/*', (route) =>
      route.fulfill({
        json: {
          title: 'Story',
          venue: 'Hall',
          start: null,
          imagePath: null,
          choices: [{ id: 'once', label: 'Just not this one', effect: 'Hides this only' }],
        },
      }),
    );
    await page.route('**/api/personalisation/not-interested', (route) => {
      hidden.push({ id: route.request().postDataJSON().eventId.padEnd(64, '0') });
      count--;
      return route.fulfill({
        json: { message: 'Hidden.', personalisation: { travel: 30, hidden } },
      });
    });
    await event.visit();
    const hide = async (n: number) => {
      await event.similar.getByRole('button', { name: 'Not interested: Story ' + n }).click();
      await page.getByRole('button', { name: 'Hide it' }).click();
    };
    await hide(1);
    await expect(event.cards).toHaveCount(3);
    await expect.poll(() => calls).toBe(2);
    await expect(event.similar.getByRole('alert')).toHaveCount(0);
    await expect(event.cards).toHaveCount(3);
    await hide(2);
    await expect(page.getByText('You may also like')).toHaveCount(0);
  });
});
