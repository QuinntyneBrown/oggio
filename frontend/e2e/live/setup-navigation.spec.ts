// Acceptance Test
// Traces to: L2-009, L2-225, L2-231
// Description: Walk forward and back on every household path against the real API and saved answers.
import { expect, test } from '../fixtures/pages';
import { expectProgress, paths, type Group } from '../fixtures/setup-navigation';

// These journeys open their own households, so they count against their own address (L2-092).
test.use({ reducedMotion: 'reduce', extraHTTPHeaders: { 'X-Forwarded-For': '192.0.2.80' } });

for (const { home, people } of paths) {
  test(`Continue and Back keep the visible groups and answers for ${home}`, async ({
    welcome,
    setup,
    page,
  }) => {
    const writes: string[] = [];
    page.on('request', (r) => {
      const path = new URL(r.url()).pathname;
      if (path.startsWith('/api/steps/') && r.method() === 'PUT')
        writes.push(path.split('/').at(-1)!);
    });
    await welcome.open();
    await welcome.start();
    await expectProgress(setup, 'about', []);
    await setup.firstName.fill('Maya');
    await setup.chooseRadio(home);
    for (const group of people) {
      await expectProgress(setup, group, people);
      await setup.personName.fill(group === 'partner' ? 'Luca' : 'Leo');
      await setup.years.fill(group === 'partner' ? '38' : '8');
      await setup.choose('Swimming');
    }
    await expectProgress(setup, 'faith', people);
    await setup.chooseRadio('Catholic');
    await expectProgress(setup, 'location', people);
    await setup.enter('Toronto');
    await expectProgress(setup, 'driving', people);
    await setup.slider().press('ArrowRight');
    await setup.chooseRadio('One');
    await expectProgress(setup, 'commitments', people);
    await expect(setup.noPlans).toBeEnabled();
    const saved: Group[] = ['about', ...people, 'faith', 'location', 'driving'];
    expect(writes).toEqual(saved);
    for (const group of [...saved].reverse()) {
      await setup.previous.press('Enter');
      await expectProgress(setup, group, people);
      if (group === 'driving') {
        await expect(setup.radio('One')).toBeChecked();
        await expect(setup.slider()).toHaveValue('30');
      } else if (group === 'location') {
        await expect(setup.place).toHaveAttribute('placeholder', 'Saved location');
      } else if (group === 'faith') {
        await expect(setup.radio('Catholic')).toBeChecked();
      } else if (group === 'about') {
        await expect(setup.firstName).toHaveValue('Maya');
        await expect(setup.radio(home)).toBeChecked();
      } else {
        await expect(setup.personName).toHaveValue(group === 'partner' ? 'Luca' : 'Leo');
        await expect(setup.years).toHaveValue(group === 'partner' ? '38' : '8');
        await expect(setup.option('Swimming')).toHaveAttribute('aria-pressed', 'true');
      }
    }
    await setup.previous.press('Enter');
    await expect(welcome.welcomeBack('Maya')).toBeVisible();
    expect(writes).toEqual(saved);
  });
}

test('the next panel follows a change of household in either direction', async ({
  welcome,
  setup,
  page,
}) => {
  await welcome.open();
  await welcome.start();
  await setup.firstName.fill('Maya');
  await setup.chooseRadio('Just me');
  await expectProgress(setup, 'faith', []);
  await setup.previous.click();
  await expect(page).toHaveURL('/setup/about');
  await setup.chooseRadio('Me, a partner and kids');
  await expectProgress(setup, 'partner', ['partner', 'children']);
  await setup.previous.click();
  await expect(page).toHaveURL('/setup/about');
  await setup.chooseRadio('Me and my kids');
  await expectProgress(setup, 'children', ['children']);
});

test('Skip clears a saved choice and returns at the top after a phone reload', async ({
  welcome,
  setup,
  page,
}) => {
  await page.setViewportSize({ width: 360, height: 520 });
  await welcome.open();
  await welcome.start();
  await setup.firstName.fill('Maya');
  await setup.chooseRadio('Just me');
  await setup.chooseRadio('Catholic');
  await expect(setup.place).toBeVisible();
  await setup.previous.press('Enter');
  await expect(setup.radio('Catholic')).toBeChecked();
  await setup.scrollTo('bottom');
  expect(await setup.scrollOffset()).toBeGreaterThan(0);
  const request = page.waitForRequest('**/api/steps/faith');
  await setup.skip.press('Enter');
  expect((await request).postDataJSON()).toEqual({ faith: null });
  await expect(setup.question('Where do you live?')).toBeFocused();
  expect(await setup.scrollOffset()).toBe(0);
  await page.reload();
  await expect(setup.place).toBeVisible();
  await setup.previous.press('Enter');
  await expect(setup.question('Does your family follow a faith?')).toBeFocused();
  expect(await setup.scrollOffset()).toBe(0);
  for (const option of await setup.radios.all()) await expect(option).not.toBeChecked();
});
