// Acceptance Test
// Traces to: L2-032, L2-035, L2-037, L2-038, L2-080, L2-085, L2-086, L2-236, L2-237
// Description: Today stays usable and accessible in every state at 320 px and 200% zoom in each theme.
import { expect, test } from '../fixtures/pages';
import {
  appearances,
  expectReadable,
  expectReflow,
  reflowSizes,
  setView,
} from '../fixtures/reflow';
import { openToday, type TodayState } from '../fixtures/today';

/** Each state, what shows that it has arrived, and the words that must not be covered. */
const states: [TodayState, RegExp][] = [
  ['default', /(One|Two) good thing/],
  ['one', /One good thing/],
  ['edge', /One good thing/],
  ['loading', /Checking this morning/],
  ['error', /We couldn’t check today’s plans/],
  ['empty', /Nothing worth going out for today/],
  ['rephrasing', /(One|Two) good thing/],
  ['rephrased', /Reworded on this device/],
  ['success', /all set/],
  ['info', /Picks updated around your plans/],
  ['warning', /Local wording is unavailable/],
];

for (const size of reflowSizes) {
  for (const appearance of appearances) {
    test.describe(`${size.name} in ${appearance.name}`, () => {
      test.beforeEach(({ page }) => setView(page, size, appearance));
      const theme = appearance.name === 'Light' ? 'light' : 'dark';

      for (const [state, words] of states) {
        test(state, async ({ today, page }) => {
          await openToday(page, state);
          const lead = 'Animal tales storytime';
          // The reworded note is in the pick's ⋯ menu.
          if (state === 'rephrased') await today.openMenu(lead);
          const arrived = today.page.getByText(words).filter({ visible: true });
          await expect(arrived.first()).toBeVisible();
          await expectReadable(arrived.first(), state);
          // An open menu covers the strip below it, so close it before checking the page.
          const open = today.main.locator('button[aria-haspopup="menu"][aria-expanded="true"]');
          if (await open.count()) {
            await open.click();
            await expect(today.main.getByRole('menu')).toHaveCount(0);
          }
          expect(await today.colourScheme()).toBe(theme);
          // A message leaves after a while unless the pointer rests on it.
          if (state === 'info') await arrived.first().hover();
          // Keyboard use adds room to scroll the last link clear of a message.
          await page.keyboard.press('Tab');
          const buttons = today.main.getByRole('button', { disabled: false });
          const links = today.main.getByRole('link');
          await expectReflow(today, state, {
            ...((await buttons.count()) ? { 'each button': buttons } : {}),
            ...((await links.count()) ? { 'each link': links } : {}),
            'each tab': today.nav.tabs,
          });
          if (state !== 'rephrased') await expectReadable(arrived.first(), state);
          expect(await today.accessibilityIssues()).toEqual([]);
        });
      }
    });
  }
}
