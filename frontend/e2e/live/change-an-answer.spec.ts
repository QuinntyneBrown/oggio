// Acceptance Test
// Traces to: L2-007, L2-064, L2-065, L2-229, L2-230
// Description: Change a finished household across reloads with a real cookie, API and local database.
import type { Day, Household } from '@oggio/api';
import { expect, test } from '../fixtures/pages';

test('adds both missing groups, edits saved answers and then removes those people', async ({
  page,
  household,
}) => {
  const api = page.request;
  expect((await api.post('/api/household')).ok()).toBe(true);
  for (const [key, data] of Object.entries({
    about: { name: 'Maya', home: 'solo' },
    faith: { faith: null },
    location: { place: 'Ottawa' },
    driving: { cars: 1, minutes: 25 },
    commitments: {},
  })) {
    expect((await api.put('/api/steps/' + key, { data })).ok(), key).toBe(true);
  }
  async function today(): Promise<Day> {
    const response = await api.get('/api/today');
    expect(response.ok()).toBe(true);
    return response.json();
  }
  async function stored(): Promise<Household> {
    const response = await api.get('/api/household');
    expect(response.ok()).toBe(true);
    return response.json();
  }
  const before = await today();
  await household.open();
  const edit = household.edit;
  await household.row('You Maya').click();
  await edit.yourName.fill('Nora');
  await edit.radio('Me, a partner and kids').check();
  await edit.save.click();
  await expect(page).toHaveURL('/household/edit/partner');
  expect(await stored()).toMatchObject({ next: 'partner', returnToHousehold: true });
  await page.reload();
  await edit.name.fill('Luca');
  await edit.age.fill('38');
  await edit.button('Live music').click();
  await edit.save.click();
  await expect(page).toHaveURL('/household/edit/children');
  expect(await stored()).toMatchObject({ next: 'children', returnToHousehold: true });
  await edit.up.click();
  await expect(household.row('Children Not set')).toBeVisible();
  await page.goto('/today');
  await expect(page).toHaveURL('/household/edit/children');
  await edit.name.fill('Leo');
  await edit.age.fill('8');
  await edit.button('Swimming').click();
  await edit.save.click();
  await expect(household.saved).toBeVisible();
  await household.ok.click();
  await page.reload();
  await expect(household.row('You Nora')).toBeVisible();
  await expect(household.row('Children Leo, 8')).toBeVisible();
  await household.row('Partner Luca, 38 · Live music').click();
  await edit.name.fill('Alex');
  await edit.button('One year older').click();
  await edit.button('Live music').click();
  await edit.save.click();
  await expect(household.row('Partner Alex, 39')).toBeVisible();
  await household.ok.click();
  await household.row('Children Leo, 8').click();
  await edit.link('Edit Leo’s name').click();
  await edit.name.fill('Sam');
  await edit.button('Save').click();
  await expect(household.row('Children Sam, 8')).toBeVisible();
  await household.ok.click();
  await household.row('Getting about One car · up to 25 min').click();
  await edit.radio('None').check();
  await edit.distance.press('ArrowLeft');
  await edit.save.click();
  await expect(household.row('Getting about No car · up to 20 min')).toBeVisible();
  await household.ok.click();
  await page.reload();
  await expect(household.row('Getting about No car · up to 20 min')).toBeVisible();
  const changed = await stored();
  expect(changed.next).toBeNull();
  expect(changed.steps.find((step) => step.key === 'child1-interests')?.values).toEqual([
    'Swimming',
  ]);
  expect(changed.steps.find((step) => step.key === 'partner-interests')?.values).toEqual([]);
  expect((await today()).picks).toEqual(before.picks);
  await household.row('You Nora').click();
  await edit.radio('Just me').check();
  await edit.save.click();
  await expect(household.saved).toBeVisible();
  await page.reload();
  await expect(household.rows).toHaveCount(4);
  expect((await stored()).steps.some((step) => /^(partner-|child\d+-)/.test(step.key))).toBe(false);
});
