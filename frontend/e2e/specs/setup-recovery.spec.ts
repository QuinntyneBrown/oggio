// Acceptance Test
// Traces to: L2-010, L2-012, L2-014, L2-088, L2-224, L2-230
// Description: Check all seven groups before saving and recover each answer after a failed save.
import type { Locator, Page } from '@playwright/test';
import { hold } from '../fixtures/announcements';
import { answerLocation } from '../fixtures/geolocation';
import { household, resumeSetup } from '../fixtures/household';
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
  await expect(setup.continue).toBeEnabled();
  await resumeSetup(page, 'driving');
  await expect(setup.continue).toBeEnabled();
  await page.route('**/api/commitments', (route) => route.fulfill({ json: [] }));
  await resumeSetup(page, 'commitments');
  await expect(setup.noPlans).toBeEnabled();
  expect(writes).toEqual([]);
});

const summary = 'Some answers need another look.';
const badName = 'Enter just a first name.';
const choice = 'Choose an option.';
const offline = 'Couldn’t save. Please try again.';
const retained = 'Your answer is still here.';

async function rejectFields(page: Page, errors: Record<string, string[]>) {
  await page.route(
    '**/api/steps/*',
    (route) =>
      route.fulfill({
        status: 400,
        contentType: 'application/problem+json',
        json: { detail: summary, errors },
      }),
    { times: 1 },
  );
}

for (const width of [320, 1280]) {
  test.describe('server feedback at ' + width, () => {
    test.use({ viewport: { width, height: 900 }, colorScheme: width === 320 ? 'light' : 'dark' });

    test('About you keeps two rejected answers and clears only the one that changes', async ({
      setup,
      page,
    }) => {
      await resumeSetup(page, 'about');
      await rejectFields(page, { name: [badName], home: [choice] });
      await setup.firstName.fill('Maya S');
      await setup.chooseRadio('Me and my kids');
      await expect(setup.alert).toHaveText([summary, badName, choice]);
      await expect(setup.alert.first()).toBeFocused();
      expect((await setup.alert.first().boundingBox())!.y).toBeLessThan(
        (await setup.title.boundingBox())!.y,
      );
      await expect(setup.firstName).toHaveValue('Maya S');
      await expect(setup.radio('Me and my kids')).toBeChecked();
      await linked(setup.firstName, badName);
      await linked(setup.choices("Who's at home?"), choice);
      await setup.radio('Just me').check();
      await expect(setup.alert).toHaveText([summary, badName]);
      await expect(setup.choices("Who's at home?")).toHaveAccessibleDescription('');
      await setup.firstName.fill('Maya');
      await expect(setup.alert).toHaveCount(0);
      expect(await setup.brokenDescriptions()).toEqual([]);
      expect(await setup.accessibilityIssues()).toEqual([]);
    });

    test('the server opens the affected child and both siblings keep their own edits', async ({
      setup,
      page,
    }) => {
      const state = household();
      await page.route('**/api/household', (route) => route.fulfill({ json: state }));
      await rejectFields(page, {
        'children[1].name': [badName],
        'children[1].age': [childAge],
        'children[0].name': [badName],
      });
      await setup.open('children');
      await expect(setup.personName).toHaveValue('Ada');
      await setup.personName.fill('Ada S');
      await setup.years.fill('6');
      await setup.childCards.first().press('Enter');
      await expect(setup.personName).toHaveValue('Leo');
      await setup.personName.fill('Leo S');
      await setup.next();
      await expect(setup.alert.first()).toBeFocused();
      await expect(setup.alert).toHaveText([summary, badName, childAge]);
      await expect(setup.childCards.last()).toHaveAttribute('aria-expanded', 'true');
      await expect(setup.childCards.first()).toContainText('Check this child’s answers');
      await expect(setup.personName).toHaveValue('Ada S');
      await expect(setup.years).toHaveValue('6');
      await linked(setup.personName, badName);
      await linked(setup.years, childAge);
      expect(await setup.accessibilityIssues()).toEqual([]);
      await setup.years.fill('7');
      await expect(setup.alert).toHaveText([summary, badName]);
      await proof(page, 'child-' + width);
      await setup.personName.fill('Ada');
      await expect(setup.alert).toHaveText(summary);
      await setup.childCards.first().press('Enter');
      await expect(setup.personName).toHaveValue('Leo S');
      await linked(setup.personName, badName);
      await setup.personName.fill('Leo');
      await expect(setup.alert).toHaveCount(0);
      await expect(setup.continue).toBeEnabled();
      await setup.previous.press('Enter');
      await expect(setup.personName).toHaveValue('Luca');
      await expect(setup.years).toHaveValue('38');
    });

    test('an outage and a later problem detail keep the answer available to retry', async ({
      setup,
      page,
    }) => {
      const writes: unknown[] = [];
      const state = household();
      await page.route('**/api/household', (route) => route.fulfill({ json: state }));
      const detail = 'Too many changes. Try again in a moment.';
      await page.route('**/api/steps/partner', (route) => {
        writes.push(route.request().postDataJSON());
        if (writes.length === 1) return route.abort();
        if (writes.length === 2) return route.fulfill({ status: 429, json: { detail } });
        state.next = 'children';
        return route.fulfill({ json: { next: state.next } });
      });
      await setup.open('partner');
      await setup.personName.fill('Sam');
      await setup.years.fill('40');
      await setup.next();
      await expect(setup.alert).toContainText(offline);
      await expect(setup.alert).toContainText(retained);
      await expect(setup.alert).toBeFocused();
      await expect(setup.alert).toBeInViewport({ ratio: 1 });
      await expect(setup.personName).toHaveValue('Sam');
      await expect(setup.years).toHaveValue('40');
      await expect(setup.years).not.toHaveAttribute('aria-invalid');
      expect(await setup.accessibilityIssues()).toEqual([]);
      await proof(page, 'offline-' + width);
      await setup.continue.press('Enter');
      await expect(setup.alert).toHaveText(detail);
      await expect(setup.alert).toBeFocused();
      await setup.next();
      await setup.waitFor('children');
      const answer = { name: 'Sam', age: 40, interests: ['Live music', 'Cooking', 'Cycling'] };
      expect(writes).toEqual([answer, answer, answer]);
      expect(await page.evaluate(() => sessionStorage.getItem('draft.partner'))).toBeNull();
    });
  });
}

