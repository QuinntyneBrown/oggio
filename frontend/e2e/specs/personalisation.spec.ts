// Acceptance Test
// Traces to: L2-305, L2-306, L2-307, L2-309, L2-311, L2-312, L2-313, L2-314, L2-315, L2-316
// Description: Choose what Oggio suggests, save as you go, and hide an event from a carousel with a reason and Undo.
import AxeBuilder from '@axe-core/playwright';
import type { Page, Request } from '@playwright/test';
import type { NotInterestedReasons, Personalisation } from '@oggio/api';
import { measureTargets } from '../fixtures/targets';
import { signedIn } from '../fixtures/account';
import { freeToday } from '../fixtures/carousels';
import { day } from '../fixtures/day';
import { expect, test } from '../fixtures/app';
import { bareEvent } from '../fixtures/event';
/** The event page reads the public facts first (L2-293). Only a household then asks for its own view. */
const publicFacts = (page: import('@playwright/test').Page) =>
  page.route('**/api/events/0000000000000001', (route) =>
    route.fulfill({
      json: {
        ...bareEvent,
        id: '0000000000000001',
        slug: 'swim-pool-0000000000000001',
        title: 'Swim 1',
        venue: 'Pool',
      },
    }),
  );

test.use({ complete: true, viewport: { width: 1280, height: 900 } });

const activities: Personalisation['activities'] = [
  { id: 'films', label: 'Films' },
  { id: 'nature', label: 'Nature' },
  { id: 'animals', label: 'Animals' },
  { id: 'arts', label: 'Arts & crafts' },
  { id: 'books', label: 'Books & stories' },
  { id: 'museums', label: 'Museums' },
  { id: 'music', label: 'Music & dance' },
  { id: 'theatre', label: 'Theatre' },
  { id: 'sport', label: 'Sport' },
  { id: 'swimming', label: 'Swimming' },
  { id: 'festivals', label: 'Festivals' },
];

const fresh: Personalisation = {
  mode: 'mix',
  level: {},
  only: [],
  priceMax: null,
  timesOfDay: ['morning', 'afternoon', 'evening'],
  setting: 'any',
  discovery: 'balanced',
  mutedOrganisers: [],
  hidden: [],
  travel: 25,
  canUndo: false,
  activities,
};

/** The personalisation API in memory. Returns every saved body. */
async function serve(page: Page, start: Personalisation = fresh) {
  let view = structuredClone(start);
  await page.route('**/api/personalisation/preview', (route) =>
    route.fulfill({ json: { count: 0, suggestions: [], excluded: [] } }),
  );
  const saves: Record<string, unknown>[] = [];
  await page.route('**/api/personalisation', async (route) => {
    const req = route.request();
    if (req.method() === 'PUT') {
      const body = req.postDataJSON();
      saves.push(body);
      view = { ...view, ...body };
    } else if (req.method() === 'DELETE') view = { ...structuredClone(fresh), travel: view.travel };
    await route.fulfill({ json: view, headers: { 'cache-control': 'private, no-store' } });
  });
  await page.route('**/api/personalisation/hidden/*', (route) => {
    const id = decodeURIComponent(route.request().url().split('/').at(-1)!);
    view = { ...view, hidden: view.hidden.filter((h) => h.id !== id) };
    return route.fulfill({ json: view });
  });
  return saves;
}

