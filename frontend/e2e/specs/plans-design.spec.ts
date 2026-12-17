// Acceptance Test
// Traces to: L2-027, L2-028, L2-232, L2-234, L2-235, L2-242, L2-247
// Description: Lay out Plans, its sheet and its question as the design does on a phone, a tablet and a desktop.
import type { Locator } from '@playwright/test';
import { hold } from '../fixtures/announcements';
import { expect, test } from '../fixtures/pages';
import { mockPlans, mockTodayPlans, storytime, swimming } from '../fixtures/plans';

const week = () => [
  swimming,
  { ...swimming, id: 'sat', name: 'Ballet', who: 'Maya', day: 'Saturday' },
];
const box = async (part: Locator) => (await part.boundingBox())!;
const bottom = async (part: Locator) => {
  const { y, height } = await box(part);
  return y + height;
};

for (const width of [390, 768, 1280]) {
  test.describe(`at ${width}px`, () => {
    test.use({ viewport: { width, height: 900 }, reducedMotion: 'reduce' });

    test('lines up the heading, the rows and the sections', async ({ page, plans }) => {
      await mockPlans(page, week());
      await plans.open();
      await expect(plans.editor.plan('Ballet')).toBeVisible();

      expect(await bottom(plans.add)).toBeCloseTo(await bottom(plans.subline), 0);
      const list = await box(plans.list);
      expect(list.y - (await bottom(plans.subline))).toBeCloseTo(width < 768 ? 24 : 32, 0);
      const when = await box(plans.when.first());
      expect([when.width, when.height]).toEqual([48, 48]);
      const title = await box(plans.editor.titles.first());
      expect(title.x - (when.x + when.width)).toBeCloseTo(16, 0);

      const evenings = await box(plans.evenings);
      if (width === 768) {
        const strip = await box(plans.week);
        expect(strip.y - (list.y + list.height)).toBeCloseTo(40, 0);
        expect(evenings.y - (strip.y + strip.height)).toBeCloseTo(40, 0);
      } else expect(evenings.y - (list.y + list.height)).toBeCloseTo(40, 0);
      // The list already ends in a line, so a second one under it would double it.
      await expect(plans.evenings).toHaveCSS('border-top-width', '0px');
      expect(evenings.width).toBeCloseTo(list.width, 0);
      expect((await box(plans.sitterDate)).width).toBe(320);
    });

    test('opens the sheet with full-size text and a line from edge to edge', async ({
      page,
      plans,
    }) => {
      await mockPlans(page, week());
      await plans.open();
      const { editor } = plans;
      await editor.plan('Swimming').click();
      await expect(editor.save).toBeVisible();

      const panel = await box(editor.panel);
      expect(panel.width).toBe(Math.min(width, 512));
      const actions = await box(editor.actions);
      expect([actions.x, actions.width]).toEqual([panel.x, panel.width]);
      for (const field of [editor.activity, editor.every, editor.from, editor.until])
        await expect(field).toHaveCSS('font-size', '16px');
    });

    test('asks before removing in a small centred panel', async ({ page, plans }) => {
      await mockPlans(page, week());
      await plans.open();
      await plans.editor.plan('Swimming').click();
      await plans.editor.remove.click();
      await expect(plans.editor.confirmRemove).toBeVisible();

      const panel = await box(page.getByRole('alertdialog').locator('.dialog__panel'));
      expect(panel.width).toBe(Math.min(width - 40, 384));
      expect(panel.x * 2 + panel.width).toBeCloseTo(width, 0);
      expect(panel.y * 2 + panel.height).toBeCloseTo(900, 0);
      const keep = await box(plans.button('Keep it'));
      const remove = await box(plans.editor.confirmRemove);
      if (width < 768) expect(remove.y + remove.height).toBeLessThan(keep.y);
      else expect(keep.x + keep.width).toBeLessThan(remove.x);
    });

    test('keeps the list’s place while loading and explains a failure', async ({ page, plans }) => {
      await mockPlans(page, week());
      await page.route('**/api/commitments', (route) => route.fulfill({ status: 503, json: {} }), {
        times: 1,
      });
      const answered = await hold(page, '**/api/commitments');
      await plans.open();
      await expect(plans.text('Loading your plans…')).toBeVisible();
      await expect(plans.blanks).toHaveCount(3);
      await expect(plans.add).toBeDisabled();
      const blank = await box(plans.blanks.first());

      answered();
      await expect(plans.alert).toHaveText(
        /^\s*We couldn’t load your plans\.\s*They’re safe, and picks still work around them\. Try again in a moment\.\s*$/,
      );
      await expect(plans.blanks).toHaveCount(0);
      await plans.button('Try again').click();
      await expect(plans.editor.plan('Swimming')).toBeVisible();
      const row = await box(plans.editor.row('Swimming'));
      expect([blank.x, blank.y, blank.width]).toEqual([row.x, row.y, row.width]);
      if (width > 390) expect(Math.abs(blank.height - row.height)).toBeLessThanOrEqual(4);
    });
  });
}

test('has one way to add the first plan, level with the heading', async ({ page, plans }) => {
  await mockPlans(page, []);
  await plans.open();
  await expect(plans.empty).toBeVisible();
  await expect(page.getByRole('main').getByRole('button', { name: /^Add/ })).toHaveCount(1);
  const card = await box(plans.emptyCard);
  const words = await box(plans.emptyCard.getByRole('paragraph'));
  // Nothing but the card's own padding follows its words.
  expect(card.y + card.height - words.y - words.height).toBeLessThanOrEqual(24);
});

test('names the groups in the brand typeface', async ({ page, plans }) => {
  await mockPlans(page, week());
  await mockTodayPlans(page, [storytime]);
  await plans.open();
  for (const name of [plans.heading('Today'), plans.everyWeek]) {
    await expect(name).toHaveCSS('font-family', /^"?Fredoka/);
    await expect(name).toHaveCSS('font-weight', '600');
  }
});

for (const width of [360, 390, 768])
  test(`shows the day and both times in full at ${width}px`, async ({ page, plans }) => {
    await page.setViewportSize({ width, height: 900 });
    await mockPlans(page, [{ ...swimming, day: 'Wednesday', start: '10:30', end: '12:45' }]);
    await plans.open();
    await plans.editor.plan('Swimming').click();
    for (const field of [plans.editor.every, plans.editor.from, plans.editor.until]) {
      const { needs, has } = await field.evaluate((el: HTMLInputElement) => {
        const style = getComputedStyle(el);
        const ruler = document.createElement('span');
        ruler.style.cssText = 'position:absolute;white-space:nowrap';
        ruler.style.font = style.font;
        ruler.textContent = el.type === 'time' ? '12:45 PM' : 'Wednesday';
        document.body.append(ruler);
        const needs = ruler.getBoundingClientRect().width;
        ruler.remove();
        // From a tablet up, a clock button follows the time.
        const clock = el.type === 'time' && innerWidth >= 768 ? 44 : 0;
        return {
          needs: needs + clock,
          has: el.clientWidth - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight),
        };
      });
      expect(has).toBeGreaterThanOrEqual(needs);
    }
  });
