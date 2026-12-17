// Acceptance Test
// Traces to: L2-001, L2-003, L2-004, L2-008, L2-010, L2-070, L2-071, L2-077, L2-117
// Description: Preserve saved work on failed start, start-over, or delete requests.
import { expect, test } from '../fixtures/pages';
import { household as saved } from '../fixtures/household';

test('restores the original event and photo when a published cover is unavailable', async ({
  welcome,
  page,
}) => {
  await page.route('**/api/household', (route) => route.fulfill({ status: 401 }));
  await page.route('**/api/home-pick', (route) =>
    route.fulfill({
      json: {
        title: 'Winter concert',
        date: '2026-12-22',
        when: '2:00 PM – 3:00 PM',
        location: 'Town Hall, Toronto',
        cost: 'Free',
        image: '/api/home-pick/photo/missing',
        alt: 'A choir on stage',
      },
    }),
  );
  await page.route('**/api/home-pick/photo/missing', (route) => route.fulfill({ status: 404 }));
  const cover = page.waitForResponse('**/api/home-pick/photo/missing');
  await welcome.open();
  await cover;
  await expect(welcome.heading('Charlie Brown Christmas')).toBeVisible();
  await expect(welcome.photo).toHaveAttribute('src', '/images/charlie-brown-christmas.jpg');
  await expect.poll(() => welcome.photoWidth()).toBeGreaterThan(0);
  await expect(welcome.link('Browse public events')).toBeVisible();
  await expect(welcome.findEvents).toBeEnabled();
});

test('keeps the original event and setup available if the pick is offline', async ({
  welcome,
  page,
}) => {
  await page.route('**/api/household', (route) => route.fulfill({ status: 401 }));
  await page.route('**/api/home-pick', (route) => route.abort('failed'));
  await welcome.open();
  await page.waitForLoadState('networkidle');
  await expect(welcome.heading('Charlie Brown Christmas')).toBeVisible();
  await expect(welcome.link('Browse public events')).toBeVisible();
  await expect(welcome.findEvents).toBeEnabled();
});

test('recovers from a failed Find events request without creating a household on page load', async ({
  welcome,
  unavailable,
  page,
}) => {
  let attempts = 0;
  await page.route('**/api/household', (route) => {
    if (route.request().method() === 'POST') {
      attempts++;
      return route.abort();
    }
    return route.fulfill({ status: 401 });
  });
  await welcome.open();
  await expect(welcome.heading('Charlie Brown Christmas')).toBeVisible();
  await expect(welcome.link('Browse public events')).toBeVisible();
  await expect(welcome.text('Today’s pick')).toBeVisible();
  await welcome.start();
  await expect(page).toHaveURL(unavailable.path);
  await expect(unavailable.headline).toBeVisible();
  await expect(unavailable.message).toBeVisible();
  await unavailable.tryAgain.click();
  await expect(welcome.findEvents).toBeVisible();
  expect(attempts).toBe(1);
});

for (const complete of [false, true]) {
  test(
    'preserves the ' + (complete ? 'finished' : 'unfinished') + ' household when deletion fails',
    async ({ welcome, setup, household, page }) => {
      const state = saved();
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
      await (complete ? household.open() : welcome.open());
      await page.evaluate(() => sessionStorage.setItem('draft.home', '["Just me"]'));
      if (complete) {
        await household.privacy.eraseHousehold();
      } else {
        await welcome.startOver.click();
      }
      await expect(page.getByRole('alert')).toContainText('Couldn’t delete. Please try again.');
      expect(await page.evaluate(() => sessionStorage.getItem('draft.home'))).toBe('["Just me"]');
      expect(calls).toEqual(['GET', 'DELETE']);
      if (complete) {
        await household.privacy.cancel.click();
        await expect(household.row('You Maya')).toBeVisible();
      } else {
        await expect(welcome.welcomeBack('Maya')).toBeVisible();
        await welcome.resume();
        await expect(setup.radio('Just me')).toBeChecked();
      }
    },
  );
}
