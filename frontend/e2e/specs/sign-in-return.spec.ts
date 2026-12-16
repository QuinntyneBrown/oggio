// Acceptance Test
// Traces to: L2-154, L2-156, L2-157, L2-163
// Description: Follow a safe return address through retry, account choice and interrupted setup.
import { expect, test } from '../fixtures/app';
import { household } from '../fixtures/household';
import { pendingVersion, SignInPage } from '../pages/sign-in';

test('retry and the Google account chooser keep the original return address', async ({ page }) => {
  const screen = new SignInPage(page);
  await screen.serve({
    pendingEmail: 'maya@example.com',
    start: (route) => route.fulfill({ json: { url: '/sign-in?state=no-account&return=%2Fplans' } }),
  });
  await screen.open('sign-in', '?state=cancelled&return=%2Fplans');
  await expect(screen.alert).toBeVisible();
  await screen.google.press('Enter');
  await expect(screen.accept).toBeVisible();
  await screen.google.press('Space');
  await expect
    .poll(() => screen.starts)
    .toEqual([
      { mode: 'sign-in', returnTo: '/plans', another: false },
      { mode: 'sign-in', returnTo: '/plans', another: true, pendingVersion },
    ]);
});

test('unrecognised and non-local return addresses are absent from mode links and attempts', async ({
  page,
}) => {
  const screen = new SignInPage(page);
  await screen.serve();
  for (const address of [
    '//outside.example',
    '/auth/google/callback',
    '/sign-up',
    '/sign-in',
    '/plans/unknown',
    '/household/edit/children/11/name',
    '/setup/not-a-group',
    '/plans?bad=%5C',
    '/ahead?bad=%0a',
    '/today?bad=%',
    '/today?' + 'x'.repeat(250),
  ]) {
    await screen.open('sign-in', '?return=' + encodeURIComponent(address));
    await expect(screen.link('Sign up'), address).toHaveAttribute('href', '/sign-up');
  }
  await screen.google.press('Enter');
  await expect(screen.alert).toBeVisible();
  expect(screen.starts).toEqual([{ mode: 'sign-in', returnTo: null, another: false }]);
});

test('setup keeps a return through reload, previous answers and the last group', async ({
  page,
  welcome,
  setup,
  plans,
}) => {
  const destination = '/plans?view=week#sunday';
  const query = '?return=' + encodeURIComponent(destination);
  // The server attached a new household and sent the visitor to its first question.
  await welcome.open();
  await welcome.start();
  await page.goto('/setup/about' + query);
  await setup.answer.fill('Ada');
  await setup.chooseRadio('Just me');
  await expect(page).toHaveURL('/setup/faith' + query);
  await setup.skipQuestion();
  await expect(page).toHaveURL('/setup/location' + query);
  await setup.previous.press('Enter');
  await expect(page).toHaveURL('/setup/faith' + query);
  await setup.skipQuestion();
  await setup.enter('Toronto');
  await expect(page).toHaveURL('/setup/driving' + query);
  await setup.previous.press('Enter');
  await expect(page).toHaveURL('/setup/location' + query);
  await setup.next();
  await setup.radio('One').check();
  await setup.next();
  await expect(page).toHaveURL('/setup/commitments' + query);
  await page.reload();
  await expect(setup.noPlans).toBeEnabled();
  await setup.previous.press('Enter');
  await expect(page).toHaveURL('/setup/driving' + query);
  await setup.next();
  await expect(setup.noPlans).toBeEnabled();
  await setup.noPlans.press('Enter');
  await expect(page).toHaveURL(destination);
  await expect(plans.headline).toBeVisible();
});

test('an obsolete setup link resumes the saved group and its return address', async ({
  page,
  setup,
}) => {
  const saved = household(true);
  saved.next = 'driving';
  saved.steps = saved.steps.filter((step) => step.key !== 'commitments');
  await page.route('**/api/household', (route) => route.fulfill({ json: saved }));
  await setup.open('travel?return=%2Fahead');
  await expect(page).toHaveURL('/setup/driving?return=%2Fahead');
  await setup.open('travel?return=%2Fsign-in');
  await expect(page).toHaveURL('/setup/driving');
});

test('an edited return address cannot send the last group back to sign-in', async ({
  page,
  setup,
  today,
}) => {
  let saved = household(true);
  saved.next = 'commitments';
  let release!: () => void;
  const list = new Promise<void>((resolve) => (release = resolve));
  await page.route('**/api/commitments', async (route) => {
    await list;
    await route.fulfill({ json: [] });
  });
  await page.route('**/api/household', (route) => route.fulfill({ json: saved }));
  await page.route('**/api/steps/commitments', (route) => {
    saved = household(true);
    return route.fulfill({ json: { next: null } });
  });
  await setup.open('commitments?return=%2Fsign-in');
  await expect(setup.noPlans).toBeDisabled();
  release();
  await expect(setup.noPlans).toBeEnabled();
  await setup.noPlans.press('Enter');
  await expect(page).toHaveURL('/today');
  await expect(today.nav.tab('Today')).toHaveAttribute('aria-current', 'page');
});

test('a pending household edit finishes before the requested page opens', async ({
  page,
  household: family,
  plans,
}) => {
  let saved = household();
  saved.next = 'partner';
  saved.returnToHousehold = true;
  saved.steps = saved.steps.filter((step) => !step.key.startsWith('partner-'));
  await page.route('**/api/household', (route) => route.fulfill({ json: saved }));
  await page.route('**/api/steps/partner?returnToHousehold=true', (route) => {
    saved = household();
    return route.fulfill({ json: { next: null } });
  });
  await page.goto('/household/edit/partner?return=%2Fplans');
  await family.edit.name.fill('Luca');
  await family.edit.age.fill('38');
  await family.edit.button('Live music').click();
  await family.edit.save.press('Enter');
  await expect(page).toHaveURL('/plans');
  await expect(plans.headline).toBeVisible();
});
