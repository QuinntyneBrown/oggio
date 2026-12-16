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
