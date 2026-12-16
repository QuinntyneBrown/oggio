// Acceptance Test
// Traces to: L2-225, L2-226, L2-231
// Description: See every answer and action in a saved household at narrow widths and zoom.
import { expect, test } from '../fixtures/pages';
import {
  appearances,
  expectReflow,
  expectReadable,
  reflowSizes,
  setView,
} from '../fixtures/reflow';
import { groups, restoreGroup } from '../fixtures/saved-setup';

for (const size of reflowSizes)
  for (const appearance of appearances) {
    test('all saved groups at ' + size.name + ' in ' + appearance.name, async ({ page, setup }) => {
      test.setTimeout(60_000);
      await setView(page, size, appearance);
      for (const group of groups) {
        await test.step(group, async () => {
          await restoreGroup(setup, group);
          await expectReflow(setup, group, {
            Back: setup.previous,
            Fields: setup.content.locator('button:enabled,input:enabled').filter({ visible: true }),
            ...(group === 'faith' ? { Skip: setup.skip } : {}),
            Primary: setup.primary,
          });
          await expectReadable(setup.current, group);
          expect(await setup.sidewaysOverflow(), group).toBe(0);
        });
      }
    });
  }
