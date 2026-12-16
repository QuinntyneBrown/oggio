// Acceptance Test
// Traces to: L2-025, L2-026, L2-027, L2-080, L2-085, L2-086
// Description: Weekly plans and their editor stay usable and accessible at 320 px and 200% zoom in each theme.
import type { Commitment } from '@oggio/api';
import { expect, test } from '../fixtures/pages';
import { hold } from '../fixtures/announcements';
import { mockPlans, swimming } from '../fixtures/plans';
import {
  appearances,
  expectReadable,
  expectReflow,
  reflowSizes,
  setView,
} from '../fixtures/reflow';

const long: Commitment = {
  ...swimming,
  id: 'long',
  name: 'Saturday swimming, Featherstonehaugh-Montgomery family',
  where: 'Ottawa Community Aquatic Centre, 1234 Very Long Street West, Ottawa',
};

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ page }) => setView(page, size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      test('empty list and creating a plan', async ({ page, plans }) => {
        await mockPlans(page, []);
        await plans.open();
        await expect(plans.empty).toBeVisible();
        expect(await plans.colourScheme()).toBe(theme);
        await expectReflow(plans, 'Empty list', { Add: plans.add });
        expect(await plans.accessibilityIssues()).toEqual([]);

        await plans.add.click();
        await expect(plans.editor.activity).toBeVisible();
        await plans.editor.fill({ name: long.name, where: long.where });
        const fields = {
          Activity: plans.editor.activity,
          Where: plans.editor.where,
          From: plans.editor.from,
          Until: plans.editor.until,
          'each person': plans.editor.choices,
          Every: plans.editor.every,
          'Add plan': plans.editor.add,
        };
        await expectReflow(plans, 'Create', fields);
        expect(await plans.accessibilityIssues()).toEqual([]);
        await plans.editor.add.click();
        await expect(plans.status).toContainText('Plan added');
        await expectReflow(plans, 'Plan added message', {
          'See week': plans.seeWeek,
          Dismiss: plans.dismiss,
        });
        expect(await plans.accessibilityIssues()).toEqual([]);
        await plans.dismiss.click();
        await expectReflow(plans, 'Plan added', { 'the plan': plans.editor.plan(long.name) });
        expect(await plans.accessibilityIssues()).toEqual([]);
      });

      test('populated list, an invalid edit, removal confirmation and Undo', async ({
        page,
        plans,
      }) => {
        await mockPlans(page, [swimming, long]);
        await plans.open();
        await expect(plans.editor.plan('Swimming')).toBeVisible();
        await expectReflow(plans, 'Populated list', {
          Add: plans.add,
          'Swimming plan': plans.editor.plan('Swimming'),
          'long plan': plans.editor.plan(long.name),
        });
        expect(await plans.accessibilityIssues()).toEqual([]);

        const detail = 'Enter an activity, weekday and an end time after the start.';
        await page.route(
          '**/api/commitments/swim',
          (route) => route.fulfill({ status: 400, json: { detail } }),
          { times: 1 },
        );
        await plans.editor.change('Swimming');
        await plans.editor.until.fill('14:00');
        await plans.editor.save.click();
        await expect(plans.alert).toHaveText(detail);
        await expectReflow(plans, 'Invalid edit', {
          Until: plans.editor.until,
          'Save changes': plans.editor.save,
          'Remove this plan': plans.editor.remove,
        });
        expect(await plans.accessibilityIssues()).toEqual([]);

        await plans.editor.remove.click();
        await expect(plans.editor.confirmation('Swimming')).toBeVisible();
        await expectReflow(plans, 'Removal confirmation', {
          'Remove plan': plans.editor.confirmRemove,
          'Keep it': plans.editor.keep,
        });
        expect(await plans.accessibilityIssues()).toEqual([]);

        await plans.editor.confirmRemove.click();
        await expect(plans.undo).toBeVisible();
        await expectReflow(plans, 'Undo', { Undo: plans.undo, Dismiss: plans.dismiss });
        expect(await plans.accessibilityIssues()).toEqual([]);
      });

      test('loading, failing and a full list', async ({ page, plans }) => {
        const full = Array.from({ length: 30 }, (_, i) => ({
          ...swimming,
          id: 'p' + i,
          name: 'Plan ' + i,
        }));
        await mockPlans(page, full);
        await page.route(
          '**/api/commitments',
          (route) => route.fulfill({ status: 503, json: {} }),
          {
            times: 1,
          },
        );
        const answered = await hold(page, '**/api/commitments');
        await plans.open();
        await expect(plans.text('Loading your plans…')).toBeVisible();
        await expectReflow(plans, 'Loading', { 'each tab': plans.nav.tabs });
        expect(await plans.accessibilityIssues()).toEqual([]);
        answered();
        await expect(plans.alert).toBeVisible();
        await expectReflow(plans, 'Failed', { 'Try again': plans.button('Try again') });
        expect(await plans.accessibilityIssues()).toEqual([]);
        await plans.button('Try again').press('Enter');
        await expect(plans.limit).toBeVisible();
        await expectReflow(plans, 'Full list', {
          'each plan': page.getByRole('button', { name: /^Change Plan/ }),
        });
        await expectReadable(plans.limit, 'Full list');
        expect(await plans.accessibilityIssues()).toEqual([]);
      });

      test('the last setup question, without plans and with them', async ({ page, setup }) => {
        await mockPlans(page, [], true);
        await setup.open('commitments');
        const always = { Back: setup.previous, 'Add a plan': setup.addPlan };
        await expectReflow(setup, 'No plans', { ...always, Finish: setup.noPlans });
        expect(await setup.accessibilityIssues()).toEqual([]);
        await setup.addPlan.press('Enter');
        await expect(setup.plans.activity).toBeVisible();
        await expectReflow(setup, 'Editor in setup', { Activity: setup.plans.activity });
        expect(await setup.accessibilityIssues()).toEqual([]);
        await setup.plans.addPlan({ name: long.name, where: long.where });
        await expect(setup.plans.plan(long.name)).toBeVisible();
        await expectReflow(setup, 'With a plan', {
          ...always,
          'the plan': setup.plans.plan(long.name),
          Finish: setup.finish,
        });
        expect(await setup.accessibilityIssues()).toEqual([]);
      });
    });
  }
}
