import { expect } from '@playwright/test';
import { household } from './household';
import { swimming } from './plans';
import type { Group } from './setup-navigation';
import type { SetupPage } from '../pages/setup';

export const groups: Group[] = [
  'about',
  'partner',
  'children',
  'faith',
  'location',
  'driving',
  'commitments',
];

/** Restore the chosen group including previous answers on a family of four. */
export async function restoreGroup(setup: SetupPage, group: Group) {
  const { page } = setup;
  await page.route(
    '**/api/household',
    (route) => route.fulfill({ json: { ...household(), next: group } }),
    { times: 1 },
  );
  if (group === 'commitments')
    await page.route('**/api/commitments', (route) => route.fulfill({ json: [swimming] }));
  await setup.open(group);
  await expect(setup.current).toBeFocused();
  if (group === 'commitments') await expect(setup.finish).toBeEnabled();
  await page.evaluate(async () => {
    await document.fonts.ready;
  });
}
