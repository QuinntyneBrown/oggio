// Acceptance Test
// Traces to: L2-010, L2-012, L2-014, L2-088, L2-224, L2-230
// Description: Check all seven groups before saving and recover each answer after a failed save.
import type { Locator, Page } from '@playwright/test';
import { answerLocation } from '../fixtures/geolocation';
import { resumeSetup } from '../fixtures/household';
import { expect, test } from '../fixtures/pages';

const nameIssue = 'Add your first name so we know what to call you.';
const homeIssue = "Choose who's at home.";
const partnerAge = 'Enter an age from 18 to 120.';
const childAge = 'Enter an age from 0 to 17.';

async function linked(field: Locator, message: string) {
  await expect(field).toHaveAttribute('aria-invalid', 'true');
  await expect(field).toHaveAccessibleDescription(message);
  expect(
    await field.evaluate((element) => {
      const ids = element.getAttribute('aria-describedby')?.split(/\s+/) ?? [];
      return ids
        .map((id) => document.getElementById(id))
        .some((item) => item?.matches('[role=alert]') || item?.querySelector('[role=alert]'));
    }),
  ).toBe(true);
}

async function noWrites(page: Page) {
  const writes: string[] = [];
  await page.route('**/api/steps/*', (route) => {
    writes.push(route.request().url());
    return route.abort();
  });
  return writes;
}

async function proof(page: Page, name: string) {
  if (process.env['RECOVERY_REVIEW']) {
    await page.screenshot({ path: '../.cache/recovery-' + name + '.png', animations: 'disabled' });
  }
}

for (const width of [320, 1280]) {
  test.describe('check before saving at ' + width, () => {
    test.use({ viewport: { width, height: 880 }, colorScheme: width === 320 ? 'light' : 'dark' });

    test('About you announces all missing fields and focuses the first unresolved answer', async ({
      page,
      setup,
    }) => {
      const writes = await noWrites(page);
      await resumeSetup(page, 'about');
      const home = setup.choices("Who's at home?");
      await expect(setup.continue).toBeEnabled();
      await setup.firstName.fill('  ');
      await setup.firstName.press('Tab');
      await expect(setup.alert).toHaveCount(0);
      await setup.continue.press('Enter');
      await expect(setup.alert).toHaveText([nameIssue, homeIssue]);
      await expect(setup.firstName).toBeFocused();
      await linked(setup.firstName, nameIssue);
      await linked(home, homeIssue);
      expect(await setup.accessibilityIssues()).toEqual([]);
      await proof(page, 'about-' + width);
      await setup.firstName.fill('Maya');
      await expect(setup.firstName).not.toHaveAttribute('aria-invalid');
      await expect(setup.alert).toHaveText(homeIssue);
      await setup.continue.press('Enter');
      await expect(setup.radios.first()).toBeFocused();
      await setup.radio('Just me').check();
      await expect(home).not.toHaveAttribute('aria-invalid');
      await expect(setup.alert).toHaveCount(0);
      expect(writes).toEqual([]);
    });

    test('a partner needs a name and an adult age, and only a blurred age shows an early error', async ({
      page,
      setup,
    }) => {
      const writes = await noWrites(page);
      await resumeSetup(page, 'partner', '');
      await expect(setup.continue).toBeDisabled();
      await setup.personName.fill('Luca');
      await expect(setup.continue).toBeDisabled();
      await setup.years.fill('17');
      await expect(setup.alert).toHaveCount(0);
      await setup.years.press('Tab');
      await linked(setup.years, partnerAge);
      await expect(setup.continue).toBeDisabled();
      await setup.years.fill('18');
      await expect(setup.alert).toHaveCount(0);
      await expect(setup.continue).toBeEnabled();
      await setup.personName.fill('  ');
      await expect(setup.continue).toBeDisabled();
      expect(writes).toEqual([]);
    });

    test('a child needs a name, Continue reopens a collapsed invalid age and focuses it', async ({
      page,
      setup,
    }) => {
      const writes = await noWrites(page);
      await resumeSetup(page, 'children');
      await expect(setup.continue).toBeEnabled();
      await setup.years.fill('18');
      await expect(setup.alert).toHaveCount(0);
      await setup.addChild.press('Enter');
      await expect(setup.personName).toHaveValue('');
      await expect(setup.continue).toBeDisabled();
      await setup.personName.fill('Ada');
      await expect(setup.continue).toBeEnabled();
      await setup.continue.press('Enter');
      await expect(setup.childCards.first()).toHaveAttribute('aria-expanded', 'true');
      await expect(setup.years).toBeFocused();
      await expect(setup.years).toHaveValue('18');
      await linked(setup.years, childAge);
      await expect(setup.alert).toHaveText(childAge);
      await setup.years.fill('8');
      await expect(setup.alert).toHaveCount(0);
      await expect(setup.continue).toBeEnabled();
      expect(writes).toEqual([]);
    });
  });
}

test('Faith can be skipped, location waits for the device, driving and an empty week are ready', async ({
  page,
  setup,
}) => {
  const writes = await noWrites(page);
  await answerLocation(page, 'silent');
  await resumeSetup(page, 'faith');
  await expect(setup.skip).toBeEnabled();
  await expect(setup.continue).toBeDisabled();
  await setup.radio('Catholic').check();
  await expect(setup.continue).toBeEnabled();
  await resumeSetup(page, 'location');
  await setup.place.fill('   ');
  await expect(setup.continue).toBeDisabled();
  await setup.place.fill('Ottawa');
  await expect(setup.continue).toBeEnabled();
  await setup.useMyLocation.click();
  await expect(setup.submit).toBeDisabled();
  await expect(setup.place).toBeDisabled();
  await expect(setup.continue).toBeEnabled();
  await resumeSetup(page, 'driving');
  await expect(setup.continue).toBeEnabled();
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await resumeSetup(page, 'commitments');
  await expect(setup.noPlans).toBeEnabled();
  expect(writes).toEqual([]);
});