test('saves each choice as it is made, with only the chosen activities', async ({ page, api }) => {
  void api;
  const saves = await serve(page);
  await page.goto('/personalisation');
  await expect(page.getByRole('heading', { level: 1, name: 'Personalisation' })).toBeVisible();
  for (const name of ['What you’re into', 'Your limits', 'Something new?', 'Not interested'])
    await expect(page.getByRole('heading', { level: 2, name })).toBeVisible();
  await expect(page.getByText('Today’s featured pick is the same for every family')).toBeVisible();

  const mode = page.getByRole('radiogroup', { name: 'How to use your activities' });
  await expect(mode.getByRole('radio', { name: /A mix/ })).toHaveAttribute('aria-checked', 'true');
  const films = page.getByRole('radiogroup', { name: 'Films: how much' });
  await films.getByRole('radio', { name: 'Never' }).click();
  await expect(page.getByRole('status')).toHaveText('Saved');
  expect(saves.at(-1)).toMatchObject({ level: { films: 'never' } });

  await mode.getByRole('radio', { name: /Only the activities/ }).click();
  await expect(page.getByRole('alert')).toHaveText(
    'Choose at least one activity, or only the featured pick will show.',
  );
  await page.getByRole('button', { name: /^Films/ }).click();
  await expect(page.getByRole('button', { name: /^Films/ })).toHaveAttribute(
    'aria-pressed',
    'true',
  );
  await expect(page.getByRole('alert')).toHaveCount(0);
  await expect.poll(() => saves.at(-1)).toMatchObject({ mode: 'only', only: ['films'] });

  await page.getByRole('button', { name: 'Up to $10' }).click();
  await page.getByRole('button', { name: 'Evening' }).click();
  await page.getByRole('button', { name: 'Indoors' }).click();
  await expect
    .poll(() => saves.at(-1))
    .toMatchObject({ priceMax: 10, timesOfDay: ['morning', 'afternoon'], setting: 'indoor' });

  const axe = await new AxeBuilder({ page }).analyze();
  expect(axe.violations).toEqual([]);
});

test('says when a save fails and tries again', async ({ page, api }) => {
  void api;
  await serve(page);
  await page.goto('/personalisation');
  await page.route('**/api/personalisation', (route) =>
    // A reply that cannot be read fails the save without a console error the fixture would refuse.
    route.request().method() === 'PUT'
      ? route.fulfill({ contentType: 'application/json', body: '{' })
      : route.fallback(),
  );
  await page
    .getByRole('radiogroup', { name: 'How adventurous' })
    .getByRole('radio', { name: /Surprise us/ })
    .click();
  await expect(page.getByRole('status')).toHaveText('Couldn’t save. Try again.');
  await page.unroute('**/api/personalisation');
  await serve(page);
  await page.getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByRole('status')).toHaveText('Saved');
});

