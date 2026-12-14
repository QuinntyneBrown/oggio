// Acceptance Test
// Traces to: L2-025, L2-026, L2-027, L2-028, L2-029, L2-030, L2-031, L2-038, L2-086, L2-087
// Description: Manage a weekly plan through setup and the Plans tab, including removal and Undo.
import { expect, test, type Page } from '@playwright/test';
import type { Commitment } from '@oggio/api';
import { Home } from '../pages/home';
import { day } from '../fixtures/day';
import { setup } from '../fixtures/setup';

const swimming: Commitment = {
  id: 'swim',
  name: 'Swimming',
  who: 'Leo',
  day: 'Tuesday',
  start: '16:00',
  end: '17:00',
  where: 'Pool',
};

async function openPlans(page: Page, plans: Commitment[], onboarding = false) {
  const home = new Home(page);
  const steps = structuredClone(setup);
  const answers: Record<string, string[]> = {
    name: ['Maya'],
    home: ['Me, a partner and kids'],
    'partner-name': ['Luca'],
    'child1-name': ['Leo'],
    location: ['43.65', '-79.38', 'America/Toronto'],
    cars: ['One'],
    travel: ['25'],
  };
  for (const step of steps) step.values = answers[step.key] ?? [];
  const household = { steps, next: onboarding ? 'commitments' : null };
  await page.route('**/api/household', (route) => route.fulfill({ json: household }));
  await page.route('**/api/steps/commitments', (route) => {
    household.next = null;
    return route.fulfill({ json: household });
  });
  await page.route('**/api/today', (route) => route.fulfill({ json: day }));
  await page.route('**/api/forecast?days=7', (route) =>
    route.fulfill({
      json: Array.from({ length: 7 }, (_, index) => ({
        ...day,
        date: `2026-07-${11 + index}`,
      })),
    }),
  );
  await page.route('**/api/commitments', (route) => {
    if (route.request().method() === 'GET') return route.fulfill({ json: plans });
    const added = { ...route.request().postDataJSON(), id: 'new' };
    plans.push(added);
    return route.fulfill({ json: added, status: 201 });
  });
  await page.route('**/api/commitments/*', (route) => {
    const request = route.request();
    const id = request.url().split('/').at(-1);
    const index = plans.findIndex((plan) => plan.id === id);
    if (index < 0) return route.fulfill({ status: 404 });
    if (request.method() === 'DELETE') {
      plans.splice(index, 1);
      return route.fulfill({ status: 204 });
    }
    plans[index] = { ...request.postDataJSON(), id };
    return route.fulfill({ json: plans[index] });
  });
  await page.goto(onboarding ? '/setup/commitments' : '/plans');
  return home;
}

test('creates a plan from the empty list and follows its message to Ahead', async ({ page }) => {
  const plans: Commitment[] = [];
  const home = await openPlans(page, plans);
  await expect(home.heading('Every week')).toBeVisible();
  await expect(home.heading('No regular plans')).toBeVisible();
  await expect(
    home.plan("Add lessons, clubs or services and we'll pick around them, travel included."),
  ).toBeVisible();
  await home.go('Add');
  await expect(home.activity).toHaveAttribute('placeholder', 'Swimming lesson, church, soccer…');
  await expect(page.getByLabel('Where')).toHaveAttribute(
    'placeholder',
    'So we can allow for travel',
  );
  await expect(home.button('Add plan')).toBeDisabled();
  await expect(page.getByRole('radio', { name: 'Maya' })).toBeChecked();
  await expect(page.getByRole('radio', { name: 'Saturday' })).toBeChecked();
  await expect(page.getByRole('radio')).toHaveCount(11);
  await expect(page.getByLabel('From')).toHaveValue('10:00');
  await expect(page.getByLabel('Until')).toHaveValue('11:00');
  await home.activity.fill(swimming.name);
  await page.getByRole('radio', { name: 'Leo' }).check();
  await page.getByRole('radio', { name: 'Tuesday' }).check();
  await page.getByLabel('From').fill(swimming.start);
  await page.getByLabel('Until').fill(swimming.end);
  await page.getByLabel('Where').fill(swimming.where);
  await page.reload();
  await expect(home.activity).toHaveValue(swimming.name);
  await home.go('Add plan');
  await expect(page.getByRole('status')).toContainText(
    'Plan added. Picks now work around Swimming.',
  );
  expect(plans).toEqual([{ ...swimming, id: 'new' }]);
  await expect(home.button('Change Swimming')).toBeVisible();
  await home.link('See week').click();
  await expect(page).toHaveURL('/ahead');
});

