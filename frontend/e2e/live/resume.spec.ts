// Acceptance Test
// Traces to: L2-002, L2-006, L2-007, L2-008, L2-230
// Description: Close a real tab, reopen the SQLite household, and distinguish saved answers from unsent changes.
import { expect, test } from '../fixtures/pages';
import { WelcomePage } from '../pages/welcome';
import { SetupPage } from '../pages/setup';

test('a new tab in the same browser resumes at the saved group without the unsent location', async ({
  welcome,
  setup,
  page,
  context,
}) => {
  const writes: [string, unknown][] = [];
  context.on('request', (request) => {
    const url = new URL(request.url());
    if (request.method() === 'PUT' && url.pathname.startsWith('/api/steps/')) {
      writes.push([url.pathname, request.postDataJSON()]);
    }
  });
  await welcome.open();
  await welcome.start();
  await setup.firstName.fill('Ma');
  await page.reload();
  await expect(setup.firstName).toHaveValue('Ma');
  await setup.firstName.fill('Maya');
  await setup.chooseRadio('Just me');
  await setup.waitFor('faith');
  await setup.radio('Catholic').check();
  await page.reload();
  await expect(setup.radio('Catholic')).toBeChecked();
  await setup.next();
  await setup.waitFor('location');
  await setup.place.fill('Ottawa');
  await page.reload();
  await expect(setup.place).toHaveValue('Ottawa');
  expect(
    await page.evaluate(() =>
      Object.keys(sessionStorage).filter((key) => key.startsWith('draft.')),
    ),
  ).toEqual(['draft.location']);
  await page.close();

  const tab = await context.newPage();
  const returned = new WelcomePage(tab);
  const form = new SetupPage(tab);
  await returned.open();
  await expect(returned.welcomeBack('Maya')).toBeVisible();
  await expect(returned.stoppedAt('Where do you live?')).toBeVisible();
  await returned.carryOn.press('Enter');
  await expect(tab).toHaveURL('/setup/location');
  await expect(form.place).toHaveValue('');
  await form.open('commitments');
  await expect(tab).toHaveURL('/setup/location');
  await form.previous.press('Enter');
  await expect(form.radio('Catholic')).toBeChecked();
  await form.previous.press('Enter');
  await expect(form.firstName).toHaveValue('Maya');
  await expect(form.radio('Just me')).toBeChecked();
  expect(writes).toEqual([
    ['/api/steps/about', { name: 'Maya', home: 'solo' }],
    ['/api/steps/faith', { faith: 'Catholic' }],
  ]);
  await form.open('location');
  await form.enter('Toronto');
  await form.waitFor('driving');
  await form.next();
  await form.noPlans.click();
  await expect(tab).toHaveURL('/today');
  await returned.open();
  await expect(tab).toHaveURL('/today');
  await form.open('about');
  await expect(form.firstName).toHaveValue('Maya');
  await expect(form.radio('Just me')).toBeChecked();
  await form.enter('Mia');
  await form.waitFor('faith');
  await expect(form.radio('Catholic')).toBeChecked();
});

test('a saved Household edit supersedes a setup draft without losing an unrelated draft', async ({
  page,
  setup,
  household,
}) => {
  const api = page.request;
  expect((await api.post('/api/household')).ok()).toBe(true);
  for (const [key, data] of Object.entries({
    about: { name: 'Maya', home: 'family' },
    partner: { name: 'Luca', age: 38, interests: ['Books'] },
    children: {
      children: [
        { name: 'Leo', age: 8, interests: ['Swimming'] },
        { name: 'Ada', age: 5, interests: ['Science'] },
      ],
    },
    faith: { faith: null },
    location: { place: 'Ottawa' },
    driving: { cars: 1, minutes: 25 },
    commitments: {},
  })) {
    expect((await api.put('/api/steps/' + key, { data })).ok(), key).toBe(true);
  }
  const drafts = () =>
    page.evaluate(() =>
      Object.keys(sessionStorage)
        .filter((key) => key.startsWith('draft.'))
        .sort(),
    );
  await setup.open('driving');
  await setup.radio('None').check();
  await setup.open('partner');
  await setup.personName.fill('Unsaved');
  await setup.open('children');
  await setup.childCards.first().press('Enter');
  await expect(setup.personName).toHaveValue('Leo');
  await setup.personName.fill('LeoDraft');
  expect(
    await page.evaluate(() => JSON.parse(sessionStorage.getItem('draft.children') ?? 'null')),
  ).toMatchObject({
    expanded: 0,
    children: [{ name: 'LeoDraft' }, { name: 'Ada' }],
  });
  expect(await drafts()).toEqual(['draft.children', 'draft.driving', 'draft.partner']);

  await page.goto('/household/edit/partner');
  await expect(household.edit.name).toHaveValue('Luca');
  await household.edit.name.fill('Sam');
  await household.edit.save.press('Enter');
  await expect(page).toHaveURL('/household');
  expect(await drafts()).toEqual(['draft.children', 'draft.driving']);
  await setup.open('partner');
  await expect(setup.personName).toHaveValue('Sam');
  await setup.personName.fill('Draft');
  await setup.open('about');
  await setup.chooseRadio('Me and my kids');
  await setup.waitFor('children');
  await expect(setup.personName).toHaveValue('LeoDraft');
  expect(await drafts()).toEqual(['draft.children', 'draft.driving']);
  await setup.removeChild('LeoDraft').click();
  await expect(setup.personName).toHaveValue('Ada');
  await setup.personName.fill('Eva');
  await page.reload();
  await expect(setup.childCards).toHaveCount(1);
  await expect(setup.personName).toHaveValue('Eva');
  await expect(setup.years).toHaveValue('5');
  await expect(setup.pressed).toHaveText(['Science']);
  const request = page.waitForRequest(
    (r) => r.method() === 'PUT' && r.url().endsWith('/api/steps/children'),
  );
  await setup.next();
  await setup.waitFor('faith');
  expect((await request).postDataJSON()).toEqual({
    children: [{ name: 'Eva', age: 5, interests: ['Science'], previousIndex: 2 }],
  });
  expect(await drafts()).toEqual(['draft.driving']);
  await setup.previous.press('Enter');
  await expect(setup.personName).toHaveValue('Eva');
  await setup.addChild.click();
  await expect(setup.personName).toBeFocused();
  await expect(setup.personName).toHaveValue('');
  await setup.personName.fill('New');
  await setup.previous.press('Enter');
  await setup.waitFor('about');
  await setup.chooseRadio('Just me');
  await setup.waitFor('faith');
  expect(await drafts()).toEqual(['draft.driving']);
  await setup.skipQuestion();
  await setup.waitFor('location');
  await setup.next();
  await setup.waitFor('driving');
  await expect(setup.radio('None')).toBeChecked();
  await setup.next();
  await setup.waitFor('commitments');
  expect(await drafts()).toEqual([]);
  await setup.noPlans.click();
  await expect(page).toHaveURL('/today');
  await page.goto('/household');
  await expect(household.row('You Maya')).toBeVisible();
  await expect(household.answers).not.toContainText(/Sam|Unsaved|Leo|Eva|Ada|Partner|Children/);
});