test('lists hidden events, brings one back and starts again', async ({ page, api }) => {
  void api;
  await serve(page, {
    ...fresh,
    mutedOrganisers: ['Riverdale Farm'],
    hidden: [
      {
        id: 'a',
        title: 'Ukulele for beginners',
        reason: 'age',
        detail: 'Not the right ages',
        at: '2026-07-10T14:00:00Z',
      },
      {
        id: 'b',
        title: 'Bug hunt',
        reason: 'once',
        detail: 'Just not this one',
        at: '2026-07-09T14:00:00Z',
      },
    ],
  });
  await page.goto('/personalisation');
  await expect(page.getByRole('button', { name: 'Unmute Riverdale Farm' })).toBeVisible();
  await expect(page.getByText('Not the right ages · Jul 10')).toBeVisible();
  await page.getByRole('button', { name: /Bring back\W+Ukulele for beginners/ }).click();
  await expect(page.getByText('Ukulele for beginners')).toHaveCount(0);
  await expect(page.getByRole('button', { name: /Bring back\W+Bug hunt/ })).toBeFocused();

  await page.getByRole('button', { name: 'Start personalisation again' }).click();
  const dialog = page.getByRole('alertdialog', { name: 'Start personalisation again?' });
  await expect(dialog).toContainText('Your household and weekly plans stay as they are.');
  await dialog.getByRole('button', { name: 'Start again' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByText('Nothing hidden. Tap ⋯ on any event')).toBeVisible();
});

test('hides an event from a carousel with a reason, then Undo brings it back', async ({
  page,
  api,
}) => {
  void api;
  await serve(page);
  let events = freeToday.events;
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  await page.route('**/api/today/carousels/free-today', (route) =>
    route.fulfill({ json: { ...freeToday, events, count: events.length } }),
  );
  const reasons: NotInterestedReasons = {
    title: 'Outing p0',
    venue: 'Main Library',
    start: '2026-07-11T13:30:00-04:00',
    imagePath: null,
    choices: [
      { id: 'once', label: 'Just not this one', effect: 'Hides this only' },
      {
        id: 'activity',
        label: 'Not into books & stories',
        effect: 'Stops suggesting books & stories',
      },
      { id: 'organiser', label: 'Not Main Library', effect: 'Mutes everything from Main Library' },
    ],
  };
  await page.route('**/api/personalisation/reasons/p0', (route) =>
    route.fulfill({ json: reasons }),
  );
  const hides: Request[] = [];
  await page.route('**/api/personalisation/not-interested', (route) => {
    hides.push(route.request());
    events = freeToday.events.slice(1);
    return route.fulfill({
      json: { message: 'Muted Main Library.', personalisation: { ...fresh, canUndo: true } },
    });
  });
  await page.route('**/api/personalisation/undo', (route) => {
    events = freeToday.events;
    return route.fulfill({ json: fresh });
  });

  await page.goto('/today/carousels/free-today');
  const cards = page
    .getByRole('main')
    .getByRole('list')
    .getByRole('link', { name: /new tab/ });
  await expect(cards).toHaveCount(22);
  const more = page.getByRole('button', { name: 'Not interested: Outing p0' });
  const size = await more.boundingBox();
  expect(size?.height).toBe(36);
  await more.click();

  const sheet = page.getByRole('dialog', { name: 'Not interested?' });
  await expect(sheet).toContainText('Outing p0');
  const why = sheet.getByRole('group', { name: 'Tell us why, and we’ll get it right next time' });
  await expect(why.getByRole('radio', { name: /Just not this one/ })).toBeChecked();
  await why.getByRole('radio', { name: /Not Main Library/ }).check();
  await expect((await new AxeBuilder({ page }).include('dialog').analyze()).violations).toEqual([]);
  await sheet.getByRole('button', { name: 'Hide it' }).click();

  await expect(sheet).toBeHidden();
  expect(hides[0].postDataJSON()).toEqual({ eventId: 'p0', reason: 'organiser' });
  const toast = page.getByRole('status').filter({ hasText: 'Muted Main Library.' });
  await expect(toast).toBeVisible();
  await expect(toast.getByRole('link', { name: 'Personalisation' })).toHaveAttribute(
    'href',
    '/personalisation',
  );
  await expect(cards).toHaveCount(21);
  await toast.getByRole('button', { name: 'Undo' }).click();
  await expect(cards).toHaveCount(22);
});

test('Cancel changes nothing and returns focus to the button', async ({ page, api }) => {
  void api;
  await serve(page);
  await page.route('**/api/today/carousels/free-today', (route) =>
    route.fulfill({ json: freeToday }),
  );
  await page.route('**/api/personalisation/reasons/p1', (route) =>
    route.fulfill({
      json: {
        title: 'Outing p1',
        venue: 'Main Library',
        start: '2026-07-11T13:30:00-04:00',
        imagePath: null,
        choices: [{ id: 'once', label: 'Just not this one', effect: 'Hides this only' }],
      },
    }),
  );
  await page.goto('/today/carousels/free-today');
  const more = page.getByRole('button', { name: 'Not interested: Outing p1', exact: true });
  await more.click();
  const sheet = page.getByRole('dialog', { name: 'Not interested?' });
  // The sheet is made on this first press. Focus still moves into it.
  await expect(sheet.getByRole('button', { name: 'Close' })).toBeFocused();
  await sheet.getByRole('button', { name: 'Cancel' }).click();
  await expect(sheet).toBeHidden();
  await expect(more).toBeFocused();
});

test('says when Undo fails and keeps the latest change', async ({ page, api }) => {
  void api;
  await serve(page);
  await page.route('**/api/today/carousels/free-today', (route) =>
    route.fulfill({ json: freeToday }),
  );
  await page.route('**/api/personalisation/reasons/p1', (route) =>
    route.fulfill({
      json: {
        title: 'Outing p1',
        venue: 'Main Library',
        start: '2026-07-11T13:30:00-04:00',
        imagePath: null,
        choices: [{ id: 'once', label: 'Just not this one', effect: 'Hides this only' }],
      },
    }),
  );
  await page.route('**/api/personalisation/not-interested', (route) =>
    route.fulfill({
      json: {
        message: 'Hidden. We won’t suggest it again.',
        personalisation: { ...fresh, canUndo: true },
      },
    }),
  );
  // A body that does not parse fails the request without a console error.
  await page.route('**/api/personalisation/undo', (route) =>
    route.fulfill({ status: 200, contentType: 'application/json', body: '{' }),
  );
  await page.goto('/today/carousels/free-today');
  await page.getByRole('button', { name: 'Not interested: Outing p1', exact: true }).click();
  await page
    .getByRole('dialog', { name: 'Not interested?' })
    .getByRole('button', { name: 'Hide it' })
    .click();
  const toast = page.getByRole('status').filter({ hasText: 'Hidden. We won’t suggest it again.' });
  await toast.getByRole('button', { name: 'Undo' }).click();
  await expect(page.getByRole('alert')).toContainText('Couldn’t undo. Your latest change is kept.');
});

test('Today says when personalisation leaves nothing, and links to it', async ({ page, api }) => {
  void api;
  await page.route('**/api/today', (route) =>
    route.fulfill({
      json: { ...day, picks: [], checkedCount: 3, personalisationFilteredDay: true },
    }),
  );
  await page.route('**/api/forecast?days=7', (route) => route.fulfill({ json: [] }));
  await page.goto('/today');
  await expect(
    page.getByRole('heading', { name: 'Nothing fits your personalisation today.' }),
  ).toBeVisible();
  await expect(page.getByRole('main')).toContainText('Your personalisation leaves them all out.');
  await expect(page.getByRole('link', { name: 'Change personalisation' })).toHaveAttribute(
    'href',
    '/personalisation',
  );
  expect((await new AxeBuilder({ page }).include('main').analyze()).violations).toEqual([]);
});

test('a film can be hidden from its own page', async ({ page, api }) => {
  void api;
  await serve(page);
  const film = {
    id: -33906,
    title: 'Flavia Girl Detective',
    release: '2026-12-04',
    certificate: 'PG',
    runtime: 96,
    poster: '/images/flavia.svg',
  };
  let films = [film];
  await page.route('**/api/today', (route) =>
    route.fulfill({ json: { ...day, picks: [], films, filmSearch: true } }),
  );
  await page.route('**/api/personalisation/reasons/film--33906', (route) =>
    route.fulfill({
      json: {
        title: film.title,
        venue: 'In cinemas',
        start: null,
        imagePath: null,
        choices: [
          { id: 'once', label: 'Just not this one', effect: 'Hides this only' },
          { id: 'activity', label: 'Not into films', effect: 'Stops suggesting films' },
        ],
      },
    }),
  );
  const hides: Request[] = [];
  await page.route('**/api/personalisation/not-interested', (route) => {
    hides.push(route.request());
    films = [];
    return route.fulfill({
      json: { message: 'No more films suggestions.', personalisation: { ...fresh, canUndo: true } },
    });
  });
  await page.goto('/today/films/-33906');
  await page.getByRole('button', { name: 'Not interested: Flavia Girl Detective' }).click();
  const sheet = page.getByRole('dialog', { name: 'Not interested?' });
  await expect(sheet).toContainText('In cinemas');
  await sheet.getByRole('radio', { name: /Not into films/ }).check();
  await sheet.getByRole('button', { name: 'Hide it' }).click();
  expect(hides[0].postDataJSON()).toEqual({ eventId: 'film--33906', reason: 'activity' });
  await expect(
    page.getByRole('status').filter({ hasText: 'No more films suggestions.' }),
  ).toBeVisible();
  await expect(
    page.getByRole('heading', { name: 'This film is no longer on Today.' }),
  ).toBeFocused();
});

test('L2-305 My Account opens personalisation for a completed household', async ({
  account,
  page,
}) => {
  await signedIn(page);
  await serve(page);
  await account.open();
  await page.getByRole('link', { name: 'Personalisation' }).click({ timeout: 3000 });
  await expect(page).toHaveURL('/personalisation');
  await page.getByRole('link', { name: 'Household', exact: true }).first().click();
  await expect(page).toHaveURL('/household');
});

for (const width of [320, 1280]) {
  test('L2-316 live preview at ' + width, async ({ page, api }) => {
    void api;
    await page.setViewportSize({ width, height: 850 });
    await page.emulateMedia({ colorScheme: width === 320 ? 'dark' : 'light' });
    const saves = await serve(page);
    await page.route('**/api/personalisation/preview', (route) =>
      route.fulfill({
        json: saves.length
          ? { count: 0, suggestions: [], excluded: [{ reason: 'Over your price', count: 2 }] }
          : {
              count: 1,
              suggestions: [{ title: 'River walks', detail: '9:00 AM · Ottawa' }],
              excluded: [],
            },
      }),
    );
    await page.goto('/personalisation');
    const preview = page.getByRole('complementary', { name: 'What you’ll see' });
    await expect(preview).toContainText('River walks');
    await expect(preview).toContainText('Featured pick · always shows');
    expect((await measureTargets(page)).filter((t) => t.height < 44 || t.width < 44)).toEqual([]);
    await page.getByRole('button', { name: 'Free only' }).click();
    await preview.getByText('2 left out').click();
    await expect(preview).toContainText('Over your price');
    await expect(preview).not.toContainText('River walks');
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
      width,
    );
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
  });
}

