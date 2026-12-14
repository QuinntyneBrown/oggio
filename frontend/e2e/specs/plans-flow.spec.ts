// Acceptance Test
// Traces to: L2-025, L2-026, L2-027, L2-028, L2-029, L2-030, L2-031, L2-038, L2-086, L2-087
// Description: Manage a weekly plan through setup and the Plans tab, including removal and Undo.
import type { Commitment } from '@oggio/api';
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/pages';
import { day } from '../fixtures/day';
import { setup as questions } from '../fixtures/setup';

const swimming: Commitment = {
  id: 'swim',
  name: 'Swimming',
  who: 'Leo',
  day: 'Tuesday',
  start: '16:00',
  end: '17:00',
  where: 'Pool',
};

/** Serves Maya's family with the given weekly plans, finished or on the last question. */
async function mockPlans(page: Page, saved: Commitment[], onboarding = false) {
  const steps = structuredClone(questions);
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
    if (route.request().method() === 'GET') return route.fulfill({ json: saved });
    const added = { ...route.request().postDataJSON(), id: 'new' };
    saved.push(added);
    return route.fulfill({ json: added, status: 201 });
  });
  await page.route('**/api/commitments/*', (route) => {
    const request = route.request();
    const id = request.url().split('/').at(-1);
    const index = saved.findIndex((plan) => plan.id === id);
    if (index < 0) return route.fulfill({ status: 404 });
    if (request.method() === 'DELETE') {
      saved.splice(index, 1);
      return route.fulfill({ status: 204 });
    }
    saved[index] = { ...request.postDataJSON(), id };
    return route.fulfill({ json: saved[index] });
  });
}

test('creates a plan from the empty list and follows its message to Ahead', async ({
  page,
  plans,
}) => {
  const saved: Commitment[] = [];
  await mockPlans(page, saved);
  await plans.open();
  const { editor } = plans;
  await expect(plans.headline).toBeVisible();
  await expect(plans.empty).toBeVisible();
  await expect(
    plans.text("Add lessons, clubs or services and we'll pick around them, travel included."),
  ).toBeVisible();
  await plans.add.click();
  await expect(editor.activity).toHaveAttribute('placeholder', 'Swimming lesson, church, soccer…');
  await expect(editor.where).toHaveAttribute('placeholder', 'So we can allow for travel');
  await expect(editor.add).toBeDisabled();
  await expect(editor.who('Maya')).toBeChecked();
  await expect(editor.day('Saturday')).toBeChecked();
  await expect(editor.choices).toHaveCount(11);
  await expect(editor.from).toHaveValue('10:00');
  await expect(editor.until).toHaveValue('11:00');
  await editor.fill(swimming);
  await page.reload();
  await expect(editor.activity).toHaveValue(swimming.name);
  await editor.add.click();
  await expect(plans.status).toContainText('Plan added. Picks now work around Swimming.');
  expect(saved).toEqual([{ ...swimming, id: 'new' }]);
  await expect(editor.plan('Swimming')).toBeVisible();
  await plans.seeWeek.click();
  await expect(page).toHaveURL('/ahead');
});

test('saves changes and dismisses the message after 4.5 seconds', async ({
  page,
  plans,
  today,
}) => {
  await page.clock.install();
  const saved = [swimming, { ...swimming, id: 'dance', name: 'Dance', day: 'Monday' }];
  await mockPlans(page, saved);
  await plans.open();
  const { editor } = plans;
  await expect(editor.titles).toHaveText(['Dance', 'Swimming']);
  await editor.change('Swimming');
  await editor.fill({
    name: 'Lesson',
    who: 'Everyone',
    day: 'Monday',
    start: '13:00',
    where: 'Park',
  });
  await editor.save.click();
  await expect(editor.titles).toHaveText(['Lesson', 'Dance']);
  expect(saved[0]).toEqual({
    ...swimming,
    name: 'Lesson',
    who: 'Everyone',
    day: 'Monday',
    start: '13:00',
    where: 'Park',
  });
  await expect(plans.status).toContainText('Plan changed. Picks now work around Lesson.');
  await expect(plans.seeWeek).toBeVisible();
  await page.mouse.move(0, 0);
  await page.clock.fastForward(4600);
  await expect(plans.seeWeek).not.toBeVisible();
  await plans.nav.tab('Today').click();
  await expect(today.status).toContainText('Picks updated around your plans.');
});

test('cancels removal, then confirms and restores the saved fields with Undo', async ({
  page,
  plans,
}) => {
  const saved = [swimming];
  await mockPlans(page, saved);
  await plans.open();
  const { editor } = plans;
  await editor.change('Swimming');
  await editor.activity.fill('Unsaved');
  await editor.remove.click();
  const confirm = editor.confirmation('Swimming');
  await expect(confirm).toContainText("Leo's Tue 16:00 slot will be free for picks again.");
  await editor.keep.click();
  await expect(editor.remove).toBeFocused();
  expect(saved).toEqual([swimming]);
  await editor.remove.click();
  await editor.confirmRemove.click();
  await expect(plans.empty).toBeVisible();
  expect(saved).toEqual([]);
  await expect(plans.status).toContainText('Swimming removed. Picks can use that time again.');
  await plans.undo.click();
  await expect(editor.plan('Swimming')).toBeVisible();
  expect(saved).toEqual([{ ...swimming, id: 'new' }]);
});

