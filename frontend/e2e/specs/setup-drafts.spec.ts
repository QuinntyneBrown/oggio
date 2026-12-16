// Acceptance Test
// Traces to: L2-006, L2-007, L2-008
// Description: Unsent people and travel choices belong to this tab until a group is saved or removed.
import type { Page } from '@playwright/test';
import { expect, test } from '../fixtures/pages';
import { peopleSetup } from '../fixtures/setup-people';
import { drivingSetup } from '../fixtures/setup-driving';

async function draft(page: Page, group: string) {
  return page.evaluate((key) => sessionStorage.getItem('draft.' + key), group);
}

async function proof(page: Page, group: string) {
  if (process.env['DRAFT_REVIEW']) {
    await page.screenshot({ path: '../.cache/a06-' + group + '.png', animations: 'disabled' });
  }
}

for (const width of [320, 1280]) {
  test.describe('drafts at ' + width, () => {
    test.use({
      viewport: { width, height: width === 320 ? 790 : 920 },
      colorScheme: width === 320 ? 'light' : 'dark',
    });
    test('a partner can return mid-entry with edited chips and the exact age', async ({
      page,
      setup,
    }) => {
      const writes = await peopleSetup(page, 'partner', {
        'partner-name': ['Luca'],
        'partner-age': ['35'],
        'partner-interests': ['Science'],
      });
      await setup.open('partner');
      await setup.personName.fill('Sam');
      await setup.years.fill('3');
      await page.reload();
      await expect(setup.years).toHaveValue('3');
      await expect(setup.personName).toHaveValue('Sam');
      await setup.years.fill('37');
      await setup.older.press('Enter');
      await setup.toggle('Science');
      await setup.toggle('Live music');
      await setup.toggle('Cooking');
      await setup.previous.press('Enter');
      await setup.waitFor('about');
      await setup.open('partner');
      await page.reload();
      await expect(setup.years).toHaveValue('38');
      await expect(setup.personName).toHaveValue('Sam');
      await expect(setup.pressed).toHaveText(['Live music', 'Cooking']);
      await expect(setup.option('Science')).toHaveAttribute('aria-pressed', 'false');
      expect(writes).toEqual([]);
      expect(await draft(page, 'partner')).toBeTruthy();
      expect(await setup.accessibilityIssues()).toEqual([]);
      await proof(page, 'partner-' + width);
      await setup.continue.press('Enter');
      await setup.waitFor('faith');
      expect(writes).toEqual([
        {
          key: 'PUT /api/steps/partner',
          body: { name: 'Sam', age: 38, interests: ['Live music', 'Cooking'] },
        },
      ]);
      expect(await draft(page, 'partner')).toBeNull();
    });

    test('the same sibling reopens with both cards intact, including no card open', async ({
      page,
      setup,
    }) => {
      const writes = await peopleSetup(page, 'children');
      await setup.open('children');
      await setup.personName.fill('Leo');
      await setup.years.fill('8');
      await setup.toggle('Science');
      await setup.addChild.press('Enter');
      await expect(setup.personName).toHaveValue('');
      await setup.personName.fill('Ada');
      await setup.toggle('Swimming');
      await setup.childCards.first().press('Enter');
      await page.reload();
      await expect(setup.childCards).toHaveCount(2);
      await expect(setup.childCards.first()).toHaveAttribute('aria-expanded', 'true');
      await expect(setup.childCards.last()).toHaveAttribute('aria-expanded', 'false');
      await expect(setup.personName).toHaveValue('Leo');
      await expect(setup.years).toHaveValue('8');
      await expect(setup.pressed).toHaveText(['Science']);
      expect(await setup.accessibilityIssues()).toEqual([]);
      await proof(page, 'children-' + width);
      await setup.childCards.first().press('Enter');
      await page.reload();
      await expect(setup.childCards).toHaveCount(2);
      await expect(setup.personName).toHaveCount(0);
      await setup.childCards.last().press('Enter');
      await expect(setup.personName).toHaveValue('Ada');
      await expect(setup.pressed).toHaveText(['Swimming']);
      expect(await draft(page, 'children')).toBeTruthy();
      expect(writes).toEqual([]);
      await setup.continue.press('Enter');
      await setup.waitFor('faith');
      expect(writes).toEqual([
        {
          key: 'PUT /api/steps/children',
          body: {
            children: [
              { name: 'Leo', age: 8, interests: ['Science'] },
              { name: 'Ada', age: 0, interests: ['Swimming'] },
            ],
          },
        },
      ]);
      expect(await draft(page, 'children')).toBeNull();
    });

    test('a changed car count and slider restore together without a server write', async ({
      page,
      setup,
    }) => {
      const writes = await drivingSetup(page, 'One', 25);
      await page.route('**/api/commitments', (r) => r.fulfill({ json: [] }));
      await setup.open('driving');
      await setup.radio('None').check();
      await setup.slider().press('End');
      await setup.slider().press('ArrowLeft');
      await page.reload();
      await expect(setup.radio('None')).toBeChecked();
      await expect(setup.slider()).toHaveValue('55');
      await expect(setup.travelValue).toHaveText('55 min');
      expect(await draft(page, 'driving')).toBeTruthy();
      expect(writes).toEqual([]);
      expect(await setup.accessibilityIssues()).toEqual([]);
      await proof(page, 'driving-' + width);
      await setup.continue.press('Enter');
      await setup.waitFor('commitments');
      expect(writes).toEqual([{ path: '/api/steps/driving', body: { cars: 0, minutes: 55 } }]);
      expect(await draft(page, 'driving')).toBeNull();
    });
  });
}