test('Faith clears its own server error on a new choice, Location retains text after a refusal', async ({
  page,
  setup,
}) => {
  await resumeSetup(page, 'faith');
  await rejectFields(page, { faith: [choice] });
  await setup.chooseRadio('Catholic');
  const faith = setup.choices('Does your family follow a faith?');
  await expect(setup.alert).toHaveText([summary, choice]);
  await expect(setup.alert.first()).toBeFocused();
  await linked(faith, choice);
  await expect(setup.radio('Catholic')).toBeChecked();
  await setup.radio('Hindu').check();
  await expect(setup.alert).toHaveCount(0);
  await expect(faith).toHaveAccessibleDescription('');
  await resumeSetup(page, 'location');
  const place = 'Try a supported city, postal code or device location.';
  await rejectFields(page, { location: [place] });
  await setup.enter('Springfield');
  await expect(setup.alert.first()).toBeFocused();
  await expect(setup.alert).toHaveText([summary, place]);
  await linked(setup.place, place);
  await expect(setup.place).toHaveValue('Springfield');
  await setup.place.fill('Ottawa');
  await expect(setup.alert).toHaveCount(0);
});

test('Driving links both errors and keeps the travel hint when the message clears', async ({
  page,
  setup,
}) => {
  await resumeSetup(page, 'driving');
  await rejectFields(page, { cars: [choice], minutes: [choice] });
  await setup.radio('Two or more').check();
  await setup.slider().press('End');
  await setup.next();
  await expect(setup.alert).toHaveText([summary, choice, choice]);
  await expect(setup.alert.first()).toBeFocused();
  await linked(setup.choices('Cars in the household'), choice);
  await expect(setup.slider()).toHaveAccessibleDescription(/km each way.*Choose an option/);
  await expect(setup.slider()).toHaveValue('60');
  await expect(setup.radio('Two or more')).toBeChecked();
  await setup.slider().press('ArrowLeft');
  await expect(setup.alert).toHaveText([summary, choice]);
  await expect(setup.slider()).toHaveAccessibleDescription(/km each way/);
  await setup.radio('One').check();
  await expect(setup.alert).toHaveCount(0);
  expect(await setup.brokenDescriptions()).toEqual([]);
});

test('a device retry announces only its own refusal after a rejected typed city', async ({
  page,
  setup,
}) => {
  await answerLocation(page, 'denied');
  await resumeSetup(page, 'location');
  await rejectFields(page, { location: ['Try a supported city, postal code or device location.'] });
  await setup.enter('Springfield');
  await expect(setup.alert.first()).toBeFocused();
  await setup.place.fill('Ottawa');
  await expect(setup.alert).toHaveCount(0);
  await setup.useMyLocation.press('Enter');
  const denied =
    "Your browser didn't share a location. Type your city instead — it works just as well.";
  await expect(setup.alert).toHaveText([denied]);
  await expect(setup.place).toBeFocused();
  await expect(setup.place).toHaveValue('Ottawa');
  // Advice about the device says nothing against the typed city.
  await expect(setup.place).toHaveAccessibleDescription(denied);
  await expect(setup.place).not.toHaveAttribute('aria-invalid');
});

