// Acceptance Test
// Traces to: L2-010, L2-088
// Description: Loading, failures and results are each announced once, with nothing stale.
import type { Commitment } from '@oggio/api';
import type { Page } from '@playwright/test';
import { expectHeard, hold, recordAnnouncements, takeHeard } from '../fixtures/announcements';
import { day } from '../fixtures/day';
import { household, resumeSetup } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';

const swimming: Commitment = {
  id: 'swim',
  name: 'Swimming',
  who: 'Leo',
  day: 'Tuesday',
  start: '16:00',
  end: '17:00',
  where: 'Pool',
};

/** Refuse the next request of this kind as if the connection failed. */
async function failNext(page: Page, url: string, method: string) {
  let failed = false;
  await page.route(url, (route) => {
    if (failed || route.request().method() !== method) return route.fallback();
    failed = true;
    return route.fulfill({ status: 503, json: {} });
  });
}

test.beforeEach(async ({ page }) => {
  await recordAnnouncements(page);
  await page.route('**/api/household', (route) => route.fulfill({ json: household() }));
});

test('Plans announces loading, saving, failure, removal and Undo once each', async ({
  plans,
  page,
}) => {
  let saved = [swimming];
  await page.route('**/api/today/plans', (route) => route.fulfill({ json: [] }));
  await page.route('**/api/commitments**', (route) => route.fulfill({ json: saved }));
  await page.route('**/api/commitments/swim', (route) => {
    if (route.request().method() === 'DELETE') {
      saved = [];
      return route.fulfill({ status: 204 });
    }
    return route.fulfill({ json: { ...route.request().postDataJSON(), id: 'swim' } });
  });
  const { editor } = plans;
  const loaded = await hold(page, '**/api/commitments');
  await plans.open();
  await expectHeard(plans, ['status: Loading your plans…']);
  loaded();
  await expect(editor.plan('Swimming')).toBeVisible();

  await editor.plan('Swimming').press('Enter');
  await failNext(page, '**/api/commitments/swim', 'PUT');
  const refused = await hold(page, '**/api/commitments/swim', 'PUT');
  await editor.save.press('Enter');
  await expectHeard(plans, ['status: Please wait…']);
  refused();
  await expectHeard(plans, ["alert: Couldn't update your plans. Please try again."]);

  const accepted = await hold(page, '**/api/commitments/swim', 'PUT');
  await editor.save.press('Enter');
  await expectHeard(plans, ['status: Please wait…']);
  accepted();
  await expectHeard(plans, [/^status: Plan changed\. Picks now work around Swimming\./]);

  await editor.plan('Swimming').press('Enter');
  await editor.remove.press('Enter');
  const removed = await hold(page, '**/api/commitments/swim', 'DELETE');
  await editor.confirmRemove.press('Enter');
  await expectHeard(plans, ['status: Please wait…']);
  removed();
  await expectHeard(plans, [/^status: Swimming removed\. Picks can use that time again\. Undo/]);

  await page.route('**/api/commitments', (route) =>
    route.request().method() === 'POST'
      ? route.fulfill({ status: 201, json: swimming })
      : route.fallback(),
  );
  await plans.undo.press('Enter');
  await expect(editor.plan('Swimming')).toBeVisible();
  await expectHeard(plans, [/^status: Plan added\. Picks now work around Swimming\./]);
});

test('Today announces a check, its failure and the retry once each', async ({ today, page }) => {
  await page.route('**/api/forecast**', (route) => route.fulfill({ json: [] }));
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  await failNext(page, '**/api/today', 'GET');
  const checked = await hold(page, '**/api/today');
  await today.open();
  await expectHeard(today, ["status: Checking this morning's listings…"]);
  checked();
  await expectHeard(today, [/^alert: We couldn’t check today’s plans\./]);
  const again = await hold(page, '**/api/today');
  await today.button('Try again').press('Enter');
  await expectHeard(today, ["status: Checking this morning's listings…"]);
  again();
  await expect(today.heading(day.picks[0].title)).toBeVisible();
  await expect(today.alert).toHaveCount(0);
});

test('Ahead announces a failed check, and a retry that fails again', async ({ ahead, page }) => {
  await page.route('**/api/forecast**', (route) => route.fulfill({ status: 503, json: {} }));
  await ahead.open();
  const failed =
    'alert: We couldn’t load the forecast. Today’s picks still work. Try again in a moment.';
  await expectHeard(ahead, ['status: Checking the forecast…', failed]);
  await ahead.button('Try again').press('Enter');
  await expectHeard(ahead, ['status: Checking the forecast…', failed]);
  await expect(ahead.title).toBeFocused();
});

