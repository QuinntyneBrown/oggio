// Acceptance Test
// Traces to: L2-009, L2-225, L2-226, L2-231
// Description: Follow the group and its actions through each change in layout.
import { expect, test } from '../fixtures/pages';
import { groups, restoreGroup } from '../fixtures/saved-setup';
import type { Locator } from '@playwright/test';

test.use({ reducedMotion: 'reduce' });
const box = async (target: Locator) => (await target.boundingBox())!;

for (const group of groups) {
  test(
    group + ' keeps its header and footer in place as the answers scroll',
    async ({ setup, page }) => {
      await page.setViewportSize({ width: 320, height: 520 });
      await restoreGroup(setup, group);
      for (const width of [320, 575, 576, 767, 768, 991, 992, 1199, 1200, 1600]) {
        await test.step(width + 'px', async () => {
          const phone = width < 768;
          const split = width >= 992;
          const height = width === 991 ? 1300 : 520;
          await page.setViewportSize({ width, height });
          if (group === 'commitments')
            await expect(setup.plans.form).toBeVisible({ visible: width >= 1200 });
          await setup.scrollTo('top');
          const back = await box(setup.previous);
          const action = await box(setup.primary);
          const footer = await box(setup.footer);
          const title = await box(setup.current);
          const lead = await box(setup.lead);
          const body = await box(setup.body);
          const privacy = await box(setup.privacy.privacy);
          const margin = phone ? 20 : split ? 56 : 40;
          const start = split ? (await box(setup.aside)).width : 0;
          // One header row: Back first and Privacy last, each 8 px outside the text margin.
          expect(back.x).toBeCloseTo(start + margin - 8, 0);
          expect(privacy.x + privacy.width).toBeCloseTo(width - margin + 8, 0);
          expect([privacy.y, privacy.height]).toEqual([back.y, 44]);
          // The question, its lead and its answers share one left edge, and the answers take the block.
          for (const part of [title, lead, body]) expect(part.x).toBeCloseTo(start + margin, 0);
          expect(body.width).toBeCloseTo(Math.min(880, width - start - 2 * margin), 0);
          expect(title.width).toBeLessThanOrEqual(576);
          expect(lead.width).toBeLessThanOrEqual(576);
          expect(lead.y - title.y - title.height).toBeCloseTo(phone ? 8 : 12, 0);
          expect(body.y - lead.y - lead.height).toBeCloseTo(phone ? 24 : 36, 0);
          await expect(setup.lead).toHaveCSS('font-size', phone ? '15px' : '18px');
          expect(footer.y + footer.height).toBeCloseTo(height, 0);
          await expect(setup.footer).toHaveCSS('border-top-width', '1px');
          await expect(setup.footer).not.toContainText(/sign-in/i);
          await expect(setup.primary).toHaveText(group === 'commitments' ? 'Finish' : 'Continue');
          await expect(setup.footer.getByRole('button')).toHaveCount(group === 'faith' ? 2 : 1);
          await expect(setup.previous).toHaveText(phone ? '' : 'Back', { useInnerText: true });
          if (!split) {
            await expect(setup.wordmark).toBeHidden();
            const bar = await box(setup.progress);
            const count = await box(setup.fraction);
            expect(bar.x - back.x - back.width).toBeCloseTo(12, 0);
            expect(count.x - bar.x - bar.width).toBeCloseTo(12, 0);
            expect(privacy.x - count.x - count.width).toBeCloseTo(12, 0);
            expect(count.y).toBeLessThan(bar.y);
            expect(count.y + count.height).toBeGreaterThan(bar.y);
          } else {
            const aside = await box(setup.aside);
            expect(aside.width).toBeCloseTo(Math.min(width * 0.38, 520), 0);
            // The panel starts with the wordmark and the switch, and ends with the note and the count.
            for (const [left, right] of [
              [setup.wordmark, setup.appearance],
              [setup.note, setup.count],
            ]) {
              const [first, last] = [await box(left), await box(right)];
              expect(first.x).toBeCloseTo(56, 0);
              expect(last.x).toBeGreaterThanOrEqual(first.x + first.width);
              expect(last.x + last.width).toBeCloseTo(aside.width - 56, 0);
            }
            const [mark, modes] = [await box(setup.wordmark), await box(setup.appearance)];
            expect(mark.y + mark.height / 2).toBeCloseTo(modes.y + modes.height / 2, 0);
            await expect(setup.progress).toBeHidden();
            await expect(setup.fraction).toBeHidden();
            if (['driving', 'children', 'commitments'].includes(group))
              expect((await box(setup.workArea)).width).toBeCloseTo(body.width, 0);
            if (group === 'children')
              expect((await setup.childLayout()).beside).toBe(width >= 1200);
            if (group === 'commitments' && width >= 1200) {
              const list = await box(setup.plans.saved);
              expect((await box(setup.plans.activity)).x).toBeGreaterThan(list.x + list.width);
            }
          }
          if (phone) {
            expect([back.width, back.height, privacy.width]).toEqual([44, 44, 44]);
            expect(title.y).toBeLessThanOrEqual(76);
            expect([action.x, action.width]).toEqual([20, width - 40]);
          } else {
            expect(action.width).toBeGreaterThanOrEqual(220);
            expect(action.x + action.width).toBeCloseTo(body.x + body.width, 0);
          }
          if (group === 'faith') {
            const skip = await box(setup.skip);
            await expect(setup.skip).toHaveClass(/btn--ghost/);
            if (phone) {
              expect([skip.x, skip.width]).toEqual([action.x, action.width]);
              expect(skip.y).toBeGreaterThan(action.y + action.height);
            } else {
              expect(skip.x + skip.width).toBeLessThan(action.x);
              expect(skip.y).toBe(action.y);
              expect(skip.width).toBeGreaterThanOrEqual(220);
            }
          }
          if (['partner', 'children', 'commitments'].includes(group)) {
            const note = await box(setup.hint);
            if (phone) {
              expect(note.y + note.height).toBeLessThan(action.y);
              expect(note.x + note.width / 2).toBeCloseTo(width / 2, 0);
              await expect(setup.hint).toHaveCSS('text-align', 'center');
            } else {
              expect(note.x + note.width).toBeLessThan(action.x);
              expect(note.y + note.height / 2).toBeCloseTo(action.y + action.height / 2, 0);
            }
          } else await expect(setup.hint).toBeHidden();
          await setup.scrollTo('bottom');
          if (group === 'children' && width === 320)
            expect(await setup.scrollOffset()).toBeGreaterThan(0);
          expect(await box(setup.previous)).toEqual(back);
          expect(await box(setup.primary)).toEqual(action);
          expect(await page.evaluate(() => window.scrollY)).toBe(0);
        });
      }
    },
  );
}

