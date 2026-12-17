// Acceptance Test
// Traces to: L2-002, L2-003, L2-006, L2-007, L2-008, L2-009, L2-023
// Description: Restore partial answers, return to the saved question or discard setup.
import { expect, test } from '../fixtures/app';
import { resumeSetup } from '../fixtures/household';

test('keeps a draft, resumes the next step and restores earlier answers', async ({
  welcome,
  setup,
  page,
}) => {
  await welcome.open();
  await welcome.start();
  await setup.answer.fill('Ada');
  await setup.radio('Just me').check();
  await page.reload();
  await expect(setup.answer).toHaveValue('Ada');
  await expect(setup.radio('Just me')).toBeChecked();
  await setup.previous.click();
  await expect(welcome.welcomeBack()).toBeVisible();
  await expect(welcome.stoppedAt('First, who’s this for?')).toBeVisible();
  await welcome.resume();
  await expect(page).toHaveURL('/setup/about');
  await expect(setup.answer).toHaveValue('Ada');
  await expect(setup.radio('Just me')).toBeChecked();
  await setup.next();
  await expect(page).toHaveURL('/setup/faith');
  expect(await page.evaluate(() => sessionStorage.getItem('draft.about'))).toBeNull();
  await welcome.open();
  await expect(welcome.welcomeBack('Ada')).toBeVisible();
  await expect(welcome.stoppedAt('Does your family follow a faith?')).toBeVisible();
  expect(await welcome.accessibilityIssues()).toEqual([]);
  await welcome.resume();
  await expect(page).toHaveURL('/setup/faith');
  await setup.previous.click();
  await expect(page).toHaveURL('/setup/about');
  await expect(setup.answer).toHaveValue('Ada');
  await expect(setup.radio('Just me')).toBeChecked();
});

test('redirects unreachable questions and resumes on faith with walking defaults', async ({
  welcome,
  setup,
  page,
}) => {
  await welcome.open();
  await welcome.start();
  await setup.answer.fill('Maya');
  await setup.chooseRadio('Just me');
  await expect(page).toHaveURL('/setup/faith');
  await setup.open('cars');
  await expect(page).toHaveURL('/setup/faith');
  await welcome.open();
  await expect(welcome.welcomeBack('Maya')).toBeVisible();
  await expect(welcome.stoppedAt('Does your family follow a faith?')).toBeVisible();
  await welcome.resume();
  await setup.skipQuestion();
  await setup.enter('Toronto');
  await setup.radio('None').check();
  await expect(setup.slider("Furthest you'll travel")).toHaveValue('25');
  await expect(
    setup.text("We'll stick to places you can walk to or reach by bus within 25 minutes."),
  ).toBeVisible();
  await expect(setup.progress).toHaveAttribute('aria-valuenow', String(400 / 6));
  await setup.next();
  await expect(setup.progress).toHaveAttribute('aria-valuenow', String(500 / 6));
  await setup.previous.click();
  await expect(setup.slider()).toHaveValue('25');
});

test('starts over with a new household and removes only Oggio drafts', async ({
  welcome,
  setup,
  page,
}) => {
  await welcome.open();
  await welcome.start();
  await setup.answer.fill('Maya');
  await setup.radio('Me and a partner').check();
  await page.evaluate(() => {
    sessionStorage.setItem('draft.name', '["Lou"]');
    sessionStorage.setItem('draft.edit.home', '[]');
    sessionStorage.setItem('keep', 'true');
  });
  await welcome.open();
  await welcome.startOver.click();
  await expect(page).toHaveURL('/setup/about');
  await expect(setup.answer).toHaveValue('');
  await expect(setup.radio('Me and a partner')).not.toBeChecked();
  expect(await page.evaluate(() => Object.keys(sessionStorage))).toEqual(['keep']);
});

for (const [key, question] of [
  ['about', 'First, who’s this for?'],
  ['partner', 'Tell us about your partner'],
  ['children', 'And the children?'],
  ['faith', 'Does your family follow a faith?'],
  ['location', 'Where do you live?'],
  ['driving', 'How do you get about?'],
  ['commitments', 'Anything you do every week?'],
]) {
  test('Welcome names the next group and resumes ' + key, async ({ page, welcome, setup }) => {
    const writes: string[] = [];
    page.on('request', (request) => {
      if (['PUT', 'POST', 'DELETE'].includes(request.method())) writes.push(request.url());
    });
    await resumeSetup(page, key);
    await welcome.open();
    const heading = welcome.welcomeBack(key === 'about' ? undefined : 'Maya');
    const line = welcome.stoppedAt(question);
    await expect(heading).toBeVisible();
    await expect(line).toHaveText('You stopped at “' + question + '”');
    await expect(welcome.startOver).toBeVisible();
    await expect(welcome.carryOn).toBeVisible();
    const top = (await line.boundingBox())!;
    expect(top.y + top.height).toBeLessThanOrEqual((await welcome.featured.boundingBox())!.y);
    expect(await welcome.accessibilityIssues()).toEqual([]);
    await welcome.carryOn.press('Enter');
    await expect(page).toHaveURL('/setup/' + key);
    await expect(
      setup.question(key === 'about' ? "First, who's this for?" : question),
    ).toBeVisible();
    expect(writes).toEqual([]);
  });
}

test.describe('finished setup', () => {
  test.use({ complete: true });
  test('Welcome opens Today without reopening a form', async ({ page, welcome, today }) => {
    await welcome.open();
    await expect(page).toHaveURL(today.path);
    await expect(welcome.carryOn).toHaveCount(0);
  });
});
