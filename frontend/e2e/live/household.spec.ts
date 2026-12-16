// Acceptance Test
// Traces to: L2-001, L2-002, L2-004, L2-005, L2-006, L2-007, L2-008, L2-009, L2-010, L2-012, L2-013, L2-014, L2-015, L2-016, L2-017, L2-018, L2-019, L2-020, L2-021, L2-022, L2-023, L2-025, L2-030, L2-038, L2-064, L2-065, L2-070, L2-071, L2-072, L2-224, L2-227, L2-229, L2-230, L2-233, L2-234, L2-235, L2-247
// Description: Collect, change and remove a household through the browser, API and SQLite.
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/pages';

function observeSetup(page: Page) {
  const answers = new Map<string, unknown>();
  page.on('request', (request) => {
    const url = new URL(request.url());
    if (request.method() === 'PUT' && url.pathname.startsWith('/api/steps/') && !url.search) {
      answers.set(url.pathname.split('/').at(-1)!, request.postDataJSON());
    }
  });
  return (people: string[]) => {
    expect([...answers.keys()]).toEqual([
      'about',
      ...people,
      'faith',
      'location',
      'driving',
      'commitments',
    ]);
    for (const answer of answers.values()) expect(Array.isArray(answer)).toBe(false);
    expect(answers.get('faith')).toHaveProperty('faith');
    expect(Object.keys(answers.get('location') as object)).toEqual([
      people.length === 2 ? 'point' : 'place',
    ]);
    expect(answers.get('commitments')).toEqual({});
  };
}

