// Acceptance Test
// Traces to: L2-003, L2-004, L2-008, L2-010, L2-070, L2-071, L2-077
// Description: Preserve saved work on failed start, start-over, or delete requests.
import { expect, test } from '@playwright/test';
import { Home } from '../pages/home';
import { household } from '../fixtures/household';

test('recovers from a failed Get started without creating a household on page load', async ({
  page,
}) => {
  const home = new Home(page);
  let attempts = 0;
  await page.route('**/api/household', (route) => {
    if (route.request().method() === 'POST') {
      attempts++;
      return route.abort();
    }
    return route.fulfill({ status: 401 });
  });
  await home.open();
  await home.go('Get started');
  await expect(page).toHaveURL('/unavailable');
  await expect(home.heading('We couldn’t load your family’s plans.')).toBeVisible();
  await expect(home.plan('Check your connection and try again.')).toBeVisible();
  await home.link('Try again').click();
  await expect(home.button('Get started')).toBeVisible();
  expect(attempts).toBe(1);
});

for (const complete of [false, true]) {
  test(
    'preserves the ' + (complete ? 'finished' : 'unfinished') + ' household when deletion fails',
    async ({ page }) => {
      const home = new Home(page);
      const state = household();
      if (!complete) {
        state.next = 'home';
        state.steps = state.steps.slice(0, 2);
        state.steps[1].values = null;
      }
      const calls: string[] = [];
      await page.route('**/api/household', (route) => {
        calls.push(route.request().method());
        return route.request().method() === 'GET'
          ? route.fulfill({ json: state })
          : route.fulfill({ status: 503 });
      });
      await page.goto(complete ? '/household' : '/');
      await page.evaluate(() => sessionStorage.setItem('draft.home', '["Just me"]'));
      if (complete) {
        await home.go('Delete everything');
        await page.getByRole('dialog').getByRole('button', { name: 'Delete everything' }).click();
      } else {
        await home.go('Start over');
      }
      await expect(page.getByRole('alert')).toContainText('Couldn’t delete. Please try again.');
      expect(await page.evaluate(() => sessionStorage.getItem('draft.home'))).toBe('["Just me"]');
      expect(calls).toEqual(['GET', 'DELETE']);
      if (complete) {
        await home.go('Cancel');
        await expect(home.link('You Maya')).toBeVisible();
      } else {
        await expect(home.heading('Welcome back, Maya.')).toBeVisible();
        await home.go('Carry on');
        await expect(page.getByRole('radio', { name: 'Just me' })).toBeChecked();
      }
    },
  );
}