test('saves changes and dismisses the message after 4.5 seconds', async ({ page }) => {
  await page.clock.install();
  const plans = [swimming, { ...swimming, id: 'dance', name: 'Dance', day: 'Monday' }];
  const home = await openPlans(page, plans);
  await expect(page.locator('main li h2')).toHaveText(['Dance', 'Swimming']);
  await home.go('Change Swimming');
  await home.activity.fill('Lesson');
  await page.getByRole('radio', { name: 'Everyone' }).check();
  await page.getByRole('radio', { name: 'Monday' }).check();
  await page.getByLabel('From').fill('13:00');
  await page.getByLabel('Where').fill('Park');
  await home.go('Save changes');
  await expect(page.locator('main li h2')).toHaveText(['Lesson', 'Dance']);
  expect(plans[0]).toEqual({
    ...swimming,
    name: 'Lesson',
    who: 'Everyone',
    day: 'Monday',
    start: '13:00',
    where: 'Park',
  });
  await expect(page.getByRole('status')).toContainText(
    'Plan changed. Picks now work around Lesson.',
  );
  await expect(home.link('See week')).toBeVisible();
  await page.mouse.move(0, 0);
  await page.clock.fastForward(4600);
  await expect(home.link('See week')).not.toBeVisible();
  await home.link('Today').click();
  await expect(page.getByRole('status')).toContainText('Picks updated around your plans.');
});

test('cancels removal, then confirms and restores the saved fields with Undo', async ({ page }) => {
  const plans = [swimming];
  const home = await openPlans(page, plans);
  await home.go('Change Swimming');
  await home.activity.fill('Unsaved');
  await home.go('Remove this plan');
  const confirm = page.getByRole('alertdialog', { name: 'Remove Swimming?' });
  await expect(confirm).toContainText("Leo's Tue 16:00 slot will be free for picks again.");
  await home.go('Keep it');
  await expect(home.button('Remove this plan')).toBeFocused();
  expect(plans).toEqual([swimming]);
  await home.go('Remove this plan');
  await home.go('Remove plan');
  await expect(home.heading('No regular plans')).toBeVisible();
  expect(plans).toEqual([]);
  await expect(page.getByRole('status')).toContainText(
    'Swimming removed. Picks can use that time again.',
  );
  await home.go('Undo');
  await expect(home.button('Change Swimming')).toBeVisible();
  expect(plans).toEqual([{ ...swimming, id: 'new' }]);
});

test('removes immediately during setup, then finishes with a new weekly plan', async ({ page }) => {
  const plans = [swimming];
  const home = await openPlans(page, plans, true);
  await expect(home.heading('Anything you do every week?')).toBeVisible();
  await expect(
    home.plan("Lessons, clubs, church. We'll plan around them, with time to get there and back."),
  ).toBeVisible();
  await home.go('Change Swimming');
  await home.go('Remove this plan');
  await expect(home.button('No regular plans — finish')).toBeEnabled();
  await expect(page.getByRole('alertdialog')).toHaveCount(0);
  expect(plans).toEqual([]);
  await home.go('Add a plan');
  await home.activity.fill('Dance');
  await home.go('Add plan');
  await expect(home.button('Change Dance')).toBeVisible();
  const request = page.waitForRequest('**/api/steps/commitments');
  await home.go('Finish');
  expect((await request).postDataJSON()).toEqual([]);
  await expect(page).toHaveURL('/today');
  await expect(page.getByRole('status')).toContainText('all set, Maya.');
});