test('a damaged draft cannot replace saved answers or interrupt setup', async ({ page, setup }) => {
  const writes = await peopleSetup(page, 'partner', {
    'partner-name': ['Luca'],
    'partner-age': ['38'],
    'partner-interests': ['Books'],
  });
  await setup.open('partner');
  for (const raw of ['{', '{"name":"Other","age":{},"interests":false}']) {
    await page.evaluate((value) => sessionStorage.setItem('draft.partner', value), raw);
    await page.reload();
    await expect(setup.personName).toHaveValue('Luca');
    await expect(setup.years).toHaveValue('38');
    await expect(setup.pressed).toHaveText(['Books']);
    expect(await draft(page, 'partner')).toBeNull();
  }
  expect(writes).toEqual([]);
});

test('the draft is present even if navigation starts in the car change handler', async ({
  page,
  setup,
}) => {
  const writes = await drivingSetup(page, 'One', 25);
  await setup.open('driving');
  const draftAtClick = await setup.radio('None').evaluate((radio) => {
    (radio as HTMLInputElement).click();
    return sessionStorage.getItem('draft.driving');
  });
  expect(JSON.parse(draftAtClick ?? 'null')).toEqual({ cars: 0, minutes: 25 });
  await page.reload();
  await expect(setup.radio('None')).toBeChecked();
  expect(writes).toEqual([]);
});

test('adding and collapsing a child both take effect before the next paint', async ({
  page,
  setup,
}) => {
  const writes = await peopleSetup(page, 'children');
  await setup.open('children');
  await setup.personName.fill('Leo');
  const added = await setup.addChild.evaluate((button) => {
    (button as HTMLButtonElement).click();
    return sessionStorage.getItem('draft.children');
  });
  expect(JSON.parse(added ?? 'null')).toMatchObject({
    expanded: 1,
    children: [{ name: 'Leo' }, { name: '' }],
  });
  await setup.personName.fill('Ada');
  const collapsed = await setup.childCards.last().evaluate((button) => {
    (button as HTMLButtonElement).click();
    return sessionStorage.getItem('draft.children');
  });
  expect(JSON.parse(collapsed ?? 'null')).toMatchObject({
    expanded: -1,
    children: [{ name: 'Leo' }, { name: 'Ada' }],
  });
  await page.reload();
  await expect(setup.childCards).toHaveCount(2);
  await expect(setup.personName).toHaveCount(0);
  expect(writes).toEqual([]);
});

for (const group of ['partner', 'children'] as const) {
  test(group + ' name reaches the draft in the same input event', async ({ page, setup }) => {
    const writes = await peopleSetup(page, group, {
      [group === 'partner' ? 'partner-name' : 'child1-name']: ['Lee'],
    });
    await setup.open(group);
    const draftAtInput = await setup.personName.evaluate((control, groupKey) => {
      const field = control as HTMLInputElement;
      field.value = 'Leena';
      field.dispatchEvent(new Event('input', { bubbles: true }));
      return sessionStorage.getItem('draft.' + groupKey);
    }, group);
    expect(JSON.parse(draftAtInput ?? 'null')).toMatchObject(
      group === 'partner' ? { name: 'Leena' } : { children: [{ name: 'Leena' }] },
    );
    await page.reload();
    await expect(setup.personName).toHaveValue('Leena');
    expect(writes).toEqual([]);
  });
}