test('removes immediately during setup, then finishes with a new weekly plan', async ({
  page,
  setup,
  today,
}) => {
  const saved = [swimming];
  await mockPlans(page, saved, true);
  await setup.open('commitments');
  const editor = setup.plans;
  await expect(setup.question('Anything you do every week?')).toBeVisible();
  await expect(
    setup.text("Lessons, clubs, church. We'll plan around them, with time to get there and back."),
  ).toBeVisible();
  await editor.removePlan('Swimming', false);
  await expect(setup.noPlans).toBeEnabled();
  await expect(editor.confirmation()).toHaveCount(0);
  expect(saved).toEqual([]);
  await setup.addPlan.click();
  await editor.addPlan({ name: 'Dance' });
  await expect(editor.plan('Dance')).toBeVisible();
  const request = page.waitForRequest('**/api/steps/commitments');
  await setup.finish.click();
  expect((await request).postDataJSON()).toEqual([]);
  await expect(page).toHaveURL(today.path);
  await expect(today.status).toContainText('all set, Maya.');
});

test('allows edits at the 30-plan limit and re-enables Add after a removal', async ({
  page,
  plans,
}) => {
  const saved = Array.from({ length: 30 }, (_, index) => ({
    ...swimming,
    id: String(index),
    name: 'Plan ' + index,
  }));
  await mockPlans(page, saved);
  await plans.open();
  await expect(plans.add).toBeDisabled();
  await expect(plans.limit).toBeVisible();
  await plans.editor.removePlan('Plan 0');
  await expect(plans.add).toBeEnabled();
  await expect(plans.limit).not.toBeVisible();
});

test('keeps the editor open on validation failure and retries with the corrected time', async ({
  page,
  plans,
}) => {
  const saved = [swimming];
  await mockPlans(page, saved);
  await plans.open();
  const { editor } = plans;
  const detail = 'Enter an activity, weekday and an end time after the start.';
  await page.route(
    '**/api/commitments/swim',
    (route) => route.fulfill({ status: 400, json: { detail } }),
    { times: 1 },
  );
  await editor.change('Swimming');
  await editor.until.fill('14:00');
  await editor.save.click();
  await expect(plans.alert).toHaveText(detail);
  await expect(editor.until).toHaveAccessibleDescription(detail);
  await expect(editor.activity).toHaveValue('Swimming');
  await editor.until.fill('18:00');
  await editor.save.click();
  await expect(editor.plan('Swimming')).toBeVisible();
  expect(saved[0].end).toBe('18:00');
});

test('expires Undo and notifies Today of a removal', async ({ page, plans, today }) => {
  await page.clock.install();
  await mockPlans(page, [swimming]);
  await plans.open();
  await plans.editor.removePlan('Swimming');
  await expect(plans.undo).toBeVisible();
  await page.mouse.move(0, 0);
  await page.clock.runFor(32);
  await page.clock.fastForward(4600);
  await expect(plans.undo).not.toBeVisible();
  await plans.nav.tab('Today').click();
  await expect(today.status).toContainText('Picks updated around your plans.');
});

test('offers the saved fields for retry if restoring a removed plan fails', async ({
  page,
  plans,
}) => {
  const saved = [swimming];
  await mockPlans(page, saved);
  await plans.open();
  const { editor } = plans;
  await editor.removePlan('Swimming');
  await page.route('**/api/commitments', (route) => route.fulfill({ status: 503 }), { times: 1 });
  await plans.undo.click();
  await expect(plans.alert).toContainText('Couldn’t update your plans.');
  await expect(editor.activity).toHaveValue('Swimming');
  await editor.add.click();
  await expect(editor.plan('Swimming')).toBeVisible();
  expect(saved).toEqual([{ ...swimming, id: 'new' }]);
});

for (const colorScheme of ['light', 'dark'] as const) {
  test(
    'checks list, editors, confirmation and empty state in ' + colorScheme,
    async ({ page, plans }) => {
      test.setTimeout(30000);
      await page.setViewportSize({ width: 320, height: 780 });
      await page.emulateMedia({ colorScheme, reducedMotion: 'reduce' });
      await mockPlans(page, [swimming]);
      await plans.open();
      const { editor } = plans;
      const accessible = async () => {
        expect(await plans.accessibilityIssues()).toEqual([]);
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
          320,
        );
      };
      await expect(editor.plan('Swimming')).toBeVisible();
      await accessible();
      await editor.change('Swimming');
      await expect(editor.activity).toBeFocused();
      await accessible();
      await editor.remove.click();
      await expect(editor.confirmation()).toBeVisible();
      await accessible();
      await page.keyboard.press('Escape');
      await expect(editor.remove).toBeFocused();
      await page.keyboard.press('Escape');
      await expect(editor.plan('Swimming')).toBeFocused();
      await editor.removePlan('Swimming');
      await expect(plans.empty).toBeVisible();
      await accessible();
      await plans.dismiss.click();
      await plans.add.click();
      await expect(editor.add).toBeDisabled();
      await accessible();
    },
  );
}
