// Acceptance Test
// Traces to: L2-088
// Description: Fields have labels, and an error names its field, is announced and clears when fixed.
import type { Commitment } from '@oggio/api';
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import { household, resumeSetup } from '../fixtures/household';
import { test as pages } from '../fixtures/pages';

/** Refuse the next saved answer, as the API does for one it cannot use. */
async function refuse(page: Page, detail: string, field?: string) {
  const json = field
    ? { detail: 'Some answers need another look.', errors: { [field]: [detail] } }
    : { detail };
  await page.route('**/api/steps/*', (route) => route.fulfill({ status: 400, json }), {
    times: 1,
  });
}

test('a blank first name is announced, described and cleared by typing', async ({
  setup,
  page,
}) => {
  await resumeSetup(page, 'about');
  await setup.radio('Just me').check();
  const field = setup.answer;
  await expect(field).toHaveAccessibleName('Your first name');
  await expect(field).toHaveAccessibleDescription('');
  await field.fill('  ');
  await field.press('Enter');
  const message = 'Add your first name so we know what to call you.';
  await expect(setup.alert).toHaveText(message);
  await expect(field).toHaveAccessibleDescription(message);
  await expect(field).toHaveAttribute('aria-invalid', 'true');
  await expect(field).toBeFocused();
  await field.pressSequentially('M');
  await expect(setup.alert).toHaveCount(0);
  await expect(field).toHaveAccessibleDescription('');
  await expect(field).not.toHaveAttribute('aria-invalid');
});