test('typing ends the wait for the device, and its late answer changes nothing', async ({
  page,
  setup,
}) => {
  await answerLocation(page, 'found');
  await page.route('**/api/location', (route) => route.fulfill({ json: { placeName: 'Ottawa' } }));
  await resumeSetup(page, 'location');
  const release = await hold(page, '**/api/location', 'POST');
  const asked = page.waitForRequest('**/api/location');
  await setup.useMyLocation.click();
  await asked;
  await expect(setup.button('Finding you…')).toBeDisabled();
  await expect(setup.continue).toBeDisabled();
  await setup.place.fill('Toronto');
  await expect(setup.useMyLocation).toBeEnabled();
  await expect(setup.continue).toBeEnabled();
  const answered = page.waitForResponse('**/api/location');
  release();
  await answered;
  await setup.rendered();
  await expect(setup.place).toHaveValue('Toronto');
  await expect(setup.place).toBeFocused();
  await expect(setup.text('Found you near Ottawa')).toHaveCount(0);
  await expect(setup.alert).toHaveCount(0);
});

test('someone already in the field stays there and hears where the device is', async ({
  page,
  setup,
}) => {
  await answerLocation(page, 'found');
  await page.route('**/api/location', (route) => route.fulfill({ json: { placeName: 'Ottawa' } }));
  await resumeSetup(page, 'location');
  const release = await hold(page, '**/api/location', 'POST');
  await setup.useMyLocation.click();
  await setup.place.focus();
  release();
  await expect(setup.useMyLocation).toHaveCount(0);
  await expect(setup.place).toBeFocused();
  await expect(setup.found).toBeVisible();
  await expect(setup.content.getByRole('status')).toHaveText('Found you near Ottawa');
  // Typing after all brings the button back.
  await setup.place.fill('Toronto');
  await expect(setup.found).toHaveCount(0);
  await expect(setup.useMyLocation).toBeEnabled();
});

test('finding the device after a failed save replaces the outage alert with the preview', async ({
  setup,
  page,
}) => {
  await answerLocation(page, 'found');
  await page.route('**/api/location', (route) => route.fulfill({ json: { placeName: 'Ottawa' } }));
  await page.route('**/api/steps/location', (route) => route.abort());
  await resumeSetup(page, 'location');
  await setup.enter('Ottawa');
  await expect(setup.alert).toHaveText(offline + ' ' + retained, { useInnerText: true });
  await setup.useMyLocation.press('Enter');
  await expect(setup.text('Found you near Ottawa')).toBeVisible();
  await expect(setup.alert).toHaveCount(0);
  await expect(setup.continue).toBeEnabled();
});

test('the group stays locked through the household read and remembers edits if that read fails', async ({
  setup,
  page,
}) => {
  const state = household();
  state.next = 'partner';
  let reads = 0;
  const writes: unknown[] = [];
  await page.route('**/api/household', (route) => {
    reads++;
    if (reads === 2) return route.abort();
    return route.fulfill({ json: state });
  });
  await page.route('**/api/steps/partner', (route) => {
    writes.push(route.request().postDataJSON());
    state.next = 'children';
    state.steps.find((step) => step.key === 'partner-name')!.values = ['Sam'];
    return route.fulfill({ json: { next: state.next } });
  });
  await setup.open('partner');
  await setup.personName.fill('Sam');
  const release = await hold(page, '**/api/household');
  try {
    const acknowledgement = page.waitForResponse('**/api/steps/partner');
    await setup.next();
    await acknowledgement;
    await expect(setup.primary).toHaveText('Saving…');
    await setup.repeatSubmit();
    await expect(setup.enabledControls).toHaveCount(0);
  } finally {
    release();
  }
  await expect(setup.alert).toHaveText(offline + ' ' + retained, { useInnerText: true });
  await expect(setup.personName).toHaveValue('Sam');
  expect(await page.evaluate(() => sessionStorage.getItem('draft.partner'))).toContain('Sam');
  expect(writes).toHaveLength(1);
  await setup.next();
  await setup.waitFor('children');
  expect(reads).toBe(3);
  const expected = { name: 'Sam', age: 38, interests: ['Live music', 'Cooking', 'Cycling'] };
  expect(writes).toEqual([expected, expected]);
  expect(await page.evaluate(() => sessionStorage.getItem('draft.partner'))).toBeNull();
});
