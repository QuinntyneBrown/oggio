// Acceptance Test
// Traces to: L2-002, L2-003, L2-006, L2-007, L2-008, L2-009, L2-023
// Description: Restore partial answers, return to the saved question or discard setup.
import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
const back = 'Back to the previous question';

test('keeps a draft, resumes the next step and restores earlier answers', async ({
  home,
  page,
}) => {
  await home.open();
  await home.go('Get started');
  await home.answer.fill('Ada');
  await page.reload();
  await expect(home.answer).toHaveValue('Ada');
  await home.go(back);
  await expect(home.heading('Welcome back.')).toBeVisible();
  await home.go('Carry on');
  await expect(home.answer).toHaveValue('Ada');
  await home.go();
  await expect(page.getByRole('radio', { name: 'Me and a partner' })).toBeVisible();
  expect(await page.evaluate(() => sessionStorage.getItem('draft.name'))).toBeNull();
  await home.open();
  await expect(home.heading('Welcome back, Ada.')).toBeVisible();
  await expect(home.plan("“Who's at home?”")).toBeVisible();
  await home.go('Carry on');
  await expect(page.getByRole('radio', { name: 'Just me' })).toBeVisible();
  await home.go(back);
  await expect(home.answer).toHaveValue('Ada');
});

test('redirects unreachable questions and resumes on faith with walking defaults', async ({
  home,
  page,
}) => {
  await home.open();
  await home.go('Get started');
  await home.enter('Maya');
  await page.getByRole('radio', { name: 'Just me' }).check();
  await home.go();
  await expect(page).toHaveURL('/setup/faith');
  await page.goto('/setup/cars');
  await expect(page).toHaveURL('/setup/faith');
  await home.open();
  await expect(home.heading('Welcome back, Maya.')).toBeVisible();
  await expect(home.plan('Your answers are saved. You stopped at')).toBeVisible();
  await expect(home.plan('“Does your family follow a faith?”')).toBeVisible();
  await home.go('Carry on');
  await home.go('Skip this question');
  await home.enter('Toronto');
  await home.chooseRadio('None');
  await expect(page.getByRole('slider', { name: "Furthest you'll travel" })).toHaveValue('25');
  await expect(home.plan("We'll stick to places you can walk to within 25 minutes.")).toBeVisible();
  await expect(page.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '75');
  await home.go();
  await expect(page.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '87.5');
  await home.go(back);
  await expect(page.getByRole('slider')).toHaveValue('25');
});

test('starts over with a new household and removes only Oggio drafts', async ({ home, page }) => {
  await home.open();
  await home.go('Get started');
  await home.enter('Maya');
  await expect(page).toHaveURL('/setup/home');
  await page.evaluate(() => {
    sessionStorage.setItem('draft.name', '["Lou"]');
    sessionStorage.setItem('draft.edit.home', '[]');
    sessionStorage.setItem('keep', 'true');
  });
  await home.open();
  await home.go('Start over');
  await expect(home.answer).toHaveValue('');
  expect(await page.evaluate(() => Object.keys(sessionStorage))).toEqual(['keep']);
});