test('L2-311 film tiles and every Ahead suggestion have independent hide controls', async ({
  page,
  api,
}) => {
  void api;
  await signedIn(page);
  await page.route('**/api/today', (route) =>
    route.fulfill({
      json: {
        ...day,
        films: [
          {
            id: 42,
            title: 'Lighthouse Fox',
            release: day.date,
            certificate: 'G',
            runtime: 92,
            poster: '/images/flavia.svg',
          },
        ],
      },
    }),
  );
  await page.goto('/today');
  const hide = (title: string) => page.getByRole('button', { name: 'Not interested: ' + title });
  await expect(hide('Lighthouse Fox')).toBeVisible();
  await page.route('**/api/forecast?days=*', (route) =>
    route.fulfill({
      json: [
        {
          ...day,
          optionCount: 2,
          picks: [day.picks[0], { ...day.picks[0], id: 'fox', title: 'Fox hunt' }],
        },
      ],
    }),
  );
  await page.goto('/ahead');
  await expect(hide('Splash morning')).toBeVisible();
  await page.getByRole('tab', { name: 'Next 30 days' }).click();
  await expect(hide('Fox hunt')).toBeVisible();
  await expect(hide('Splash morning')).toBeVisible();
});

test('L2-309 an empty Ahead and a missing carousel link to Personalisation', async ({
  page,
  api,
}) => {
  void api;
  await page.route('**/api/forecast?days=7', (route) =>
    route.fulfill({ json: [{ ...day, picks: [], optionCount: 0 }] }),
  );
  await page.route('**/api/today/carousels/gone', (route) =>
    route.fulfill({ status: 404, json: {} }),
  );
  for (const path of ['/ahead', '/today/carousels/gone']) {
    await page.goto(path);
    await expect(page.getByRole('link', { name: 'Change personalisation' })).toHaveAttribute(
      'href',
      '/personalisation',
    );
  }
});

