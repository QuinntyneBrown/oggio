import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test('keeps a draft, resumes the next step and restores earlier answers', async ({
  home,
  page,
}) => {
  await home.open();
  await home.answer.fill('Ada');
  await page.reload();
  await expect(home.answer).toHaveValue('Ada');
  await home.go();
  await expect(home.button('With a partner')).toBeVisible();
  await home.open();
  await expect(home.button('On my own')).toBeVisible();
  await home.go('Back');
  await expect(home.answer).toHaveValue('Ada');
});
