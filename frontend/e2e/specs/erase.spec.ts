import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test('confirms deletion and removes the current draft', async ({ home }) => {
  await home.open();
  await home.answer.fill('Ada');
  await home.go('Privacy');
  await home.go('Delete everything');
  await expect(home.answer).toHaveValue('');
});