test('search announces its count once, then only when the result changes', async ({
  ahead,
  page,
}) => {
  const event = {
    title: 'Garden workshop',
    venue: 'Community centre',
    url: 'https://example.org/garden',
    start: '2026-07-11T14:00:00-04:00',
    end: '2026-07-11T15:15:00-04:00',
    minutes: 10,
    price: 0,
    category: 'Crafts',
    interests: [],
    provider: 'Toronto recreation',
    audience: 'All ages',
    minAge: 0,
    maxAge: 120,
    verifiedToday: true,
    confidence: 'Verified',
  };
  await page.route('**/api/forecast**', (route) =>
    route.fulfill({ json: [{ ...day, optionCount: 2 }] }),
  );
  await page.route('**/api/discovery**', (route) =>
    route.fulfill({
      json: {
        asOf: '2026-07-11T08:00:00-04:00',
        days: 7,
        travel: 'walk',
        travelLimit: 25,
        timeZone: 'America/Toronto',
        checkedCount: 2,
        events: [event, { ...event, title: 'Piano concert' }],
      },
    }),
  );
  const found = await hold(page, '**/api/forecast**');
  await ahead.open();
  await expectHeard(ahead, ['status: Checking the forecast…']);
  found();
  const listed = await hold(page, '**/api/discovery**');
  await ahead.button('Browse 2 outings').press('Enter');
  // The search code and its listings load in turn. A fast load goes straight to the second.
  await expect(ahead.text('Getting the latest events…')).toBeVisible();
  const opening = await takeHeard(ahead);
  expect(opening.filter((words) => words !== 'status: Opening search…')).toEqual([
    'status: Getting the latest events…',
  ]);
  listed();
  await expectHeard(ahead, ['status: 2 outings']);
  const search = page.getByRole('searchbox');
  await search.pressSequentially('piano');
  await expect(ahead.heading('Garden workshop')).toBeHidden();
  await expectHeard(ahead, ['status: 1 outing']);
  await search.fill('zebra');
  await expectHeard(ahead, [/^status: 0 outings Nothing matches\./]);
});

test('a search that stops working is announced by one region', async ({ ahead, page }) => {
  await page.addInitScript(() => Object.defineProperty(window, 'Worker', { value: undefined }));
  await page.route('**/api/forecast**', (route) =>
    route.fulfill({ json: [{ ...day, optionCount: 2 }] }),
  );
  await page.route('**/api/discovery**', (route) =>
    route.fulfill({
      json: {
        asOf: '2026-07-11T08:00:00-04:00',
        days: 7,
        travel: 'walk',
        travelLimit: 25,
        timeZone: 'America/Toronto',
        checkedCount: 0,
        events: [],
      },
    }),
  );
  await ahead.open();
  await ahead.button('Browse 2 outings').press('Enter');
  const search = page.getByRole('searchbox');
  await expect(search).toBeVisible();
  // Matching text needs this, so the search itself fails.
  await page.evaluate(() => {
    String.prototype.normalize = () => {
      throw new Error('stopped');
    };
  });
  await search.fill('piano');
  await expect(ahead.text('Search couldn’t finish. Try again.')).toBeVisible();
  const heard = await takeHeard(ahead);
  expect(heard.filter((words) => words.includes('Search couldn’t finish'))).toEqual([
    'alert: Search couldn’t finish. Try again.',
  ]);
});

test('setup announces saving and then the failure', async ({ setup, page }) => {
  await page.unroute('**/api/household');
  await resumeSetup(page, 'partner');
  await page.route('**/api/steps/*', (route) => route.fulfill({ status: 503, json: {} }));
  const answered = await hold(page, '**/api/steps/*', 'PUT');
  await setup.personName.fill('Luca');
  await setup.years.fill('38');
  await setup.continue.press('Enter');
  await expectHeard(setup, ['status: Saving…']);
  answered();
  await expectHeard(setup, ['alert: Couldn’t save. Please try again. Your answer is still here.']);
});

test('deleting a household announces progress and failure once each', async ({
  household: screen,
  page,
}) => {
  await page.route('**/api/household', (route) =>
    route.request().method() === 'DELETE' ? route.fulfill({ status: 503 }) : route.fallback(),
  );
  await page.goto('/household');
  await screen.button('Delete everything').press('Enter');
  const erased = await hold(page, '**/api/household', 'DELETE');
  await page.getByRole('dialog').getByRole('button', { name: 'Delete everything' }).press('Enter');
  await expectHeard(screen, ['status: Please wait…']);
  erased();
  await expectHeard(screen, ['alert: Couldn’t delete. Please try again.']);
});