test('L2-307 the saved travel limit follows the family back to Household', async ({
  page,
  api,
}) => {
  void api;
  await serve(page, { ...fresh, priceMax: 11 });
  await page.goto('/personalisation');
  const slider = page.getByRole('slider');
  await slider.press('ArrowRight');
  await expect(page.getByRole('status')).toHaveText('Saved');
  await expect(page.getByRole('button', { name: 'Up to $11' })).toHaveAttribute(
    'aria-pressed',
    'true',
  );
  await page.getByRole('main').getByRole('link', { name: 'Household' }).click();
  await expect(page.getByText(/One car · up to 30 min/)).toBeVisible();
});

test('L2-307 an exact Too far limit returns to the next five-minute step on a key press', async ({
  page,
  api,
}) => {
  void api;
  const saves = await serve(page, { ...fresh, travel: 22 });
  await page.goto('/personalisation');
  const slider = page.getByRole('slider');
  await expect(slider).toHaveValue('22');
  await slider.press('ArrowRight');
  await expect(page.getByRole('status')).toHaveText('Saved');
  expect(saves.at(-1)).toMatchObject({ travel: 25 });
});

test('L2-309 and L2-311 a member hides a shared event and Undo brings it back', async ({
  page,
  api,
}) => {
  void api;
  await signedIn(page);
  const card = (n: number) => ({
    id: String(n).padStart(16, '0').padEnd(64, '0'),
    title: 'Swim ' + n,
    venue: 'Pool',
    when: 'Sat 11 Jul · 2:00 PM',
    price: 'Free',
  });
  let hidden = false;
  await page.route('**/api/personalisation/events/0000000000000001', (r) =>
    r.fulfill({
      json: {
        event: card(1),
        hidden,
      },
    }),
  );
  await page.route('**/api/personalisation/reasons/' + card(1).id, (r) =>
    r.fulfill({
      json: {
        title: card(1).title,
        venue: 'Pool',
        start: null,
        imagePath: null,
        choices: [{ id: 'once', label: 'Just not this one', effect: 'Hides this only' }],
      },
    }),
  );
  await page.route('**/api/personalisation/not-interested', (r) => {
    expect(r.request().postDataJSON().eventId).toBe(card(1).id);
    hidden = true;
    return r.fulfill({
      json: { message: 'Hidden. We won’t suggest it again.', personalisation: fresh },
    });
  });
  await page.route('**/api/personalisation/undo', (r) => {
    hidden = false;
    return r.fulfill({ json: fresh });
  });
  await publicFacts(page);
  await page.route('**/api/events/0000000000000001/fit', (route) => route.fulfill({ status: 204 }));
  await page.goto('/e/swim-pool-0000000000000001');
  // It comes after the page's main actions.
  const hide = page.getByRole('button', { name: 'Not interested: Swim 1' });
  const actions = (await page.locator('.event-actions').boundingBox())!;
  expect((await hide.boundingBox())!.y).toBeGreaterThanOrEqual(actions.y + actions.height);
  await hide.click();
  await page.getByRole('button', { name: 'Hide it' }).click();
  await expect(page.getByRole('button', { name: 'Bring back' })).toBeVisible();
  await page.getByRole('button', { name: 'Undo' }).click();
  await expect(page.getByRole('button', { name: 'Not interested: Swim 1' })).toBeVisible();
  // The toast fades in, so its colours are measured once it has settled.
  const toast = page.getByRole('status').filter({ hasText: 'Personalisation restored' });
  await expect(toast).toHaveCSS('opacity', '1');
  expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
});
test.describe('visitors', () => {
  test.use({ complete: false });
  test('L2-315 a visitor opening a shared address never requests personal suggestions', async ({
    page,
    api,
  }) => {
    void api;
    const privateCalls: string[] = [];
    page.on('request', (request) => {
      if (request.url().includes('/api/personalisation')) privateCalls.push(request.url());
    });
    await publicFacts(page);
    await page.goto('/e/swim-pool-0000000000000001');
    await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
    await expect(page.getByRole('button', { name: /Not interested/ })).toHaveCount(0);
    expect(privateCalls).toEqual([]);
  });
});

