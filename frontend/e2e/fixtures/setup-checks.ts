import { expect, test } from './pages';
import { measureContrast } from './contrast';
import { expectFullTargets } from './targets';
import type { SetupPage } from '../pages/setup';
import type { Group } from './setup-navigation';

/** Check the rendered state before moving to the next action or releasing the request. */
export function checkGroup(setup: SetupPage, group: Group) {
  const { page } = setup;
  return async (state: string, targets: string[] = []) =>
    test.step(group + ' ' + state, async () => {
      await expect(setup.current).toBeVisible();
      const label = group + ' ' + state;
      const { checked, faint } = await measureContrast(page, { icons: true, largeText: 4.5 });
      expect.soft(checked.length, label).toBeGreaterThan(0);
      expect.soft(faint, label).toEqual([]);
      expect.soft(await setup.accessibilityIssues(), label).toEqual([]);
      if (state === 'saved') {
        expect.soft(checked, label).toContain('arrow-left');
        if (group === 'children' || group === 'partner') {
          for (const control of [setup.younger, setup.older]) {
            const box = (await control.boundingBox())!;
            expect.soft([box.width, box.height], label).toEqual([44, 46]);
          }
        }
      }
      if (process.env['SETUP_NAV_REVIEW'] && ['saved', 'errors', 'edit'].includes(state)) {
        const width = page.viewportSize()!.width;
        const theme = await setup.colourScheme();
        await page.screenshot({
          path: '../.cache/navigation-' + group + '-' + state + '-' + width + '-' + theme + '.png',
          animations: 'disabled',
        });
      }
      if (targets.length) await expectFullTargets(setup, label, targets);
    });
}

export const problem = {
  about: { name: ['Enter just a first name.'], home: ["Choose who's at home."] },
  partner: {
    'partner.name': ['Enter just a first name.'],
    'partner.age': ['Enter an age from 18 to 120.'],
  },
  children: {
    'children[1].age': ['Enter an age from 0 to 17.'],
    'children[0].name': ['Enter just a first name.'],
  },
  faith: { faith: ['Choose an option.'] },
  location: { location: ['Try a supported city, postal code or device location.'] },
  driving: { cars: ['Choose an option.'], minutes: ['Choose an option.'] },
};
