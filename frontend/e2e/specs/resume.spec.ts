// Acceptance Test
// Traces to: L2-002, L2-003, L2-006, L2-007, L2-008, L2-009, L2-023
// Description: Restore partial answers, return to the saved question or discard setup.
import { expect, test } from '../fixtures/app';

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
  await expect(welcome.stoppedAt("First, who's this for?")).toBeVisible();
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
