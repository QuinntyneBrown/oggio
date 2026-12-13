import { test } from '../fixtures/app';
import { expect } from '@playwright/test';
test('opens the family app', async ({ home }) => {
  await home.open();
  await expect(home.brand).toBeVisible();
});