test('L2-311 to L2-316 hiding a preview card updates the open settings and Undo restores them', async ({
  page,
  api,
}) => {
  void api;
  await signedIn(page);
  await serve(page);
  const id = 'abcdef0123456789'.repeat(4);
  let hidden = false;
  await page.route('**/api/personalisation/preview', (r) =>
    r.fulfill({
      json: hidden
        ? { count: 0, suggestions: [], excluded: [{ reason: 'Hidden', count: 1 }] }
        : { count: 1, suggestions: [{ id, title: 'Dino dig', detail: 'Museum' }], excluded: [] },
    }),
  );
  await page.route('**/api/personalisation/reasons/' + id, (r) =>
    r.fulfill({
      json: {
        title: 'Dino dig',
        venue: 'Museum',
        start: null,
        imagePath: null,
        choices: [{ id: 'once', label: 'Just not this one', effect: 'Hides this only' }],
      },
    }),
  );
  await page.route('**/api/personalisation/not-interested', (r) => {
    hidden = true;
    return r.fulfill({
      json: {
        message: 'Hidden. We won’t suggest it again.',
        personalisation: {
          ...fresh,
          canUndo: true,
          hidden: [
            {
              id,
              title: 'Dino dig',
              detail: 'Just not this one',
              reason: 'once',
              at: '2026-12-16T12:00:00Z',
            },
          ],
        },
      },
    });
  });
  await page.route('**/api/personalisation/undo', (r) => {
    hidden = false;
    return r.fulfill({ json: fresh });
  });
  await page.goto('/personalisation');
  const preview = page.getByRole('complementary', { name: 'What you’ll see' });
  await expect(preview.getByRole('link', { name: 'Dino dig' })).toHaveAttribute(
    'href',
    '/e/' + id.slice(0, 16),
  );
  await preview.getByRole('button', { name: 'Not interested: Dino dig' }).click();
  await page.getByRole('button', { name: 'Hide it' }).click();
  await expect(page.getByRole('button', { name: /Bring back.*Dino dig/ })).toBeVisible();
  await page.getByRole('button', { name: 'Undo' }).click();
  await expect(
    page.getByRole('status').filter({ hasText: 'Personalisation restored' }),
  ).toBeVisible();
  await expect(page.getByText('Nothing hidden. Tap ⋯ on any event')).toBeVisible();
  await expect(preview.getByRole('link', { name: 'Dino dig' })).toBeVisible();
});