for (const group of groups)
  test(group + ' sits in the middle of a tall screen from MD', async ({ page, setup }) => {
    await page.setViewportSize({ width: 767, height: 1400 });
    await restoreGroup(setup, group);
    for (const width of [767, 768, 1024, 1440]) {
      await page.setViewportSize({ width, height: 1400 });
      if (group === 'commitments')
        await expect(setup.plans.form).toBeVisible({ visible: width >= 1200 });
      const [pane, title, body] = [
        await box(setup.pane),
        await box(setup.current),
        await box(setup.body),
      ];
      const above = title.y - pane.y;
      const below = pane.y + pane.height - body.y - body.height;
      if (width < 768) expect(above).toBeCloseTo(16, 0);
      else expect([width, Math.abs(above - below) <= 1]).toEqual([width, true]);
    }
  });

// The light violet of the dark theme stands out from the navy track. The light theme's does not.
for (const [colorScheme, violet] of [
  ['light', 'rgb(126, 46, 233)'],
  ['dark', 'rgb(220, 183, 255)'],
] as const)
  test(
    'progress is drawn in the accent of the ' + colorScheme + ' theme',
    async ({ page, setup }) => {
      await page.emulateMedia({ colorScheme });
      await restoreGroup(setup, 'partner');
      await expect(setup.progressFill).toHaveCSS('background-color', violet);
    },
  );

test('Skip precedes Continue in the tab order on both layouts', async ({ page, setup }) => {
  await restoreGroup(setup, 'faith');
  for (const width of [360, 768, 1280]) {
    await page.setViewportSize({ width, height: 720 });
    await setup.radio('Catholic').focus();
    await setup.tab();
    await expect(setup.skip).toBeFocused();
    await setup.tab();
    await expect(setup.continue).toBeFocused();
  }
});

for (const key of ['children', 'faith', 'commitments'] as const) {
  test(key + ' keeps room for the phone safe area', async ({ page, setup }) => {
    await page.setViewportSize({ width: 360, height: 640 });
    await restoreGroup(setup, key);
    for (const bottom of [0, 34, 0]) {
      await setup.setSafeArea(bottom);
      const action = key === 'faith' ? setup.skip : setup.primary;
      // The bar reaches the bottom edge, and its last button stays clear of the home indicator.
      await expect
        .poll(async () => {
          const last = await box(action);
          return last.y + last.height;
        })
        .toBe(640 - Math.max(16, bottom));
      const bar = await box(setup.footer);
      expect(bar.y + bar.height).toBe(640);
      await setup.scrollTo('bottom');
      await action.focus();
      await expect(action).toBeInViewport({ ratio: 1 });
    }
  });
}
