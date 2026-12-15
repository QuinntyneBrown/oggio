// Acceptance Test
// Traces to: L2-043, L2-070, L2-087
// Description: Family dialogs take focus, keep Tab inside, close on Escape and give focus back.
import type { Commitment } from '@oggio/api';
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/app';
import { editHousehold } from '../fixtures/household';
import type { Screen } from '../pages/screen';

test.use({ complete: true, viewport: { width: 390, height: 844 } });

/** One full turn in each direction visits every stop once and ends where it began. */
async function expectCycle(screen: Screen, stops: string[]) {
  expect(await screen.focusName()).toBe(stops[0]);
  const ahead = [...stops.slice(1), stops[0]];
  expect(await screen.tabStops(stops.length)).toEqual(ahead);
  expect(await screen.tabStops(stops.length, 'Shift+Tab')).toEqual([
    ...stops.slice(1).reverse(),
    stops[0],
  ]);
}

async function servePlan(page: Page) {
  const plan: Commitment = {
    id: 'swim',
    name: 'Swimming',
    who: 'Everyone',
    day: 'Tuesday',
    start: '16:00:00',
    end: '17:00:00',
    where: 'Pool',
  };
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [plan] }));
}

test('How sure are we? cycles and returns to its button', async ({ ahead, page }) => {
  await ahead.open();
  const opener = ahead.button('How sure?');
  await expect(opener).toBeVisible();
  await opener.press('Enter');
  await expect(page.getByRole('dialog', { name: 'How sure are we?' })).toBeVisible();
  await expectCycle(ahead, ['Close', 'Got it']);
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toBeHidden();
  await expect(opener).toBeFocused();
});

test('the plan editor cycles past its radio groups and returns to Add', async ({ plans, page }) => {
  await plans.open();
  await expect(plans.empty).toBeVisible();
  await plans.add.press('Enter');
  await expect(plans.editor.activity).toBeVisible();
  await plans.editor.activity.fill('Swim team');
  await plans.editor.activity.press('Shift+Tab');
  const first = await plans.focusName();
  expect(first).toBe('Close');
  const stops = [first, ...(await plans.tabStops(24))];
  const turn = stops.slice(0, stops.indexOf('Close', 1));
  expect(stops).not.toContain('outside the dialog');
  expect(turn[1]).toMatch(/What is it/);
  expect(turn.at(-1)).toBe('Add plan');
  while ((await plans.focusName()) !== 'Close') await page.keyboard.press('Tab');
  await expectCycle(plans, turn);
  await page.keyboard.press('Escape');
  await expect(plans.editor.activity).toBeHidden();
  await expect(plans.add).toBeFocused();
});

test('Escape in a removal closes only the confirmation, then the editor', async ({
  plans,
  page,
}) => {
  await servePlan(page);
  await plans.open();
  const row = plans.button('Change Swimming');
  await row.press('Enter');
  await plans.editor.remove.press('Enter');
  const confirmation = plans.editor.confirmation('Swimming');
  await expect(confirmation).toBeVisible();
  await expectCycle(plans, ['Close', 'Keep it', 'Remove plan']);
  await page.keyboard.press('Escape');
  await expect(confirmation).toBeHidden();
  await expect(plans.editor.activity).toBeVisible();
  await expect(plans.editor.remove).toBeFocused();
  await page.keyboard.press('Escape');
  await expect(plans.editor.activity).toBeHidden();
  await expect(row).toBeFocused();
});

test.describe('when the request fails', () => {
  // The failure is deliberate, so leave out the fixture that rejects any network error.
  test.use({ mocked: false });

  test('deletion holds focus while busy, ignores Escape and recovers after a failure', async ({
    household,
    page,
  }) => {
    const { privacy } = household;
    let release!: () => void;
    const held = new Promise<void>((done) => (release = done));
    await editHousehold(page);
    await expect(household.headline).toBeVisible();
    await page.route('**/api/household', async (route) => {
      if (route.request().method() !== 'DELETE') return route.fallback();
      await held;
      return route.fulfill({ status: 503 });
    });
    await privacy.deleteEverything.press('Enter');
    await expect(privacy.confirm).toBeVisible();
    await expectCycle(household, ['Close', 'Cancel', 'Delete everything']);
    await privacy.confirm.press('Enter');
    await expect(privacy.deleting).toBeDisabled();
    for (const key of ['Escape', 'Escape', 'Tab', 'Shift+Tab', 'Escape']) {
      await page.keyboard.press(key);
      await expect(privacy.dialog).toBeVisible();
    }
    release();
    await expect(privacy.dialog).toContainText('Couldn’t delete. Please try again.');
    // Try again without hunting for the button.
    await expect(privacy.confirm).toBeFocused();
    await page.keyboard.press('Escape');
    await expect(privacy.dialog).toBeHidden();
    await expect(privacy.deleteEverything).toBeFocused();
  });
});

test.describe('before setup is finished', () => {
  test.use({ complete: false });

  test('Privacy cycles and returns to its button', async ({ welcome, setup, page }) => {
    await welcome.open();
    await welcome.start();
    await expect(setup.answer).toBeVisible();
    await setup.privacy.privacy.press('Enter');
    await expect(setup.privacy.dialog).toBeVisible();
    await expectCycle(setup, ['Close', 'Cancel', 'Delete everything']);
    await page.keyboard.press('Escape');
    await expect(setup.privacy.dialog).toBeHidden();
    await expect(setup.privacy.privacy).toBeFocused();
  });
});