test('saves a family, edits its answers and plans, then erases the cookie and all data', async ({
  welcome,
  setup,
  today,
  plans,
  household,
  page,
  context,
  baseURL,
}, info) => {
  const verifySetup = observeSetup(page);
  const origins = new Set<string>();
  page.on('request', (r) => origins.add(new URL(r.url()).origin));
  await welcome.open();
  await expect(welcome.findEvents).toBeVisible();
  expect(await context.cookies()).toEqual([]);
  await page.screenshot({ path: info.outputPath('welcome.png') });
  await welcome.start();
  await expect(page).toHaveURL('/setup/about');
  await expect(setup.question("First, who's this for?")).toBeVisible();
  await setup.enter('Maya');
  await expect(setup.alert).toHaveText("Choose who's at home.");
  await setup.answer.fill('Maya Rose');
  await setup.chooseRadio('Me, a partner and kids');
  const summary = 'Some answers need another look.';
  await expect(setup.alert).toHaveText([summary, 'Enter just a first name.']);
  await expect(setup.alert.first()).toBeFocused();
  await expect(setup.firstName).toHaveAccessibleDescription('Enter just a first name.');
  await expect(setup.firstName).toHaveValue('Maya Rose');
  await expect(setup.radio('Me, a partner and kids')).toBeChecked();
  await setup.enter(' Maya ');
  await expect(page).toHaveURL('/setup/partner');
  await setup.personName.fill('Luca');
  await expect(setup.years).toHaveAccessibleName('How old is Luca?');
  await setup.years.fill('38');
  await expect(setup.interests('What Luca enjoys')).toBeVisible();
  await setup.toggle('Live music');
  await setup.choose('Cooking');
  await expect(page).toHaveURL('/setup/children');
  await setup.personName.fill('Leo');
  await expect(setup.years).toHaveAccessibleName('How old is Leo?');
  await setup.years.fill('8');
  await expect(setup.interests('What Leo enjoys')).toBeVisible();
  await expect(setup.continue).toBeEnabled();
  await setup.toggle('Swimming');
  await setup.addChild.click();
  await expect(setup.childCards).toHaveCount(2);
  await expect(setup.personName).toBeFocused();
  await setup.personName.fill('Ada');
  await expect(setup.years).toHaveAccessibleName('How old is Ada?');
  await expect(setup.years).toHaveValue('');
  await setup.choose('Animals');
  await expect(page).toHaveURL('/setup/faith');
  await welcome.open();
  await expect(welcome.welcomeBack('Maya')).toBeVisible();
  await welcome.resume();
  await setup.chooseRadio('Catholic');
  await setup.enter('Springfield');
  const unsupported = 'Try a supported city, postal code or device location.';
  await expect(setup.alert).toHaveText([summary, unsupported]);
  await expect(setup.alert.first()).toBeFocused();
  await expect(setup.place).toHaveAccessibleDescription(unsupported);
  await expect(setup.place).toHaveValue('Springfield');
  await context.grantPermissions(['geolocation']);
  await context.setGeolocation({ latitude: 43.65432, longitude: -79.38321 });
  const preview = page.waitForRequest('**/api/location');
  await setup.useMyLocation.click();
  await expect(setup.text('Found you near Toronto')).toBeVisible();
  await expect(setup.alert).toHaveCount(0);
  await page.reload();
  await expect(setup.text('Found you near Toronto')).toBeVisible();
  expect((await preview).postDataJSON()).toEqual(['43.65', '-79.38', 'America/Toronto']);
  await setup.next();
  await expect(page).toHaveURL('/setup/driving');
  await expect(setup.radio('One')).toBeChecked();
  await expect(setup.slider()).toHaveValue('25');
  await setup.slider().press('ArrowRight');
  await setup.next();
  await expect(page).toHaveURL('/setup/commitments');
  await page.reload();
  await setup.previous.click();
  await expect(page).toHaveURL('/setup/driving');
  await expect(setup.radio('One')).toBeChecked();
  await expect(setup.slider()).toHaveValue('30');
  await setup.next();
  await setup.addPlan.click();
  await setup.plans.addPlan({
    name: 'Swimming',
    who: 'Leo',
    where: 'Toronto',
    day: 'Tuesday',
    end: '10:00',
  });
  await expect(setup.alert).toHaveText(
    'Enter an activity, weekday and an end time after the start.',
  );
  await expect(setup.plans.from).toHaveAttribute('aria-invalid', 'true');
  await expect(setup.plans.until).toHaveAttribute('aria-invalid', 'true');
  await expect(setup.plans.activity).toHaveValue('Swimming');
  await setup.plans.until.fill('11:30');
  await expect(setup.alert).toHaveCount(0);
  await setup.plans.add.click();
  await setup.finish.click();
  await expect(page).toHaveURL(today.path);
  verifySetup(['partner', 'children']);
  await expect(today.heading('Nothing worth going out for today.')).toBeVisible();
  await today.ok.click();
  await today.nav.tab('Household').click();
  await expect(household.row('Partner Luca, 38 · Live music, Cooking')).toBeVisible();
  await expect(household.row('Children Leo, 8 · Ada, 0')).toBeVisible();
  await expect(household.row('Getting about One car · up to 30 min')).toBeVisible();
  const edit = household.edit;
  await household.row('Faith Catholic').click();
  await edit.radio('Catholic').click();
  await edit.save.click();
  await expect(household.row('Faith Not shared')).toBeVisible();
  await household.ok.click();
  await household.row('Where you live Toronto').click();
  await expect(edit.city).toHaveAttribute('placeholder', 'Saved location');
  await edit.city.fill('M5V 3L9');
  await edit.save.click();
  await household.ok.click();
  await household.row('You Maya').click();
  await edit.radio('Me and my kids').check();
  await edit.save.click();
  await expect(page).toHaveURL(household.path);
  await page.reload();
  await expect(household.row('Children Leo, 8 · Ada, 0')).toBeVisible();
  await expect(page.getByText('Luca', { exact: false })).toHaveCount(0);
  await household.nav.tab('Plans').click();
  await plans.editor.change('Swimming');
  await expect(plans.editor.who('Leo')).toBeChecked();
  await expect(plans.editor.every).toHaveValue('Tuesday');
  await expect(plans.editor.until).toHaveValue('11:30');
  await expect(plans.editor.where).toHaveValue('Toronto');
  await plans.editor.fill({ name: 'Diving', day: 'Wednesday', where: 'Pool' });
  await plans.editor.save.click();
  await expect(plans.editor.plan('Diving')).toBeVisible();
  await page.reload();
  await plans.editor.change('Diving');
  await expect(plans.editor.every).toHaveValue('Wednesday');
  await expect(plans.editor.where).toHaveValue('Pool');
  await page.keyboard.press('Escape');
  const date = await plans.sitterDate.getAttribute('max');
  expect(date).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  await plans.sitterDate.fill(date!);
  const recorded = page.waitForResponse('**/api/household/records');
  await plans.recordDate.click();
  expect((await recorded).status()).toBe(204);
  await expect(plans.status).toHaveText('Date recorded.');
  await expect(plans.sitterDate).toHaveValue('');
  await plans.nav.tab('Household').click();
  const drafts = () =>
    page.evaluate(() => Object.keys(sessionStorage).filter((key) => key.startsWith('draft.')));
  await page.evaluate(() => {
    sessionStorage.setItem('draft.about', '["Maya"]');
    sessionStorage.setItem('draft.plan', '{"name":"Swim"}');
    sessionStorage.setItem('draft.future', 'unsaved');
  });
  expect(await drafts()).toHaveLength(3);
  await household.privacy.deleteEverything.click();
  await expect(household.privacy.dialog).toContainText('Maya, Leo and Ada');
  const erased = page.waitForResponse(
    (response) =>
      response.url().endsWith('/api/household') && response.request().method() === 'DELETE',
  );
  await household.privacy.confirm.click();
  expect((await erased).status()).toBe(204);
  await expect(welcome.deleted).toBeVisible();
  expect(await drafts()).toEqual([]);
  expect(await context.cookies()).toEqual([]);
  await page.reload();
  await expect(welcome.findEvents).toBeVisible();
  await expect(welcome.deleted).toHaveCount(0);
  expect([...origins]).toEqual([baseURL]);
});

