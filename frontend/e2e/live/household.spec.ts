// Acceptance Test
// Traces to: L2-001, L2-002, L2-004, L2-005, L2-006, L2-007, L2-008, L2-009, L2-010, L2-012, L2-013, L2-014, L2-015, L2-016, L2-017, L2-018, L2-019, L2-020, L2-021, L2-022, L2-023, L2-025, L2-030, L2-038, L2-064, L2-065, L2-070, L2-071, L2-072
// Description: Collect, change and remove a household through the browser, API and SQLite.
import { test, expect } from '@playwright/test';
import { Home } from '../pages/home';

test('saves a family, edits its answers and plans, then erases the cookie and all data', async ({
  page,
  context,
  baseURL,
}, info) => {
  const home = new Home(page);
  const origins = new Set<string>();
  page.on('request', (r) => origins.add(new URL(r.url()).origin));
  await home.open();
  await expect(home.button('Get started')).toBeVisible();
  expect(await context.cookies()).toEqual([]);
  await page.screenshot({ path: info.outputPath('welcome.png') });
  await home.go('Get started');
  await expect(home.heading("First, who's this for?")).toBeVisible();
  await home.enter('Maya Rose');
  await expect(page.getByRole('alert')).toHaveText('Enter just a first name.');
  await home.enter(' Maya ');
  await expect(page).toHaveURL('/setup/home');
  await home.go();
  await expect(page.getByRole('alert')).toHaveText('Choose an option.');
  await page.getByRole('radio', { name: 'Me, a partner and kids' }).check();
  await home.go();
  await home.enter('Luca');
  await expect(home.heading('How old is Luca?')).toBeVisible();
  await home.enter('38');
  await expect(home.heading('What does Luca love?')).toBeVisible();
  await home.go('More…');
  await home.go('Live music');
  await home.choose('Cooking');
  await home.enter('Leo');
  await expect(home.heading('How old is Leo?')).toBeVisible();
  await home.enter('8');
  await expect(home.heading('What does Leo love?')).toBeVisible();
  await home.go();
  await expect(page.getByRole('alert')).toHaveText('Choose an option.');
  await home.choose('Swimming');
  await home.chooseRadio('Yes');
  await home.enter('Ada');
  await expect(home.heading('How old is Ada?')).toBeVisible();
  await home.enter('0');
  await home.choose('Animals');
  await home.chooseRadio('No');
  await expect(page).toHaveURL('/setup/faith');
  await home.open();
  await expect(home.heading('Welcome back, Maya.')).toBeVisible();
  await home.go('Carry on');
  await home.choose('Catholic');
  await home.enter('Springfield');
  await expect(page.getByRole('alert')).toContainText('Try a supported city');
  await context.grantPermissions(['geolocation']);
  await context.setGeolocation({ latitude: 43.65432, longitude: -79.38321 });
  const preview = page.waitForRequest('**/api/location');
  await home.go('Use my location');
  await expect(home.plan('Found you near Toronto')).toBeVisible();
  await page.reload();
  await expect(home.plan('Found you near Toronto')).toBeVisible();
  expect((await preview).postDataJSON()).toEqual(['43.65', '-79.38', 'America/Toronto']);
  await home.go();
  await home.chooseRadio('One');
  await page.getByRole('slider').press('ArrowRight');
  await home.go();
  await home.go('Add a plan');
  await page.getByLabel('What is it?').fill('Swimming');
  await page.getByRole('radio', { name: 'Leo' }).check();
  await page.getByLabel('Where').fill('Toronto');
  await home.go('Add plan');
  await home.go('Finish');
  await expect(page).toHaveURL('/today');
  await expect(home.heading('Nothing worth going out for today.')).toBeVisible();
  await home.go('OK');
  await home.link('Household').click();
  await expect(home.link('Partner Luca, 38 · Live music, Cooking')).toBeVisible();
  await expect(home.link('Children Leo, 8 · Ada, 0')).toBeVisible();
  await expect(home.link('Getting about One car · up to 30 min')).toBeVisible();
  await home.link('Faith Catholic').click();
  await home.go('Skip this question');
  await expect(home.link('Faith Not shared')).toBeVisible();
  await home.link('Where you live Toronto').click();
  await expect(home.answer).toHaveAttribute('placeholder', 'Saved location');
  await home.enter('M5V 3L9');
  await home.link('You Maya').click();
  await home.link("Who's at home? Me, a partner and kids").click();
  await page.getByRole('radio', { name: 'Me and my kids' }).check();
  await home.go();
  await expect(page).toHaveURL('/household');
  await page.reload();
  await expect(home.link('Children Leo, 8 · Ada, 0')).toBeVisible();
  await expect(page.getByText('Luca', { exact: false })).toHaveCount(0);
  await home.link('Plans').click();
  await expect(home.button('Change Swimming')).toBeVisible();
  await home.link('Household').click();
  await home.go('Delete everything');
  const dialog = page.getByRole('dialog');
  await expect(dialog).toContainText('Maya, Leo and Ada');
  await dialog.getByRole('button', { name: 'Delete everything' }).click();
  await expect(home.plan("Everything's deleted. Your household is gone from Oggio.")).toBeVisible();
  expect(await context.cookies()).toEqual([]);
  expect([...origins]).toEqual([baseURL]);
});

test('adds ten children and revisits an earlier answer to remove later children', async ({
  page,
}, info) => {
  const home = new Home(page);
  await page.setViewportSize({ width: 1024, height: 800 });
  await page.emulateMedia({ colorScheme: 'dark' });
  await home.open();
  await home.go('Get started');
  await home.enter('Sam');
  await home.chooseRadio('Me and my kids');
  for (let i = 1; i <= 10; i++) {
    await expect(page).toHaveURL('/setup/child' + i + '-name');
    await home.enter('Kid' + i);
    await expect(home.heading('How old is Kid' + i + '?')).toBeVisible();
    await home.enter(String(i));
    await expect(home.heading('What does Kid' + i + ' love?')).toBeVisible();
    if (i === 1) {
      await expect(page.getByRole('listitem').filter({ hasText: 'Children' })).toHaveAttribute(
        'aria-current',
        'step',
      );
      await page.screenshot({ path: info.outputPath('interests.png') });
      expect(await home.accessibilityIssues()).toEqual([]);
    }
    await home.choose('Swimming');
    await expect(home.heading('Add another child?')).toBeVisible();
    if (i === 10) await expect(page.getByRole('radio')).toHaveCount(1);
    await home.chooseRadio(i < 10 ? 'Yes' : 'No');
  }
  await expect(page).toHaveURL('/setup/faith');
  await page.goto('/setup/child1-more');
  await expect(page.getByRole('radio', { name: 'Yes' })).toBeChecked();
  await home.chooseRadio('No');
  await expect(page).toHaveURL('/setup/faith');
  await page.goto('/setup/child2-name');
  await expect(page).toHaveURL('/setup/faith');
  await home.go('Skip this question');
  await home.enter('Montréal');
  await home.chooseRadio('None');
  await expect(page.getByRole('slider')).toHaveValue('25');
  await home.go();
  await home.go('No regular plans — finish');
  await expect(page).toHaveURL('/today');
  await home.open();
  await expect(page).toHaveURL('/today');
  await home.link('Household').click();
  await expect(home.link('Children Kid1, 1')).toBeVisible();
  await page.goto('/setup/name');
  await expect(home.answer).toHaveValue('Sam');
  await home.enter('Avery');
  await expect(page.getByRole('radio', { name: 'Me and my kids' })).toBeChecked();
  await page.goto('/');
  await home.go('Start over');
  await expect(home.answer).toHaveValue('');
});