test('allows edits at the 30-plan limit and re-enables Add after a removal', async ({ page }) => {
  const plans = Array.from({ length: 30 }, (_, index) => ({
    ...swimming,
    id: String(index),
    name: 'Plan ' + index,
  }));
  const home = await openPlans(page, plans);
  await expect(home.button('Add')).toBeDisabled();
  await expect(home.plan('You can keep up to 30 weekly plans.')).toBeVisible();
  await home.go('Change Plan 0');
  await home.go('Remove this plan');
  await home.go('Remove plan');
  await expect(home.button('Add')).toBeEnabled();
  await expect(home.plan('You can keep up to 30 weekly plans.')).not.toBeVisible();
});

test('keeps the editor open on validation failure and retries with the corrected time', async ({
  page,
}) => {
  const plans = [swimming];
  const home = await openPlans(page, plans);
  const detail = 'Enter an activity, weekday and an end time after the start.';
  await page.route(
    '**/api/commitments/swim',
    (route) => route.fulfill({ status: 400, json: { detail } }),
    { times: 1 },
  );
  await home.go('Change Swimming');
  await page.getByLabel('Until').fill('14:00');
  await home.go('Save changes');
  await expect(page.getByRole('alert')).toHaveText(detail);
  await expect(page.getByLabel('Until')).toHaveAccessibleDescription(detail);
  await expect(home.activity).toHaveValue('Swimming');
  await page.getByLabel('Until').fill('18:00');
  await home.go('Save changes');
  await expect(home.button('Change Swimming')).toBeVisible();
  expect(plans[0].end).toBe('18:00');
});

test('expires Undo and notifies Today of a removal', async ({ page }) => {
  await page.clock.install();
  const home = await openPlans(page, [swimming]);
  await home.go('Change Swimming');
  await home.go('Remove this plan');
  await home.go('Remove plan');
  await expect(home.button('Undo')).toBeVisible();
  await page.mouse.move(0, 0);
  await page.clock.runFor(32);
  await page.clock.fastForward(4600);
  await expect(home.button('Undo')).not.toBeVisible();
  await home.link('Today').click();
  await expect(page.getByRole('status')).toContainText('Picks updated around your plans.');
});

test('offers the saved fields for retry if restoring a removed plan fails', async ({ page }) => {
  const plans = [swimming];
  const home = await openPlans(page, plans);
  await home.go('Change Swimming');
  await home.go('Remove this plan');
  await home.go('Remove plan');
  await page.route('**/api/commitments', (route) => route.fulfill({ status: 503 }), { times: 1 });
  await home.go('Undo');
  await expect(page.getByRole('alert')).toContainText('Couldn’t update your plans.');
  await expect(home.activity).toHaveValue('Swimming');
  await home.go('Add plan');
  await expect(home.button('Change Swimming')).toBeVisible();
  expect(plans).toEqual([{ ...swimming, id: 'new' }]);
});

for (const colorScheme of ['light', 'dark'] as const) {
  test('checks list, editors, confirmation and empty state in ' + colorScheme, async ({ page }) => {
    test.setTimeout(30000);
    await page.setViewportSize({ width: 320, height: 780 });
    await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
    const home = await openPlans(page, [swimming]);
    const accessible = async () => {
      expect(await home.accessibilityIssues()).toEqual([]);
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
        320,
      );
    };
    await expect(home.button('Change Swimming')).toBeVisible();
    await accessible();
    await home.go('Change Swimming');
    await expect(home.activity).toBeFocused();
    await accessible();
    await home.go('Remove this plan');
    await expect(page.getByRole('alertdialog')).toBeVisible();
    await accessible();
    await page.keyboard.press('Escape');
    await expect(home.button('Remove this plan')).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(home.button('Change Swimming')).toBeFocused();
    await home.go('Change Swimming');
    await home.go('Remove this plan');
    await home.go('Remove plan');
    await expect(home.heading('No regular plans')).toBeVisible();
    await accessible();
    await home.go('Dismiss');
    await home.go('Add');
    await expect(home.button('Add plan')).toBeDisabled();
    await accessible();
  });
}