for (const [width, columns, beside] of [
  [390, 1, false],
  [768, 2, false],
  [1024, 2, true],
  [1440, 3, true],
] as const)
  test(`L2-316 the page follows the design at ${width} px`, async ({ page, api }) => {
    void api;
    await page.setViewportSize({ width, height: 900 });
    await serve(page, { ...fresh, level: { films: 'like', nature: 'love', sport: 'never' } });
    await page.goto('/personalisation');
    const tab = page.getByRole('navigation', { name: 'Primary' }).getByRole('link', {
      name: 'Household',
    });
    await expect(tab).toHaveAttribute('aria-current', 'page');
    await expect(page.getByText('Saved', { exact: true }).first()).toBeVisible();

    const cards = page.getByRole('listitem').filter({ has: page.getByRole('radiogroup') });
    const tops = await cards.evaluateAll((all) => all.map((e) => e.getBoundingClientRect().top));
    expect(tops.filter((top) => top === tops[0])).toHaveLength(columns);

    const form = (await page.getByRole('region', { name: 'What you’re into' }).boundingBox())!;
    const preview = (await page
      .getByRole('complementary', { name: 'What you’ll see' })
      .boundingBox())!;
    if (beside) {
      expect(preview.x).toBeGreaterThan(form.x + form.width);
      expect(Math.abs(preview.y - form.y)).toBeLessThan(2);
    } else expect(preview.y).toBeGreaterThan(form.y + form.height);

    // Love is violet and the rest are not, as the design draws them.
    const fill = (name: string, level: string) =>
      page
        .getByRole('radiogroup', { name: name + ': how much' })
        .getByRole('radio', { name: level })
        .evaluate((e) => getComputedStyle(e, '::before').backgroundColor);
    expect(await fill('Nature', 'Love')).toBe('rgb(126, 46, 233)');
    expect(await fill('Films', 'Like')).toBe('rgb(0, 43, 128)');
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  });
