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
          const wordmark = await box(setup.wordmark);
          const body = await box(setup.body);
          expect(footer.y + footer.height).toBeCloseTo(height, 0);
          await expect(setup.footer).toHaveCSS('border-top-width', '1px');
          await expect(setup.footer).not.toContainText(/sign-in/i);
          await expect(setup.primary).toHaveText(group === 'commitments' ? 'Finish' : 'Continue');
          await expect(setup.footer.getByRole('button')).toHaveCount(group === 'faith' ? 2 : 1);
          await expect(setup.previous).toHaveText(phone ? '' : 'Back', { useInnerText: true });
          if (!split) {
            const margin = phone ? 20 : 40;
            expect([back.x, title.x, body.x, body.width]).toEqual([
              margin,
              margin,
              margin,
              width - 2 * margin,
            ]);
            expect(wordmark.y + wordmark.height).toBeLessThanOrEqual(back.y);
            const bar = await box(setup.progress);
            const count = await box(setup.fraction);
            expect(bar.x - back.x - back.width).toBeCloseTo(12, 0);
            expect(count.x - bar.x - bar.width).toBeCloseTo(12, 0);
            expect(count.x + count.width).toBeCloseTo(width - margin, 0);
            expect(count.y).toBeLessThan(bar.y);
            expect(count.y + count.height).toBeGreaterThan(bar.y);
            if (!phone) {
              await expect(setup.current).toHaveCSS('font-size', '40px');
              if (width === 991 && group === 'location') {
                const top = await box(setup.top);
                expect(title.y - top.y - top.height).toBeCloseTo(
                  footer.y - body.y - body.height,
                  0,
                );
              }
            }
          } else {
            const aside = await box(setup.aside);
            expect(aside.width).toBeCloseTo(Math.min(width * 0.38, 520), 0);
            expect(wordmark.x + wordmark.width).toBeLessThan(aside.width);
            expect(title.width).toBeLessThanOrEqual(576);
            for (const lead of await setup.lead.all())
              expect((await box(lead)).width).toBeLessThanOrEqual(576);
            expect(body.x).toBeGreaterThan(aside.width);
            expect(body.width).toBeLessThanOrEqual(880);
            if (['driving', 'children', 'commitments'].includes(group)) {
              expect((await box(setup.workArea)).width).toBeCloseTo(body.width, 0);
              if (width === 1600) expect(body.width).toBe(880);
            }
            if (group === 'children')
              expect((await setup.childLayout()).beside).toBe(width >= 1200);
            if (group === 'commitments' && width >= 1200) {
              const list = await box(setup.plans.saved);
              expect((await box(setup.plans.activity)).x).toBeGreaterThan(list.x + list.width);
            }
          }
          if (phone) {
            expect([back.width, back.height]).toEqual([44, 44]);
            expect([action.x, action.width]).toEqual([20, width - 40]);
          } else {
            expect(action.width).toBeGreaterThanOrEqual(220);
            expect(action.x + action.width).toBeGreaterThanOrEqual(width - 100);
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
      await expect
        .poll(async () => {
          const bar = await box(setup.footer);
          return bar.y + bar.height;
        })
        .toBe(640 - bottom);
      await setup.scrollTo('bottom');
      const action = key === 'faith' ? setup.skip : setup.primary;
      await action.focus();
      await expect(action).toBeInViewport({ ratio: 1 });
      const last = await box(action);
      expect(last.y + last.height).toBeLessThanOrEqual(640 - bottom);
    }
  });
}