// The API refuses each kind of answer, so these leave out the fixture that rejects any error.
pages.describe('refused answers', () => {
  for (const [key, name, answer, correction] of [
    ['partner', 'How old is Luca?', '38', '39'],
    ['location', 'City or postal code', 'Nowhere', 'Toronto'],
  ] as const) {
    pages(`${key} describes the refusal, takes focus and clears`, async ({ setup, page }) => {
      const detail = 'Check your answer.';
      await resumeSetup(page, key);
      await refuse(page, detail, key === 'partner' ? 'partner.age' : 'location');
      const field = setup.page.getByRole('textbox', { name });
      await field.fill(answer);
      await setup.continue.press('Enter');
      await expect(setup.alert.filter({ hasText: detail })).toHaveText(detail);
      await expect(field).toHaveAccessibleDescription(detail);
      await expect(field).toHaveAttribute('aria-invalid', 'true');
      await expect(setup.alert.first()).toHaveText('Some answers need another look.');
      await expect(setup.alert.first()).toBeFocused();
      expect(await setup.accessibilityIssues()).toEqual([]);
      await field.press('ControlOrMeta+a');
      await field.pressSequentially(correction);
      await expect(field).toHaveValue(correction);
      await expect(setup.alert).toHaveCount(0);
      await expect(field).toHaveAccessibleDescription('');
      await expect(field).not.toHaveAttribute('aria-invalid');
    });
  }

  pages('a failed connection is announced without blaming the answer', async ({ setup, page }) => {
    await resumeSetup(page, 'partner');
    await page.route('**/api/steps/*', (route) => route.abort(), { times: 1 });
    await setup.years.fill('38');
    await setup.continue.press('Enter');
    await expect(setup.alert).toContainText('Couldn’t save. Please try again.');
    await expect(setup.alert).toContainText('Your answer is still here.');
    await expect(setup.years).toHaveAccessibleDescription('');
    await expect(setup.years).not.toHaveAttribute('aria-invalid');
    await expect(setup.years).toHaveValue('38');
    await expect(setup.alert).toBeFocused();
    expect(await setup.accessibilityIssues()).toEqual([]);
  });

  pages('the travel slider keeps its help beside the error', async ({ setup, page }) => {
    await resumeSetup(page, 'driving');
    await refuse(page, 'Check your answer.', 'minutes');
    const slider = setup.slider();
    await expect(slider).toHaveAccessibleDescription(/km each way/);
    await setup.continue.press('Enter');
    await expect(setup.alert.filter({ hasText: 'Check your answer.' })).toHaveText(
      'Check your answer.',
    );
    await expect(slider).toHaveAccessibleDescription(/km each way.*Check your answer\./);
    await slider.press('ArrowLeft');
    await expect(setup.alert).toHaveCount(0);
    await expect(slider).toHaveAccessibleDescription(/km each way/);
    await expect(slider).not.toHaveAccessibleDescription(/Check your answer/);
  });

  for (const [key, group, choose] of [
    ['about', "Who's at home?", 'Just me'],
    ['partner', /enjoys/, 'Painting'],
  ] as const) {
    pages(
      `${key} describes the whole group and clears on a new choice`,
      async ({ setup, page }) => {
        await resumeSetup(page, key);
        if (key === 'about') await setup.firstName.fill('Maya');
        else await setup.years.fill('38');
        await refuse(page, 'Choose an option.', key === 'about' ? 'home' : 'partner.interests');
        const pick = async (name: string) =>
          key === 'about' ? setup.radio(name).check() : setup.toggle(name);
        await pick(choose);
        await setup.continue.press('Enter');
        const answers = setup.content.getByRole(key === 'about' ? 'radiogroup' : 'group', {
          name: group,
        });
        await expect(setup.alert.filter({ hasText: 'Choose an option.' })).toHaveText(
          'Choose an option.',
        );
        await expect(answers).toHaveAccessibleDescription('Choose an option.');
        await pick(key === 'about' ? 'Me and a partner' : 'Animals');
        await expect(setup.alert).toHaveCount(0);
        await expect(answers).toHaveAccessibleDescription('');
        expect(await setup.brokenDescriptions()).toEqual([]);
      },
    );
  }

  pages('the plan editor points at the field that is wrong', async ({ plans, page }) => {
    const state = household();
    const plan: Commitment = {
      id: 'swim',
      name: 'Swimming',
      who: 'Everyone',
      day: 'Tuesday',
      start: '16:00:00',
      end: '17:00:00',
      where: '',
    };
    const detail = 'Enter an activity, weekday and an end time after the start.';
    let answer = { status: 400, json: { detail } };
    await page.route('**/api/household', (route) => route.fulfill({ json: state }));
    await page.route('**/api/commitments', (route) => route.fulfill({ json: [plan] }));
    await page.route('**/api/today/plans', (route) => route.fulfill({ json: [] }));
    await page.route('**/api/commitments/swim', (route) => route.fulfill(answer));
    await plans.open();
    const { editor } = plans;
    await plans.button('Change Swimming').press('Enter');
    await expect(editor.activity).toHaveAccessibleName('Activity');
    await editor.until.fill('14:00');
    await editor.save.press('Enter');
    await expect(plans.alert).toHaveText(detail);
    for (const field of [editor.from, editor.until]) {
      await expect(field).toHaveAccessibleDescription(detail);
      await expect(field).toHaveAttribute('aria-invalid', 'true');
    }
    await expect(editor.activity).toHaveAccessibleDescription('');
    await editor.until.fill('18:00');
    await expect(plans.alert).toHaveCount(0);
    for (const field of [editor.from, editor.until]) {
      await expect(field).toHaveAccessibleDescription('');
      await expect(field).not.toHaveAttribute('aria-invalid');
    }
    // A failed connection is nobody's fault, so no field is marked.
    answer = { status: 503, json: { detail: '' } };
    await editor.save.press('Enter');
    await expect(plans.alert).toHaveText("Couldn't update your plans. Please try again.");
    for (const field of [editor.activity, editor.from, editor.until]) {
      await expect(field).toHaveAccessibleDescription('');
      await expect(field).not.toHaveAttribute('aria-invalid');
    }
    expect(await plans.unlabelledFields()).toEqual([]);
  });
});

test.describe('labels', () => {
  test.use({ complete: true });

  // The search form is checked with its listings in discovery.spec.ts.
  test('every field in setup and public events has its own label', async ({
    setup,
    ahead,
    page,
  }) => {
    await page.goto('/explore');
    await expect(ahead.button('Check calendars')).toBeVisible();
    expect(await ahead.unlabelledFields()).toEqual([]);
    for (const key of ['about', 'partner', 'children', 'faith', 'location', 'driving']) {
      await page.unroute('**/api/household');
      await resumeSetup(page, key);
      await expect(setup.current).toBeVisible();
      expect([key, await setup.unlabelledFields()]).toEqual([key, []]);
      expect([key, await setup.brokenDescriptions()]).toEqual([key, []]);
    }
  });
});