test('adds ten children and revisits an earlier answer to remove later children', async ({
  welcome,
  setup,
  household,
  page,
}, info) => {
  const verifySetup = observeSetup(page);
  await page.setViewportSize({ width: 1024, height: 800 });
  await page.emulateMedia({ colorScheme: 'dark' });
  await welcome.open();
  await welcome.start();
  await setup.answer.fill('Sam');
  await setup.chooseRadio('Me and my kids');
  await expect(page).toHaveURL('/setup/children');
  for (let i = 1; i <= 10; i++) {
    if (i > 1) await setup.addChild.click();
    await expect(setup.childCards).toHaveCount(i);
    await expect(setup.personName).toHaveValue('');
    await setup.personName.fill('Kid' + i);
    await expect(setup.years).toHaveAccessibleName('How old is Kid' + i + '?');
    await setup.years.fill(String(i));
    await expect(setup.interests('What Kid' + i + ' enjoys')).toBeVisible();
    if (i === 1) {
      await expect(setup.sections.filter({ hasText: 'Children' })).toHaveAttribute(
        'aria-current',
        'step',
      );
      await page.screenshot({ path: info.outputPath('interests.png') });
      expect(await setup.accessibilityIssues()).toEqual([]);
    }
    await setup.toggle('Swimming');
  }
  await expect(setup.addChild).toBeDisabled();
  await expect(setup.text('You can add up to 10 children.')).toBeVisible();
  await setup.next();
  await expect(page).toHaveURL('/setup/faith');
  await setup.previous.click();
  await expect(page).toHaveURL('/setup/children');
  await page.reload();
  await expect(setup.childCards).toHaveCount(10);
  await expect(setup.personName).toHaveValue('Kid10');
  for (let i = 10; i > 1; i--) {
    if (i < 10) await setup.childCards.last().click();
    await setup.removeChild('Kid' + i).click();
    await expect(setup.childCards).toHaveCount(i - 1);
    await expect(setup.personName).toHaveValue('Kid1');
  }
  await expect(setup.option('Swimming')).toHaveAttribute('aria-pressed', 'true');
  await setup.next();
  await expect(page).toHaveURL('/setup/faith');
  await setup.open('child2-name');
  await expect(page).toHaveURL('/setup/faith');
  await setup.skipQuestion();
  await setup.enter('Montréal');
  await expect(page).toHaveURL('/setup/driving');
  await setup.radio('None').check();
  await expect(setup.slider()).toHaveValue('25');
  await setup.next();
  await setup.noPlans.click();
  await expect(page).toHaveURL('/today');
  verifySetup(['children']);
  await welcome.open();
  await expect(page).toHaveURL('/today');
  await household.nav.tab('Household').click();
  await expect(household.row('Children Kid1, 1')).toBeVisible();
  await setup.open('name');
  await expect(page).toHaveURL('/today');
  await setup.open('about');
  await expect(page).toHaveURL('/setup/about');
  await expect(setup.answer).toHaveValue('Sam');
  await expect(setup.radio('Me and my kids')).toBeChecked();
  await setup.enter('Avery');
  await expect(page).toHaveURL('/setup/children');
  await expect(setup.personName).toHaveValue('Kid1');
  await expect(setup.years).toHaveValue('1');
  await expect(setup.option('Swimming')).toHaveAttribute('aria-pressed', 'true');
  await welcome.open();
  await welcome.startOver.click();
  await expect(setup.answer).toHaveValue('');
});

