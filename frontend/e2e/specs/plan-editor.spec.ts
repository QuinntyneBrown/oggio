// Acceptance Test
// Traces to: L2-025, L2-234, L2-235
// Description: Edit the same labelled weekly plan fields with a keyboard or touch at any width.
import { expect, test } from '../fixtures/pages';
import { mockPlans, swimming } from '../fixtures/plans';
import { cutOptions } from '../pages/screen';
import type { PlanEditor } from '../pages/plan-editor';

const days = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'];

async function expectFields(editor: PlanEditor) {
  const { activity, group, where, every, from, until } = editor;
  const fields = [activity, group, where, every, from, until];
  for (const [index, field] of fields.entries()) {
    await expect(field).toBeVisible();
    if (index) {
      const earlier = await fields[index - 1].elementHandle();
      expect(
        await field.evaluate(
          (el, prev) => !!(prev.compareDocumentPosition(el) & Node.DOCUMENT_POSITION_FOLLOWING),
          earlier,
        ),
      ).toBe(true);
    }
  }
  await expect(activity).toHaveAttribute('placeholder', 'Swimming lesson, church, soccer…');
  await expect(where).toHaveAttribute('placeholder', 'So we can allow for travel');
  const names = ['Maya', 'Luca', 'Leo', 'Everyone'];
  await expect(editor.choices).toHaveCount(names.length);
  for (const [index, name] of names.entries())
    await expect(editor.choices.nth(index)).toHaveAccessibleName(name);
  await expect(group.getByRole('radio', { checked: true })).toHaveCount(1);
  await expect(editor.days).toHaveText(days);
  expect(await cutOptions(every)).toEqual([]);
  expect(await every.evaluate((el) => el.localName)).toBe('select');
  await expect(editor.chevron).toBeVisible();
  for (const field of [from, until]) await expect(field).toHaveAttribute('type', 'time');
  const [menu, start, end] = await Promise.all(
    [every, from, until].map(async (field) => (await field.boundingBox())!),
  );
  expect([menu.y, start.y]).toEqual([end.y, end.y]);
  expect(start.x).toBeGreaterThan(menu.x + menu.width);
  expect(end.x).toBeGreaterThan(start.x + start.width);
  expect(Math.min(menu.height, start.height, end.height)).toBeGreaterThanOrEqual(48);
  expect(Math.abs(menu.width - start.width * 1.2)).toBeLessThan(1);
  expect(Math.abs(start.width - end.width)).toBeLessThan(1);
}

async function expectDefaults(editor: PlanEditor) {
  await expect(editor.activity).toHaveValue('');
  await expect(editor.where).toHaveValue('');
  await expect(editor.who('Maya')).toBeChecked();
  await expect(editor.every).toHaveValue('Saturday');
  await expect(editor.from).toHaveValue('10:00');
  await expect(editor.until).toHaveValue('11:00');
  await expect(editor.add).toBeDisabled();
}

for (const width of [320, 480, 767, 768, 1199, 1200]) {
  test(`weekly plan fields and defaults at ${width}px`, async ({ page, plans }) => {
    await page.setViewportSize({ width, height: 860 });
    await mockPlans(page, [swimming]);
    await plans.open();
    await plans.add.press('Enter');
    const { editor } = plans;
    await expect(editor.activity).toBeFocused();
    if (process.env['PLAN_EDITOR_REVIEW']) {
      await editor.every.selectOption('Wednesday');
      await page.screenshot({
        path: `../.cache/weekly-fields-${width}.png`,
        animations: 'disabled',
      });
      await editor.every.selectOption('Saturday');
    }
    await expectFields(editor);
    await expectDefaults(editor);
    await editor.activity.fill('   ');
    await expect(editor.add).toBeDisabled();
    await editor.activity.fill('Dance');
    await expect(editor.add).toBeEnabled();
    await page.keyboard.press('Tab');
    await expect(editor.who('Maya')).toBeFocused();
    await page.keyboard.press('ArrowRight');
    await expect(editor.who('Luca')).toBeChecked();
    await expect(editor.who('Maya')).not.toBeChecked();
    await page.keyboard.press('Tab');
    await expect(editor.where).toBeFocused();
    await page.keyboard.press('Tab');
    await expect(editor.every).toBeFocused();
    await page.keyboard.press('End');
    await expect(editor.every).toHaveValue('Sunday');
    expect(await plans.accessibilityIssues()).toEqual([]);
  });
}