for (const home of ['Just me', 'Me and a partner']) {
  test('setup with ' + home + ' never asks for children', async ({ setup, page, welcome }) => {
    const verifySetup = observeSetup(page);
    await welcome.open();
    await welcome.start();
    await setup.firstName.fill('Maya');
    await setup.chooseRadio(home);
    if (home === 'Me and a partner') {
      await expect(page).toHaveURL('/setup/partner');
      await welcome.open();
      await expect(welcome.stoppedAt('Tell us about your partner')).toBeVisible();
      await welcome.resume();
      await setup.personName.fill('Luca');
      await setup.older.click();
      await setup.next();
    }
    await expect(page).toHaveURL('/setup/faith');
    await setup.previous.click();
    if (home === 'Me and a partner') {
      await expect(setup.personName).toHaveValue('Luca');
      await expect(setup.years).toHaveValue('18');
      await expect(setup.pressed).toHaveCount(0);
      await setup.previous.click();
    }
    await expect(setup.firstName).toHaveValue('Maya');
    await expect(setup.radio(home)).toBeChecked();
    await setup.next();
    if (home === 'Me and a partner') await setup.next();
    await expect(page).toHaveURL('/setup/faith');
    await setup.skipQuestion();
    await setup.enter('Ottawa');
    await expect(page).toHaveURL('/setup/driving');
    await setup.next();
    await setup.noPlans.click();
    await expect(page).toHaveURL('/today');
    verifySetup(home === 'Me and a partner' ? ['partner'] : []);
  });
}

test('edits a saved plan from the setup pane and reopens it after Finish', async ({
  page,
  setup,
  welcome,
  today,
  plans,
}) => {
  await page.setViewportSize({ width: 1200, height: 900 });
  const verifySetup = observeSetup(page);
  await welcome.open();
  await welcome.start();
  await setup.firstName.fill('Maya');
  await setup.chooseRadio('Just me');
  await setup.skipQuestion();
  await setup.enter('Ottawa');
  await setup.waitFor('driving');
  await setup.next();
  await setup.waitFor('commitments');
  const editor = setup.plans;
  await expect(editor.pane('Add a plan')).toBeVisible();
  await editor.addPlan({ name: 'Choir', day: 'Friday', where: 'Ottawa' });
  await expect(editor.note).toHaveText('1 plan saved');
  await editor.addPlan({ name: 'Yoga', day: 'Monday' });
  await expect(editor.note).toHaveText('2 plans saved');
  await page.reload();
  await expect(editor.titles).toHaveText(['Yoga', 'Choir']);
  await editor.change('Yoga');
  await editor.removeInPane('Yoga').click();
  await expect(editor.note).toHaveText('1 plan saved');
  await editor.change('Choir');
  await editor.activity.fill('Unsaved');
  await editor.cancel.click();
  await editor.change('Choir');
  await editor.fill({ name: 'Singing', end: '09:00' });
  await editor.save.click();
  await expect(setup.alert).toHaveText(
    'Enter an activity, weekday and an end time after the start.',
  );
  await expect(setup.alert).toBeFocused();
  await editor.until.fill('11:30');
  await editor.save.click();
  await expect(editor.plan('Singing')).toBeVisible();
  await expect(editor.activity).toBeFocused();
  await setup.previous.click();
  await setup.waitFor('driving');
  await setup.next();
  await expect(editor.titles).toHaveText(['Singing']);
  await setup.finish.click();
  await expect(page).toHaveURL(today.path);
  await expect(today.status).toContainText("You're all set, Maya. Here's today.");
  verifySetup([]);
  await today.ok.click();
  await today.nav.tab('Plans').click();
  await expect(plans.editor.titles).toHaveText(['Singing']);
  await plans.editor.change('Singing');
  await expect(plans.editor.sheet).toHaveAccessibleName('Change plan');
  await expect(plans.editor.who('Maya')).toBeChecked();
  await expect(plans.editor.every).toHaveValue('Friday');
  await expect(plans.editor.where).toHaveValue('Ottawa');
  await expect(plans.editor.until).toHaveValue('11:30');
});
